<?php

namespace App\Services;

use App\Enums\CaptureStatus;
use App\Enums\CommitmentStatus;
use App\Enums\LinkType;
use App\Enums\NoteItemKind;
use App\Enums\NoteItemStatus;
use App\Enums\NoteKind;
use App\Enums\NoteStatus;
use App\Enums\Priority;
use App\Enums\TaskEventKind;
use App\Enums\TaskStatus;
use App\Models\Capture;
use App\Models\Commitment;
use App\Models\Note;
use App\Models\NoteItem;
use App\Models\Project;
use App\Models\Space;
use App\Models\Task;
use App\Models\TaskEvent;
use App\Models\TaskLink;
use App\Models\User;
use Carbon\CarbonImmutable;
use Illuminate\Database\Eloquent\Model;
use Illuminate\Support\Facades\DB;
use Illuminate\Support\Str;

/**
 * Turns the suggestions the owner accepted into real rows. Safe to call twice: the app retries when the
 * answer is lost, so a capture that is already confirmed creates nothing new.
 */
class CaptureConfirmer
{
    /** @param  list<array<string, mixed>>  $items  validated SuggestedItemDto rows */
    public function confirm(User $user, string $captureId, array $items): void
    {
        DB::transaction(function () use ($user, $captureId, $items): void {
            $capture = Capture::ownedBy($user)->lockForUpdate()->findOrFail($captureId);
            if ($capture->status === CaptureStatus::Confirmed) {
                return;
            }

            $note = null;
            foreach ($items as $item) {
                match ($item['kind']) {
                    'task', 'waiting_on' => $this->task($user, $item),
                    'commitment' => $this->commitment($user, $item),
                    'note_item' => $this->noteItem($user, $item, $note ??= $this->note($user, $capture)),
                };
            }

            $capture->status = CaptureStatus::Confirmed;
            $capture->save();
        });
    }

    /** @param  array<string, mixed>  $item */
    private function task(User $user, array $item): void
    {
        $waiting = $item['kind'] === 'waiting_on';
        $task = $this->owned(new Task, $user)->fill([
            'title' => $item['title'] ?? ($waiting ? 'Waiting on '.($item['person'] ?? 'someone').': '.($item['what'] ?? '') : ($item['what'] ?? 'Untitled')),
            'space_id' => $this->idByName(Space::class, $user, $item['space'] ?? null),
            'project_id' => $this->idByName(Project::class, $user, $item['project'] ?? null),
            'status' => $waiting ? TaskStatus::Waiting : TaskStatus::Open,
            'priority' => $item['priority'] ?? Priority::Normal->value,
            'effort_minutes' => $item['effort_minutes'] ?? null,
            'due_at' => $item['due'] ?? null,
            'external_party' => $waiting ? ($item['person'] ?? null) : null,
        ]);
        $task->save();

        $this->event($user, $task->id, TaskEventKind::Created, reason: 'From a capture');

        $blocker = $item['blocked_by_task_id'] ?? null;
        if ($blocker !== null && Task::ownedBy($user)->whereKey($blocker)->exists()) {
            $this->owned(new TaskLink, $user)->fill([
                'from_task_id' => $blocker, 'to_task_id' => $task->id, 'type' => LinkType::Blocks, 'lag_days' => 0,
            ])->save();
            $this->event($user, $task->id, TaskEventKind::LinkAdded, newValue: $blocker);
        }
    }

    /** @param  array<string, mixed>  $item */
    private function commitment(User $user, array $item): void
    {
        $this->owned(new Commitment, $user)->fill([
            'person' => $item['person'] ?? 'Someone',
            'what' => $item['what'] ?? $item['title'] ?? '',
            'due_at' => $item['due'] ?? null,
            'source' => 'capture',
            'status' => CommitmentStatus::Open,
        ])->save();
    }

    private function note(User $user, Capture $capture): Note
    {
        $note = $this->owned(new Note, $user)->fill([
            'title' => Str::limit((string) $capture->raw_text, 60) ?: 'Capture',
            'body' => (string) $capture->raw_text,
            'kind' => NoteKind::Quick,
            'status' => NoteStatus::Triaged,
        ]);
        $note->save();

        return $note;
    }

    /** @param  array<string, mixed>  $item */
    private function noteItem(User $user, array $item, Note $note): void
    {
        $this->owned(new NoteItem, $user)->fill([
            'note_id' => $note->id,
            'text' => $item['title'] ?? $item['what'] ?? '',
            'kind' => NoteItemKind::Info,
            'status' => NoteItemStatus::Filed,
            'person' => $item['person'] ?? null,
            'nudge_count' => 0,
            'resolved_at' => CarbonImmutable::now(),
        ])->save();
    }

    private function event(User $user, string $taskId, TaskEventKind $kind, ?string $newValue = null, ?string $reason = null): void
    {
        $this->owned(new TaskEvent, $user)->fill([
            'task_id' => $taskId, 'kind' => $kind, 'new_value' => $newValue, 'reason' => $reason, 'at' => CarbonImmutable::now(),
        ])->save();
    }

    /**
     * @template T of Model
     *
     * @param  T  $model
     * @return T
     */
    private function owned(Model $model, User $user): Model
    {
        $model->user_id = $user->id;

        return $model;
    }

    /** @param  class-string<Space|Project>  $class */
    private function idByName(string $class, User $user, ?string $name): ?string
    {
        if ($name === null) {
            return null;
        }

        return $class::ownedBy($user)->whereRaw('lower(name) = ?', [mb_strtolower($name)])->value('id');
    }
}
