<?php

namespace App\Enums;

/** Values match the app's snake_case JSON (ContractJson.Api). Only ever add new cases. */
enum NoteItemStatus: string
{
    case Open = 'open';
    case BecameTask = 'became_task';
    case BecamePromise = 'became_promise';
    case Filed = 'filed';
    case Dismissed = 'dismissed';
    case Answered = 'answered';
}
