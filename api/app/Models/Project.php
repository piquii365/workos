<?php

namespace App\Models;

use App\Enums\ProjectStatus;
use App\Models\Concerns\SyncsToDevices;
use Illuminate\Database\Eloquent\Model;

class Project extends Model
{
    use SyncsToDevices;

    protected $table = 'projects';

    protected $fillable = ['id', 'space_id', 'name', 'deadline', 'status', 'created_at', 'updated_at', 'deleted_at'];

    protected function casts(): array
    {
        return [
            'deadline' => 'immutable_datetime',
            'status' => ProjectStatus::class,
        ];
    }
}
