<?php

namespace App\Enums;

/** Values match the app's snake_case JSON (ContractJson.Api). Only ever add new cases. */
enum LinkType: string
{
    case Blocks = 'blocks';
    case Related = 'related';
    case WaitingOn = 'waiting_on';
}
