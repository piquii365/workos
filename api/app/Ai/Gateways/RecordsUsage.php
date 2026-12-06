<?php

namespace App\Ai\Gateways;

use App\Models\AiUsage;
use App\Models\User;
use Laravel\Ai\Responses\Data\Usage;

trait RecordsUsage
{
    /** Tokens per user per call: needed before anything can be priced or rate limited. */
    private function record(User $user, string $agent, Usage $usage): void
    {
        AiUsage::create([
            'user_id' => $user->id,
            'agent' => $agent,
            'input_tokens' => $usage->inputTokens,
            'output_tokens' => $usage->outputTokens,
        ]);
    }
}
