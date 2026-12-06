<?php

namespace App\Enums;

/** Values match the app's snake_case JSON (ContractJson.Api). Only ever add new cases. */
enum NoteKind: string
{
    case Quick = 'quick';
    case Meeting = 'meeting';
    case Idea = 'idea';
    case Reference = 'reference';
}
