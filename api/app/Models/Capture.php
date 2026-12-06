<?php

namespace App\Models;

use App\Enums\CaptureStatus;
use App\Models\Concerns\SyncsToDevices;
use Illuminate\Database\Eloquent\Model;

class Capture extends Model
{
    use SyncsToDevices;

    protected $table = 'captures';

    protected $fillable = ['id', 'raw_text', 'status', 'suggestions_json', 'created_at', 'updated_at', 'deleted_at'];

    protected function casts(): array
    {
        return [
            'status' => CaptureStatus::class,
        ];
    }

    /** audio_path is server-only: hidden from devices, and not fillable from a push. */
    protected $hidden = ['audio_path'];
}
