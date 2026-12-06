<?php

namespace App\Http\Controllers\Api;

use App\Http\Controllers\Controller;
use App\Models\Device;
use Illuminate\Http\Request;
use Illuminate\Http\Response;

/** Push tokens for server-sent notifications. Unused until Firebase is set up; reminders are local today. */
class DeviceController extends Controller
{
    public function store(Request $request): Response
    {
        $data = $request->validate([
            'name' => ['required', 'string', 'max:100'],
            'push_token' => ['required', 'string', 'max:4096'],
            'platform' => ['required', 'in:android,windows'],
        ]);

        // A token moves with the phone, not the account: take it over if another user had it.
        $device = Device::firstOrNew(['push_token' => $data['push_token']]);
        $device->user_id = $request->user()->id;
        $device->fill($data)->save();

        return response()->noContent();
    }
}
