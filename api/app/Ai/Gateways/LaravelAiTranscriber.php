<?php

namespace App\Ai\Gateways;

use App\Ai\Contracts\TranscribesAudio;
use App\Models\User;
use Laravel\Ai\Transcription;

class LaravelAiTranscriber implements TranscribesAudio
{
    use RecordsUsage;

    public function transcribe(User $user, string $path): string
    {
        $response = Transcription::fromStorage($path)->timeout(120)->generate();
        $this->record($user, 'transcribe', $response->usage);

        return trim($response->text);
    }
}
