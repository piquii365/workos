<?php

namespace App\Models;

use App\Models\Concerns\SyncsToDevices;
use Illuminate\Database\Eloquent\Model;

class Space extends Model
{
    use SyncsToDevices;

    protected $table = 'spaces';

    protected $fillable = ['id', 'name', 'color_hex', 'sort_order', 'created_at', 'updated_at', 'deleted_at'];

    protected function casts(): array
    {
        return [
            'sort_order' => 'integer',
        ];
    }
}
