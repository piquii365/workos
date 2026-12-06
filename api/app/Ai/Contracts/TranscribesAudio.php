<?php

namespace App\Ai\Contracts;

use App\Models\User;

interface TranscribesAudio
{
    /** Text of an audio file on the default disk. */
    public function transcribe(User $user, string $path): string;
}
