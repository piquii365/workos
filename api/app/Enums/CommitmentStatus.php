<?php

namespace App\Enums;

/** Values match the app's snake_case JSON (ContractJson.Api). Only ever add new cases. */
enum CommitmentStatus: string
{
    case Open = 'open';
    case Kept = 'kept';
    case Broken = 'broken';
    case Renegotiated = 'renegotiated';
}
