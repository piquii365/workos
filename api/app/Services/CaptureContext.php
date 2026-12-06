<?php

namespace App\Services;

use App\Enums\TaskStatus;
use App\Models\Project;
use App\Models\Space;
use App\Models\Task;
use App\Models\User;
use Carbon\CarbonImmutable;

/** What the sorter needs to know about the owner's world, and the rules for cleaning its answer. */
class CaptureContext
{
    public const MAX_OPEN_TASKS = 60;

    /** @return array{today: string, timezone: string, spaces: list<string>, projects: list<string>, open_tasks: list<array{id: string, title: string}>} */
    public function for(User $user): array
    {
        return [
            'today' => now($user->timezone)->format('l Y-m-d H:i P'),
            'timezone' => $user->timezone,
            'spaces' => Space::ownedBy($user)->orderBy('sort_order')->pluck('name')->all(),
            'projects' => Project::ownedBy($user)->where('status', 'active')->orderBy('name')->pluck('name')->all(),
            'open_tasks' => Task::ownedBy($user)
                ->whereIn('status', [TaskStatus::Open, TaskStatus::InProgress, TaskStatus::Waiting])
                ->latest('updated_at')
                ->limit(self::MAX_OPEN_TASKS)
                ->get(['id', 'title'])
                ->map(fn (Task $t) => ['id' => $t->id, 'title' => $t->title])
                ->all(),
        ];
    }

    /**
     * Model output is untrusted: keep known kinds and fields only, drop made-up names and ids,
     * and write dates as UTC with a Z like everything else on the wire.
     *
     * @param  list<array<string, mixed>>  $items
     * @param  array{spaces: list<string>, projects: list<string>, open_tasks: list<array{id: string, title: string}>}  $context
     * @return list<array<string, mixed>>
     */
    public function clean(array $items, array $context): array
    {
        $kinds = ['task', 'commitment', 'note_item', 'waiting_on'];
        $priorities = ['low', 'normal', 'high', 'urgent'];
        $taskIds = array_column($context['open_tasks'], 'id');
        $str = fn ($v, int $max = 255) => is_string($v) && trim($v) !== '' ? mb_substr(trim($v), 0, $max) : null;
        $oneOf = fn ($v, array $allowed) => is_string($v) && in_array($v, $allowed, true) ? $v : null;

        return collect($items)
            ->filter(fn ($i) => is_array($i) && in_array($i['kind'] ?? null, $kinds, true))
            ->take(20)
            ->map(fn (array $i) => [
                'kind' => $i['kind'],
                'title' => $str($i['title'] ?? null),
                'space' => $oneOf($i['space'] ?? null, $context['spaces']),
                'project' => $oneOf($i['project'] ?? null, $context['projects']),
                'due' => $this->utc($i['due'] ?? null),
                'effort_minutes' => is_int($i['effort_minutes'] ?? null) && $i['effort_minutes'] > 0 ? min($i['effort_minutes'], 100000) : null,
                'priority' => $oneOf($i['priority'] ?? null, $priorities),
                'person' => $str($i['person'] ?? null),
                'what' => $str($i['what'] ?? null, 2000),
                'blocked_by_task_id' => $oneOf($i['blocked_by_task_id'] ?? null, $taskIds),
                'reason' => $str($i['reason'] ?? null, 500),
            ])
            ->values()
            ->all();
    }

    private function utc(mixed $value): ?string
    {
        if (! is_string($value) || $value === '') {
            return null;
        }
        try {
            return CarbonImmutable::parse($value)->utc()->format('Y-m-d\TH:i:s\Z');
        } catch (\Throwable) {
            return null;
        }
    }
}
