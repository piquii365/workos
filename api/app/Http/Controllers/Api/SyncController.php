<?php

namespace App\Http\Controllers\Api;

use App\Http\Controllers\Controller;
use App\Http\Requests\SyncPushRequest;
use App\Services\SyncService;
use Illuminate\Http\JsonResponse;
use Illuminate\Http\Request;

class SyncController extends Controller
{
    public function __construct(private readonly SyncService $sync) {}

    public function push(SyncPushRequest $request): JsonResponse
    {
        return response()->json($this->sync->push($request->user(), $request->batch()));
    }

    public function pull(Request $request): JsonResponse
    {
        $cursor = (int) ($request->validate(['cursor' => ['nullable', 'integer', 'min:0']])['cursor'] ?? 0);

        return response()->json($this->sync->pull($request->user(), $cursor));
    }
}
