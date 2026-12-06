<?php

namespace App\Ai\Gateways;

use App\Ai\Agents\SortCaptureAgent;
use App\Ai\Contracts\SortsCaptures;
use App\Models\User;

class LaravelAiCaptureSorter implements SortsCaptures
{
    use RecordsUsage;

    public function sort(User $user, string $text, array $context): array
    {
        $response = (new SortCaptureAgent($context))->prompt($text);
        $this->record($user, 'sort_capture', $response->usage);

        return array_values(array_filter($response['items'] ?? [], 'is_array'));
    }
}
