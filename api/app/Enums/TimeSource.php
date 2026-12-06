<?php

namespace App\Enums;

/** Values match the app's snake_case JSON (ContractJson.Api). Only ever add new cases. */
enum TimeSource: string
{
    case Timer = 'timer';
    case CheckIn = 'check_in';
    case Manual = 'manual';
}
