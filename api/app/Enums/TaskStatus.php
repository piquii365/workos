<?php

namespace App\Enums;

/** Values match the app's snake_case JSON (ContractJson.Api). Only ever add new cases. */
enum TaskStatus: string
{
    case Open = 'open';
    case InProgress = 'in_progress';
    case Waiting = 'waiting';
    case Done = 'done';
    case Dropped = 'dropped';
}
