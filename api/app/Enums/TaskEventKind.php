<?php

namespace App\Enums;

/** Values match the app's snake_case JSON (ContractJson.Api). Only ever add new cases. */
enum TaskEventKind: string
{
    case Created = 'created';
    case Started = 'started';
    case Completed = 'completed';
    case Reopened = 'reopened';
    case Dropped = 'dropped';
    case DueChanged = 'due_changed';
    case PlannedStartChanged = 'planned_start_changed';
    case LinkAdded = 'link_added';
    case LinkRemoved = 'link_removed';
    case ForecastMoved = 'forecast_moved';
}
