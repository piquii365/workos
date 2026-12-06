<?php

namespace App\Models;

use App\Enums\CommitmentStatus;
use App\Models\Concerns\SyncsToDevices;
use Illuminate\Database\Eloquent\Model;

class Commitment extends Model
{
    use SyncsToDevices;

    protected $table = 'commitments';

    protected $fillable = ['id', 'person', 'what', 'due_at', 'source', 'status', 'renegotiation_note', 'task_id', 'created_at', 'updated_at', 'deleted_at'];

    protected function casts(): array
    {
        return [
            'status' => CommitmentStatus::class,
            'due_at' => 'immutable_datetime',
        ];
    }
}
