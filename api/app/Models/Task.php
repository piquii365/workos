<?php

namespace App\Models;

use App\Enums\Priority;
use App\Enums\TaskStatus;
use App\Models\Concerns\SyncsToDevices;
use Illuminate\Database\Eloquent\Model;

class Task extends Model
{
    use SyncsToDevices;

    protected $table = 'tasks';

    protected $fillable = ['id', 'space_id', 'project_id', 'parent_task_id', 'source_note_item_id', 'title', 'notes', 'status', 'priority',
        'effort_minutes', 'planned_start', 'due_at', 'started_at', 'done_at', 'external_party', 'created_at', 'updated_at', 'deleted_at'];

    protected function casts(): array
    {
        return [
            'status' => TaskStatus::class,
            'priority' => Priority::class,
            'effort_minutes' => 'integer',
            'planned_start' => 'immutable_datetime',
            'due_at' => 'immutable_datetime',
            'started_at' => 'immutable_datetime',
            'done_at' => 'immutable_datetime',
        ];
    }
}
