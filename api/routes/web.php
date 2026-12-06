<?php

use Illuminate\Support\Facades\Route;

// API only: the app talks to /api. /up is the health check.
Route::get('/', fn () => response()->json(['app' => 'WorkOS API']));
