<?php

namespace App\Enums;

/** Values match the app's snake_case JSON (ContractJson.Api). Only ever add new cases. */
enum ProjectStatus: string
{
    case Active = 'active';
    case OnHold = 'on_hold';
    case Done = 'done';
    case Cancelled = 'cancelled';
}
