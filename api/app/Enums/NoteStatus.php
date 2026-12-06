<?php

namespace App\Enums;

/** Values match the app's snake_case JSON (ContractJson.Api). Only ever add new cases. */
enum NoteStatus: string
{
    case Open = 'open';
    case Triaged = 'triaged';
    case Archived = 'archived';
}
