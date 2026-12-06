<?php

namespace App\Models;

use App\Enums\NoteKind;
use App\Enums\NoteStatus;
use App\Models\Concerns\SyncsToDevices;
use Illuminate\Database\Eloquent\Model;

class Note extends Model
{
    use SyncsToDevices;

    protected $table = 'notes';

    protected $fillable = ['id', 'space_id', 'project_id', 'title', 'body', 'kind', 'status', 'meeting_with', 'meeting_at', 'calendar_event_id', 'created_at', 'updated_at', 'deleted_at'];

    protected function casts(): array
    {
        return [
            'kind' => NoteKind::class,
            'status' => NoteStatus::class,
            'meeting_at' => 'immutable_datetime',
        ];
    }
}
