<?php

namespace App\Enums;

/** Values match the app's snake_case JSON (ContractJson.Api). Only ever add new cases. */
enum NoteItemKind: string
{
    case Action = 'action';
    case Promise = 'promise';
    case Question = 'question';
    case Decision = 'decision';
    case Info = 'info';
}
