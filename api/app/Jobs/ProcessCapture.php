<?php

namespace App\Jobs;

use App\Ai\Contracts\SortsCaptures;
use App\Enums\CaptureStatus;
use App\Models\Capture;
use App\Services\CaptureContext;
use Illuminate\Contracts\Queue\ShouldQueue;
use Illuminate\Foundation\Queue\Queueable;
use Illuminate\Support\Facades\DB;

/** Asks the AI to sort a capture's text. The device sees the suggestions on its next pull. */
class ProcessCapture implements ShouldQueue
{
    use Queueable;

    public int $tries = 3;

    /** @var list<int> */
    public array $backoff = [10, 60, 300];

    public function __construct(public readonly string $captureId) {}

    public function handle(SortsCaptures $sorter, CaptureContext $contexts): void
    {
        $capture = Capture::with('user')->find($this->captureId);
        if ($capture === null || ! $this->waitingForSuggestions($capture) || blank($capture->raw_text)) {
            return;
        }

        $context = $contexts->for($capture->user);
        $items = $contexts->clean($sorter->sort($capture->user, $capture->raw_text, $context), $context);

        // The AI call is slow and the owner may have confirmed or discarded meanwhile: check again under lock.
        DB::transaction(function () use ($items): void {
            $fresh = Capture::lockForUpdate()->find($this->captureId);
            if ($fresh === null || ! $this->waitingForSuggestions($fresh)) {
                return;
            }
            $fresh->suggestions_json = json_encode(['items' => $items], JSON_THROW_ON_ERROR | JSON_UNESCAPED_UNICODE);
            $fresh->status = CaptureStatus::Processed;
            $fresh->save();
        });
    }

    private function waitingForSuggestions(Capture $c): bool
    {
        return in_array($c->status, [CaptureStatus::New, CaptureStatus::Uploaded], true);
    }
}
