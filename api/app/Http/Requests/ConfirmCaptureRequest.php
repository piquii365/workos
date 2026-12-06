<?php

namespace App\Http\Requests;

use Illuminate\Foundation\Http\FormRequest;

/** The app's ConfirmCaptureRequestDto: the suggestions the owner kept, possibly edited. */
class ConfirmCaptureRequest extends FormRequest
{
    public function rules(): array
    {
        $str = ['nullable', 'string', 'max:255'];

        return [
            'items' => ['present', 'array', 'list', 'max:20'],
            'items.*.kind' => ['required', 'in:task,commitment,note_item,waiting_on'],
            'items.*.title' => $str,
            'items.*.space' => $str,
            'items.*.project' => $str,
            'items.*.due' => ['nullable', 'date'],
            'items.*.effort_minutes' => ['nullable', 'integer', 'min:0', 'max:100000'],
            'items.*.priority' => ['nullable', 'in:low,normal,high,urgent'],
            'items.*.person' => $str,
            'items.*.what' => ['nullable', 'string', 'max:2000'],
            'items.*.blocked_by_task_id' => ['nullable', 'uuid'],
            'items.*.reason' => ['nullable', 'string', 'max:500'],
        ];
    }
}
