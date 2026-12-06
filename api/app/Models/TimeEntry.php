<?php

namespace App\Models;

use App\Enums\TimeSource;
use App\Models\Concerns\SyncsToDevices;
use Illuminate\Database\Eloquent\Model;

class TimeEntry extends Model
{
    use SyncsToDevices;

    protected $table = 'time_entries';

    protected $fillable = ['id', 'task_id', 'started_at', 'ended_at', 'source', 'created_at', 'updated_at', 'deleted_at'];

    protected function casts(): array
    {
        return [
            'source' => TimeSource::class,
            'started_at' => 'immutable_datetime',
            'ended_at' => 'immutable_datetime',
        ];
    }
}
