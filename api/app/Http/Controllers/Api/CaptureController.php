<?php

namespace App\Http\Controllers\Api;

use App\Enums\CaptureStatus;
use App\Http\Controllers\Controller;
use App\Http\Requests\ConfirmCaptureRequest;
use App\Jobs\TranscribeCapture;
use App\Models\Capture;
use App\Services\CaptureConfirmer;
use Illuminate\Http\Request;
use Illuminate\Http\Response;
use Illuminate\Support\Facades\DB;

class CaptureController extends Controller
{
    /** The capture row arrives by sync first, so the app pushes before it uploads. */
    public function audio(Request $request, string $capture): Response
    {
        $request->validate([
            'audio' => ['required', 'file', 'max:25600', 'mimetypes:audio/*,video/mp4,video/3gpp,application/octet-stream'],
        ]);
        $user = $request->user();

        $stored = DB::transaction(function () use ($request, $user, $capture): bool {
            $row = Capture::ownedBy($user)->lockForUpdate()->findOrFail($capture);
            if ($row->audio_path !== null) {
                return false;        // a retry after a lost answer
            }
            $file = $request->file('audio');
            $row->audio_path = $file->storeAs("captures/{$user->id}", $row->id.'.'.($file->guessExtension() ?? 'audio'));
            if ($row->status === CaptureStatus::New) {
                $row->status = CaptureStatus::Uploaded;
            }
            $row->save();

            return true;
        });

        if ($stored) {
            TranscribeCapture::dispatch($capture);
        }

        return response()->noContent();
    }

    public function confirm(ConfirmCaptureRequest $request, CaptureConfirmer $confirmer, string $capture): Response
    {
        $confirmer->confirm($request->user(), $capture, $request->validated('items'));

        return response()->noContent();
    }
}
