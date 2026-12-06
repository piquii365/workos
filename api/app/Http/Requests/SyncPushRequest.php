<?php

namespace App\Http\Requests;

use App\Enums\CaptureStatus;
use App\Enums\CommitmentStatus;
use App\Enums\LinkType;
use App\Enums\NoteItemKind;
use App\Enums\NoteItemStatus;
use App\Enums\NoteKind;
use App\Enums\NoteStatus;
use App\Enums\Priority;
use App\Enums\ProjectStatus;
use App\Enums\TaskEventKind;
use App\Enums\TaskStatus;
use App\Enums\TimeSource;
use App\Services\SyncTables;
use Illuminate\Foundation\Http\FormRequest;
use Illuminate\Validation\Rule;

/** Mirrors the app's DTOs. Anything a device sends that isn't listed here is dropped before it reaches a model. */
class SyncPushRequest extends FormRequest
{
    /** Rows per table per push. The app pushes its whole outbox, so a long offline spell can be large. */
    public const MAX_ROWS = 2000;

    public function rules(): array
    {
        $uuid = ['nullable', 'uuid'];
        $date = ['nullable', 'date'];
        $text = ['nullable', 'string', 'max:65535'];
        $name = ['required', 'string', 'max:255'];

        $tables = [
            'spaces' => [
                'name' => $name,
                'color_hex' => ['required', 'string', 'regex:/^#[0-9A-Fa-f]{6}([0-9A-Fa-f]{2})?$/'],
                'sort_order' => ['required', 'integer'],
            ],
            'projects' => [
                'space_id' => $uuid, 'name' => $name, 'deadline' => $date,
                'status' => ['required', Rule::enum(ProjectStatus::class)],
            ],
            'tasks' => [
                'space_id' => $uuid, 'project_id' => $uuid, 'parent_task_id' => $uuid, 'source_note_item_id' => $uuid,
                'title' => $name, 'notes' => $text,
                'status' => ['required', Rule::enum(TaskStatus::class)],
                'priority' => ['required', Rule::enum(Priority::class)],
                'effort_minutes' => ['nullable', 'integer', 'min:0', 'max:100000'],
                'planned_start' => $date, 'due_at' => $date, 'started_at' => $date, 'done_at' => $date,
                'external_party' => ['nullable', 'string', 'max:255'],
            ],
            'task_links' => [
                'from_task_id' => ['required', 'uuid'], 'to_task_id' => ['required', 'uuid', 'different:task_links.*.from_task_id'],
                'type' => ['required', Rule::enum(LinkType::class)],
                'lag_days' => ['required', 'integer', 'between:-365,365'],
                'expected_at' => $date,
            ],
            'task_events' => [
                'task_id' => ['required', 'uuid'],
                'kind' => ['required', Rule::enum(TaskEventKind::class)],
                'old_value' => $text, 'new_value' => $text, 'reason' => $text,
                'caused_by_task_id' => $uuid,
                'at' => ['required', 'date'],
            ],
            'commitments' => [
                'person' => $name, 'what' => ['required', 'string', 'max:65535'], 'due_at' => $date,
                'source' => ['nullable', 'string', 'max:255'],
                'status' => ['required', Rule::enum(CommitmentStatus::class)],
                'renegotiation_note' => $text, 'task_id' => $uuid,
            ],
            'captures' => [
                'raw_text' => $text,
                'status' => ['required', Rule::enum(CaptureStatus::class)],
                'suggestions_json' => ['nullable', 'string', 'json', 'max:65535'],
            ],
            'notes' => [
                'space_id' => $uuid, 'project_id' => $uuid, 'title' => $name,
                'body' => ['present', 'nullable', 'string', 'max:1000000'],
                'kind' => ['required', Rule::enum(NoteKind::class)],
                'status' => ['required', Rule::enum(NoteStatus::class)],
                'meeting_with' => ['nullable', 'string', 'max:255'], 'meeting_at' => $date,
                'calendar_event_id' => ['nullable', 'string', 'max:255'],
            ],
            'note_items' => [
                'note_id' => ['required', 'uuid'], 'text' => ['required', 'string', 'max:65535'],
                'kind' => ['required', Rule::enum(NoteItemKind::class)],
                'status' => ['required', Rule::enum(NoteItemStatus::class)],
                'person' => ['nullable', 'string', 'max:255'],
                'task_id' => $uuid, 'commitment_id' => $uuid, 'answer' => $text,
                'follow_up_at' => $date,
                'nudge_count' => ['required', 'integer', 'min:0'],
                'resolved_at' => $date,
            ],
            'time_entries' => [
                'task_id' => $uuid, 'started_at' => ['required', 'date'], 'ended_at' => $date,
                'source' => ['required', Rule::enum(TimeSource::class)],
            ],
        ];

        $rules = [];
        foreach ($tables as $table => $fields) {
            $rules[$table] = ['sometimes', 'nullable', 'array', 'list', 'max:'.self::MAX_ROWS];
            $rules["$table.*"] = ['array'];
            $rules["$table.*.id"] = ['required', 'uuid'];
            $rules["$table.*.created_at"] = ['required', 'date'];
            $rules["$table.*.updated_at"] = ['required', 'date'];
            $rules["$table.*.deleted_at"] = ['nullable', 'date'];
            foreach ($fields as $field => $rule) {
                $rules["$table.*.$field"] = $rule;
            }
        }

        return $rules;
    }

    /** @return array<string, list<array<string, mixed>>> */
    public function batch(): array
    {
        $validated = $this->validated();

        return collect(SyncTables::all())
            ->map(fn ($_, string $table) => $validated[$table] ?? [])
            ->all();
    }
}
