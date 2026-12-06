<?php

namespace App\Models;

use App\Enums\TaskEventKind;
use App\Models\Concerns\SyncsToDevices;
use Illuminate\Database\Eloquent\Model;

class TaskEvent extends Model
{
    use SyncsToDevices;

    protected $table = 'task_events';

    protected $fillable = ['id', 'task_id', 'kind', 'old_value', 'new_value', 'reason', 'caused_by_task_id', 'at', 'created_at', 'updated_at', 'deleted_at'];

    protected function casts(): array
    {
        return [
            'kind' => TaskEventKind::class,
            'at' => 'immutable_datetime',
        ];
    }
}
