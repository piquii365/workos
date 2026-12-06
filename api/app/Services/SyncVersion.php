<?php

namespace App\Services;

use Illuminate\Support\Facades\DB;

/**
 * Hands out a user's next change counter. The increment takes the user row's write lock, so concurrent
 * writers for one user queue behind each other and each committed row carries a distinct counter.
 */
class SyncVersion
{
    public function next(int $userId): int
    {
        return DB::transaction(function () use ($userId): int {
            DB::table('users')->where('id', $userId)->increment('sync_version');

            return (int) DB::table('users')->where('id', $userId)->value('sync_version');
        });
    }

    public function current(int $userId): int
    {
        return (int) DB::table('users')->where('id', $userId)->value('sync_version');
    }
}
