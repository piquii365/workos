<?php

namespace App\Http\Controllers\Api;

use App\Ai\Contracts\ExplainsImpact;
use App\Http\Controllers\Controller;
use Illuminate\Http\JsonResponse;
use Illuminate\Http\Request;

class AiController extends Controller
{
    public const MAX_IMPACT_BYTES = 64 * 1024;

    public function explainImpact(Request $request, ExplainsImpact $explainer): JsonResponse
    {
        abort_if(strlen($request->getContent()) > self::MAX_IMPACT_BYTES, 413, 'That impact is too large to explain.');
        $impact = $request->json()->all();
        abort_if($impact === [], 422, 'Send the impact as a JSON object.');

        return response()->json($explainer->explain($request->user(), $impact));
    }
}
