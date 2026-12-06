<?php

namespace App\Models;

use App\Enums\NoteItemKind;
use App\Enums\NoteItemStatus;
use App\Models\Concerns\SyncsToDevices;
use Illuminate\Database\Eloquent\Model;

class NoteItem extends Model
{
    use SyncsToDevices;

    protected $table = 'note_items';

    protected $fillable = ['id', 'note_id', 'text', 'kind', 'status', 'person', 'task_id', 'commitment_id', 'answer', 'follow_up_at',
        'nudge_count', 'resolved_at', 'created_at', 'updated_at', 'deleted_at'];

    protected function casts(): array
    {
        return [
            'kind' => NoteItemKind::class,
            'status' => NoteItemStatus::class,
            'nudge_count' => 'integer',
            'follow_up_at' => 'immutable_datetime',
            'resolved_at' => 'immutable_datetime',
        ];
    }
}
