<?php

namespace App\Enums;

/** Values match the app's snake_case JSON (ContractJson.Api). Only ever add new cases. */
enum CaptureStatus: string
{
    case New = 'new';
    case Uploaded = 'uploaded';
    case Processed = 'processed';
    case Confirmed = 'confirmed';
    case Discarded = 'discarded';
}
