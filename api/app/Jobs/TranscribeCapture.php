<?php

namespace App\Jobs;

use App\Ai\Contracts\TranscribesAudio;
use App\Enums\CaptureStatus;
use App\Models\Capture;
use Illuminate\Contracts\Queue\ShouldQueue;
use Illuminate\Foundation\Queue\Queueable;
use Illuminate\Support\Facades\DB;

/** Voice capture: audio to text, then the same sorting as a typed capture. */
class TranscribeCapture implements ShouldQueue
{
    use Queueable;

    public int $tries = 3;

    /** @var list<int> */
    public array $backoff = [10, 60, 300];

    public function __construct(public readonly string $captureId) {}

    public function handle(TranscribesAudio $transcriber): void
    {
        $capture = Capture::with('user')->find($this->captureId);
        if ($capture === null || $capture->audio_path === null || filled($capture->raw_text)
            || $capture->status !== CaptureStatus::Uploaded) {
            return;
        }

        $text = $transcriber->transcribe($capture->user, $capture->audio_path);

        $saved = DB::transaction(function () use ($text): bool {
            $fresh = Capture::lockForUpdate()->find($this->captureId);
            if ($fresh === null || filled($fresh->raw_text) || $fresh->status !== CaptureStatus::Uploaded) {
                return false;
            }
            $fresh->raw_text = $text;
            $fresh->save();

            return true;
        });

        if ($saved && $text !== '') {
            ProcessCapture::dispatch($this->captureId);
        }
    }
}
