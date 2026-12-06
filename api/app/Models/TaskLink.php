<?php

namespace App\Models;

use App\Enums\LinkType;
use App\Models\Concerns\SyncsToDevices;
use Illuminate\Database\Eloquent\Model;

class TaskLink extends Model
{
    use SyncsToDevices;

    protected $table = 'task_links';

    protected $fillable = ['id', 'from_task_id', 'to_task_id', 'type', 'lag_days', 'expected_at', 'created_at', 'updated_at', 'deleted_at'];

    protected function casts(): array
    {
        return [
            'type' => LinkType::class,
            'lag_days' => 'integer',
            'expected_at' => 'immutable_datetime',
        ];
    }
}
