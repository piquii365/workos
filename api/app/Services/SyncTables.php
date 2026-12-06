<?php

namespace App\Services;

use App\Models\Capture;
use App\Models\Commitment;
use App\Models\Note;
use App\Models\NoteItem;
use App\Models\Project;
use App\Models\Space;
use App\Models\Task;
use App\Models\TaskEvent;
use App\Models\TaskLink;
use App\Models\TimeEntry;
use Illuminate\Database\Eloquent\Model;

/** The synced tables, keyed by their name in the app's SyncBatchDto (snake_case). Parents before children. */
final class SyncTables
{
    /** @return array<string, class-string<Model>> */
    public static function all(): array
    {
        return [
            'spaces' => Space::class,
            'projects' => Project::class,
            'tasks' => Task::class,
            'task_links' => TaskLink::class,
            'task_events' => TaskEvent::class,
            'commitments' => Commitment::class,
            'captures' => Capture::class,
            'notes' => Note::class,
            'note_items' => NoteItem::class,
            'time_entries' => TimeEntry::class,
        ];
    }
}
