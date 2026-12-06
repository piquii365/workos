<?php

namespace App\Ai\Contracts;

use App\Models\User;

interface SortsCaptures
{
    /**
     * Turn a free-text capture into suggested items. Each item has the keys of the app's SuggestedItemDto:
     * kind (task|commitment|note_item|waiting_on), title, space, project, due, effort_minutes, priority,
     * person, what, blocked_by_task_id, reason.
     *
     * @param  array{today: string, timezone: string, spaces: list<string>, projects: list<string>, open_tasks: list<array{id: string, title: string}>}  $context
     * @return list<array<string, mixed>>
     */
    public function sort(User $user, string $text, array $context): array;
}
