<?php

namespace Tests\Support;

use Carbon\CarbonImmutable;
use Illuminate\Support\Str;

/** Rows shaped like the app's DTOs after ContractJson (snake_case, null fields left out, UTC with Z). */
final class SyncRows
{
    public static function stamp(string $time = '2026-12-07 08:00:00.123456'): string
    {
        return CarbonImmutable::parse($time, 'UTC')->format('Y-m-d\TH:i:s.u\Z');
    }

    public static function task(array $overrides = []): array
    {
        return array_merge([
            'id' => (string) Str::uuid(),
            'title' => 'Write the report',
            'status' => 'open',
            'priority' => 'normal',
            'due_at' => self::stamp('2026-12-10 15:00:00'),
            'created_at' => self::stamp(),
            'updated_at' => self::stamp(),
        ], $overrides);
    }

    public static function note(array $overrides = []): array
    {
        return array_merge([
            'id' => (string) Str::uuid(),
            'title' => 'Standup',
            'body' => "  [] indented action\n",
            'kind' => 'meeting',
            'status' => 'open',
            'created_at' => self::stamp(),
            'updated_at' => self::stamp(),
        ], $overrides);
    }

    public static function capture(array $overrides = []): array
    {
        return array_merge([
            'id' => (string) Str::uuid(),
            'raw_text' => 'Call Tendai about the budget by Friday',
            'status' => 'new',
            'created_at' => self::stamp(),
            'updated_at' => self::stamp(),
        ], $overrides);
    }
}
