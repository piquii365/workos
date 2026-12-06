<?php

use App\Http\Controllers\Api\AiController;
use App\Http\Controllers\Api\AuthController;
use App\Http\Controllers\Api\CaptureController;
use App\Http\Controllers\Api\DeviceController;
use App\Http\Controllers\Api\SyncController;
use Illuminate\Support\Facades\Route;

Route::post('auth/token', [AuthController::class, 'store'])->middleware('throttle:login');

Route::middleware(['auth:sanctum', 'throttle:api'])->group(function () {
    Route::delete('auth/token', [AuthController::class, 'destroy']);

    Route::get('sync', [SyncController::class, 'pull']);
    Route::post('sync', [SyncController::class, 'push']);

    Route::post('captures/{capture}/audio', [CaptureController::class, 'audio'])->whereUuid('capture');
    Route::post('captures/{capture}/confirm', [CaptureController::class, 'confirm'])->whereUuid('capture');

    Route::post('ai/explain-impact', [AiController::class, 'explainImpact'])->middleware('throttle:ai');

    Route::post('devices', [DeviceController::class, 'store']);
});
