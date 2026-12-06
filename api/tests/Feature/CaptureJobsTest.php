<?php

namespace Tests\Feature;

use App\Ai\Contracts\SortsCaptures;
use App\Ai\Contracts\TranscribesAudio;
use App\Jobs\ProcessCapture;
use App\Jobs\TranscribeCapture;
use App\Models\Capture;
use App\Models\Space;
use App\Models\Task;
use App\Models\User;
use Illuminate\Foundation\Testing\RefreshDatabase;
use Illuminate\Support\Facades\Bus;
use Tests\TestCase;

class CaptureJobsTest extends TestCase
{
    use RefreshDatabase;

    private User $user;

    protected function setUp(): void
    {
        parent::setUp();
        $this->user = User::factory()->create(['timezone' => 'Africa/Harare']);
    }

    /** @param  list<array<string, mixed>>  $items */
    private function sorterReturning(array $items): void
    {
        $this->app->instance(SortsCaptures::class, new class($items) implements SortsCaptures
        {
            public array $calls = [];

            public function __construct(private array $items) {}

            public function sort(User $user, string $text, array $context): array
            {
                $this->calls[] = compact('text', 'context');

                return $this->items;
            }
        });
    }

    private function capture(array $attributes = []): Capture
    {
        return Capture::forceCreate(array_merge(['user_id' => $this->user->id, 'status' => 'new', 'raw_text' => 'Call Tendai Friday'], $attributes));
    }

    public function test_suggestions_are_saved_cleaned_for_the_app(): void
    {
        Space::forceCreate(['user_id' => $this->user->id, 'name' => 'Work']);
        $open = Task::forceCreate(['user_id' => $this->user->id, 'title' => 'Get figures', 'status' => 'open', 'priority' => 'normal']);
        $this->sorterReturning([
            ['kind' => 'task', 'title' => '  Call Tendai ', 'space' => 'Work', 'project' => 'Invented', 'due' => '2026-12-11T17:00:00+02:00',
                'effort_minutes' => 15, 'priority' => 'urgent', 'blocked_by_task_id' => $open->id, 'reason' => 'An action'],
            ['kind' => 'task', 'title' => 'Ghost link', 'blocked_by_task_id' => '00000000-0000-0000-0000-000000000000', 'due' => 'next friday-ish', 'priority' => 'asap'],
            ['kind' => 'calendar_event', 'title' => 'Dropped: unknown kind'],
        ]);
        $capture = $this->capture();

        ProcessCapture::dispatchSync($capture->id);

        $capture->refresh();
        $this->assertSame('processed', $capture->status->value);
        $items = json_decode($capture->suggestions_json, true)['items'];
        $this->assertCount(2, $items);
        $this->assertSame('Call Tendai', $items[0]['title']);
        $this->assertSame('Work', $items[0]['space']);
        $this->assertNull($items[0]['project']);                       // made-up names are dropped
        $this->assertSame('2026-12-11T15:00:00Z', $items[0]['due']);  // UTC with Z, like the rest of the wire
        $this->assertSame($open->id, $items[0]['blocked_by_task_id']);
        $this->assertNull($items[1]['blocked_by_task_id']);           // made-up ids too
        $this->assertNull($items[1]['due']);
        $this->assertNull($items[1]['priority']);
    }

    public function test_the_sorter_gets_the_owners_world(): void
    {
        Space::forceCreate(['user_id' => $this->user->id, 'name' => 'Home']);
        Space::forceCreate(['user_id' => User::factory()->create()->id, 'name' => 'Someone else']);
        $this->sorterReturning([]);

        ProcessCapture::dispatchSync($this->capture()->id);

        $context = app(SortsCaptures::class)->calls[0]['context'];
        $this->assertSame(['Home'], $context['spaces']);
        $this->assertSame('Africa/Harare', $context['timezone']);
    }

    public function test_a_capture_handled_meanwhile_is_left_alone(): void
    {
        $this->sorterReturning([['kind' => 'task', 'title' => 'x']]);
        $capture = $this->capture(['status' => 'discarded']);

        ProcessCapture::dispatchSync($capture->id);

        $this->assertNull($capture->refresh()->suggestions_json);
        $this->assertSame([], app(SortsCaptures::class)->calls);
    }

    public function test_audio_is_transcribed_then_sorted(): void
    {
        Bus::fake([ProcessCapture::class]);
        $this->app->instance(TranscribesAudio::class, new class implements TranscribesAudio
        {
            public function transcribe(User $user, string $path): string
            {
                return 'Remind me to pay rent';
            }
        });
        $capture = $this->capture(['status' => 'uploaded', 'raw_text' => null, 'audio_path' => 'captures/1/a.m4a']);

        TranscribeCapture::dispatchSync($capture->id);

        $this->assertSame('Remind me to pay rent', $capture->refresh()->raw_text);
        Bus::assertDispatched(ProcessCapture::class, fn ($job) => $job->captureId === $capture->id);
    }
}
