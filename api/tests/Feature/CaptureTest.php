<?php

namespace Tests\Feature;

use App\Jobs\TranscribeCapture;
use App\Models\Capture;
use App\Models\Commitment;
use App\Models\Note;
use App\Models\NoteItem;
use App\Models\Project;
use App\Models\Task;
use App\Models\TaskLink;
use App\Models\User;
use Illuminate\Foundation\Testing\RefreshDatabase;
use Illuminate\Http\UploadedFile;
use Illuminate\Support\Facades\Queue;
use Illuminate\Support\Facades\Storage;
use Illuminate\Support\Str;
use Laravel\Sanctum\Sanctum;
use Tests\Support\SyncRows;
use Tests\TestCase;

class CaptureTest extends TestCase
{
    use RefreshDatabase;

    private User $user;

    protected function setUp(): void
    {
        parent::setUp();
        Queue::fake();
        Storage::fake();
        $this->user = User::factory()->create();
        Sanctum::actingAs($this->user);
    }

    private function pushCapture(array $overrides = []): string
    {
        $row = SyncRows::capture($overrides);
        $this->postJson('/api/sync', ['captures' => [$row]])->assertOk();

        return $row['id'];
    }

    public function test_audio_is_stored_privately_and_sent_for_transcription(): void
    {
        $id = $this->pushCapture(['raw_text' => null]);

        $this->post("/api/captures/$id/audio", ['audio' => UploadedFile::fake()->create('voice.m4a', 200, 'audio/mp4')], ['Accept' => 'application/json'])
            ->assertNoContent();

        $capture = Capture::find($id);
        $this->assertSame('uploaded', $capture->status->value);
        Storage::assertExists($capture->audio_path);
        Queue::assertPushed(TranscribeCapture::class, fn ($job) => $job->captureId === $id);
    }

    public function test_a_retried_upload_does_nothing_new(): void
    {
        $id = $this->pushCapture(['raw_text' => null]);
        $upload = fn () => $this->post("/api/captures/$id/audio", ['audio' => UploadedFile::fake()->create('voice.m4a', 200, 'audio/mp4')], ['Accept' => 'application/json']);

        $upload()->assertNoContent();
        $upload()->assertNoContent();

        Queue::assertPushed(TranscribeCapture::class, 1);
    }

    public function test_audio_for_a_capture_not_yet_pushed_or_not_yours_is_404(): void
    {
        $other = User::factory()->create();
        $theirs = Capture::forceCreate(['user_id' => $other->id, 'status' => 'new', 'raw_text' => 'x']);

        foreach ([$theirs->id, (string) Str::uuid()] as $id) {
            $this->post("/api/captures/$id/audio", ['audio' => UploadedFile::fake()->create('v.m4a', 10, 'audio/mp4')], ['Accept' => 'application/json'])
                ->assertNotFound();
        }
    }

    public function test_a_non_audio_file_is_refused(): void
    {
        $id = $this->pushCapture();

        $this->post("/api/captures/$id/audio", ['audio' => UploadedFile::fake()->create('evil.php', 1, 'text/x-php')], ['Accept' => 'application/json'])
            ->assertUnprocessable();
    }

    public function test_confirm_creates_each_kind_and_links_a_blocker(): void
    {
        $project = Project::forceCreate(['user_id' => $this->user->id, 'name' => 'Budget 2027', 'status' => 'active']);
        $blocker = Task::forceCreate(['user_id' => $this->user->id, 'title' => 'Get figures', 'status' => 'open', 'priority' => 'normal']);
        $id = $this->pushCapture();

        $this->postJson("/api/captures/$id/confirm", ['items' => [
            ['kind' => 'task', 'title' => 'Draft budget', 'project' => 'budget 2027', 'due' => '2026-12-11T15:00:00Z', 'effort_minutes' => 90, 'priority' => 'high', 'blocked_by_task_id' => $blocker->id],
            ['kind' => 'commitment', 'person' => 'Tendai', 'what' => 'Send the budget', 'due' => '2026-12-12T10:00:00Z'],
            ['kind' => 'waiting_on', 'person' => 'Finance', 'what' => 'Q4 actuals'],
            ['kind' => 'note_item', 'title' => 'Budget is due Friday'],
        ]])->assertNoContent();

        $task = Task::where('title', 'Draft budget')->sole();
        $this->assertSame($project->id, $task->project_id);
        $this->assertSame('high', $task->priority->value);
        $this->assertSame('2026-12-11 15:00:00', $task->due_at->format('Y-m-d H:i:s'));
        $this->assertTrue(TaskLink::where(['from_task_id' => $blocker->id, 'to_task_id' => $task->id])->exists());

        $waiting = Task::where('status', 'waiting')->sole();
        $this->assertSame('Finance', $waiting->external_party);

        $this->assertSame('Tendai', Commitment::sole()->person);
        $this->assertSame('Budget is due Friday', NoteItem::sole()->text);
        $this->assertSame(Note::sole()->id, NoteItem::sole()->note_id);
        $this->assertSame('confirmed', Capture::find($id)->status->value);

        // Everything new is owned by the user, so it reaches their devices on the next pull.
        $pull = $this->getJson('/api/sync')->json();
        $this->assertCount(3, $pull['tasks']);
        $this->assertCount(1, $pull['commitments']);
    }

    public function test_confirming_twice_creates_nothing_twice(): void
    {
        $id = $this->pushCapture();
        $confirm = fn () => $this->postJson("/api/captures/$id/confirm", ['items' => [['kind' => 'task', 'title' => 'Once']]]);

        $confirm()->assertNoContent();
        $confirm()->assertNoContent();

        $this->assertSame(1, Task::count());
    }

    public function test_a_blocker_that_is_not_yours_is_ignored(): void
    {
        $other = User::factory()->create();
        $theirs = Task::forceCreate(['user_id' => $other->id, 'title' => 'Theirs', 'status' => 'open', 'priority' => 'normal']);
        $id = $this->pushCapture();

        $this->postJson("/api/captures/$id/confirm", ['items' => [['kind' => 'task', 'title' => 'Mine', 'blocked_by_task_id' => $theirs->id]]])
            ->assertNoContent();

        $this->assertSame(0, TaskLink::count());
    }

    public function test_confirm_rejects_unknown_kinds(): void
    {
        $id = $this->pushCapture();

        $this->postJson("/api/captures/$id/confirm", ['items' => [['kind' => 'meeting']]])
            ->assertJsonValidationErrors('items.0.kind');
    }
}
