<?php

namespace Tests\Feature;

use App\Jobs\ProcessCapture;
use App\Models\Capture;
use App\Models\Task;
use App\Models\User;
use Illuminate\Foundation\Testing\RefreshDatabase;
use Illuminate\Support\Facades\Queue;
use Laravel\Sanctum\Sanctum;
use Tests\Support\SyncRows;
use Tests\TestCase;

class SyncTest extends TestCase
{
    use RefreshDatabase;

    private User $user;

    protected function setUp(): void
    {
        parent::setUp();
        Queue::fake();
        $this->user = User::factory()->create();
        Sanctum::actingAs($this->user);
    }

    public function test_pushed_rows_come_back_on_pull_with_a_cursor(): void
    {
        $task = SyncRows::task();
        $this->postJson('/api/sync', ['tasks' => [$task]])->assertOk()->assertJson(['applied' => 1, 'skipped' => 0]);

        $pull = $this->getJson('/api/sync')->assertOk();

        $pull->assertJsonPath('tasks.0.id', $task['id'])
            ->assertJsonPath('tasks.0.title', 'Write the report')
            ->assertJsonPath('tasks.0.due_at', '2026-12-10T15:00:00.000000Z')
            ->assertJsonPath('tasks.0.updated_at', $task['updated_at'])
            ->assertJsonMissingPath('tasks.0.user_id')
            ->assertJsonMissingPath('tasks.0.sync_version');
        $this->assertGreaterThan(0, $pull->json('cursor'));
        $this->assertSame([], $pull->json('notes'));
    }

    public function test_a_pull_from_the_cursor_returns_only_later_changes(): void
    {
        $this->postJson('/api/sync', ['tasks' => [SyncRows::task()]]);
        $cursor = $this->getJson('/api/sync')->json('cursor');

        $this->postJson('/api/sync', ['tasks' => [$second = SyncRows::task(['title' => 'Second'])]]);

        $this->getJson("/api/sync?cursor=$cursor")
            ->assertJsonCount(1, 'tasks')
            ->assertJsonPath('tasks.0.id', $second['id']);
    }

    public function test_an_edit_made_offline_earlier_but_pushed_later_is_still_pulled(): void
    {
        // The guide's updated_at cursor misses this: the edit's own time is before the last pull.
        $task = SyncRows::task(['updated_at' => SyncRows::stamp('2026-12-07 08:00:00')]);
        $this->postJson('/api/sync', ['tasks' => [$task]]);
        $cursor = $this->getJson('/api/sync')->json('cursor');

        $offline = SyncRows::task(['title' => 'Made on the train', 'updated_at' => SyncRows::stamp('2026-12-07 07:00:00')]);
        $this->postJson('/api/sync', ['tasks' => [$offline]]);

        $this->getJson("/api/sync?cursor=$cursor")->assertJsonPath('tasks.0.title', 'Made on the train');
    }

    public function test_an_older_edit_loses_to_the_newer_one(): void
    {
        $task = SyncRows::task(['title' => 'Newer', 'updated_at' => SyncRows::stamp('2026-12-07 09:00:00')]);
        $this->postJson('/api/sync', ['tasks' => [$task]]);

        $this->postJson('/api/sync', ['tasks' => [array_merge($task, ['title' => 'Older', 'updated_at' => SyncRows::stamp('2026-12-07 08:00:00')])]])
            ->assertJson(['applied' => 0, 'skipped' => 1]);

        $this->assertSame('Newer', Task::find($task['id'])->title);
    }

    public function test_a_field_left_out_means_it_was_cleared(): void
    {
        // The app leaves nulls out of its JSON. Keeping the old value would make a removed due date come back.
        $task = SyncRows::task();
        $this->postJson('/api/sync', ['tasks' => [$task]]);

        $cleared = $task;
        unset($cleared['due_at']);
        $cleared['updated_at'] = SyncRows::stamp('2026-12-07 10:00:00');
        $this->postJson('/api/sync', ['tasks' => [$cleared]])->assertJson(['applied' => 1]);

        $this->assertNull(Task::find($task['id'])->due_at);
    }

    public function test_deletes_sync_as_soft_deletes(): void
    {
        $task = SyncRows::task();
        $this->postJson('/api/sync', ['tasks' => [$task]]);
        $cursor = $this->getJson('/api/sync')->json('cursor');

        $deleted = array_merge($task, ['deleted_at' => SyncRows::stamp('2026-12-07 11:00:00'), 'updated_at' => SyncRows::stamp('2026-12-07 11:00:00')]);
        $this->postJson('/api/sync', ['tasks' => [$deleted]]);

        $this->getJson("/api/sync?cursor=$cursor")->assertJsonPath('tasks.0.deleted_at', '2026-12-07T11:00:00.000000Z');
        $this->assertNull(Task::find($task['id']));
    }

    public function test_another_users_row_is_never_overwritten_or_shown(): void
    {
        $task = SyncRows::task(['title' => 'Mine']);
        $this->postJson('/api/sync', ['tasks' => [$task]]);

        $intruder = User::factory()->create();
        Sanctum::actingAs($intruder);

        $this->postJson('/api/sync', ['tasks' => [array_merge($task, ['title' => 'Hijacked', 'updated_at' => SyncRows::stamp('2027-01-01')])]])
            ->assertJson(['applied' => 0, 'skipped' => 1]);
        $this->getJson('/api/sync')->assertJsonCount(0, 'tasks');
        $this->assertSame('Mine', Task::find($task['id'])->title);
    }

    public function test_note_bodies_are_kept_exactly(): void
    {
        $note = SyncRows::note(['body' => '']);
        $this->postJson('/api/sync', ['notes' => [$note, $indented = SyncRows::note()]])->assertOk();

        $notes = collect($this->getJson('/api/sync')->json('notes'))->keyBy('id');
        $this->assertSame('', $notes[$note['id']]['body']);
        $this->assertSame("  [] indented action\n", $notes[$indented['id']]['body']);
    }

    public function test_bad_rows_are_rejected_with_the_field(): void
    {
        $this->postJson('/api/sync', ['tasks' => [SyncRows::task(['status' => 'finished'])]])
            ->assertUnprocessable()
            ->assertJsonValidationErrors('tasks.0.status');
        $this->postJson('/api/sync', ['tasks' => [SyncRows::task(['id' => 'not-a-uuid'])]])
            ->assertJsonValidationErrors('tasks.0.id');
    }

    public function test_fields_a_device_may_not_set_are_ignored(): void
    {
        $task = SyncRows::task(['user_id' => 999, 'sync_version' => 999999]);
        $this->postJson('/api/sync', ['tasks' => [$task]])->assertOk();

        $row = Task::find($task['id']);
        $this->assertSame($this->user->id, (int) $row->user_id);
        $this->assertLessThan(999999, $row->sync_version);
    }

    public function test_a_new_text_capture_is_sent_for_sorting_and_its_audio_path_stays_private(): void
    {
        $capture = SyncRows::capture();
        $this->postJson('/api/sync', ['captures' => [$capture]]);

        Queue::assertPushed(ProcessCapture::class, fn ($job) => $job->captureId === $capture['id']);
        Capture::find($capture['id'])->forceFill(['audio_path' => 'captures/1/x.m4a'])->save();
        $this->getJson('/api/sync')->assertJsonMissingPath('captures.0.audio_path');
    }

    public function test_pushing_the_same_capture_again_does_not_sort_it_twice(): void
    {
        $capture = SyncRows::capture();
        $this->postJson('/api/sync', ['captures' => [$capture]]);
        $this->postJson('/api/sync', ['captures' => [array_merge($capture, ['updated_at' => SyncRows::stamp('2026-12-07 09:00:00')])]]);

        Queue::assertPushed(ProcessCapture::class, 1);
    }
}
