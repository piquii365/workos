<?php

use Illuminate\Database\Migrations\Migration;
use Illuminate\Database\Schema\Blueprint;
use Illuminate\Support\Facades\Schema;

return new class extends Migration
{
    public function up(): void
    {
        Schema::table('users', function (Blueprint $t) {
            // Each user's change counter. Every synced row records the value at its last write, and a pull
            // asks for rows above the device's cursor. Unlike timestamps, it can't miss an edit that was made
            // offline and pushed late.
            $t->unsignedBigInteger('sync_version')->default(0);
            $t->string('timezone')->default('Africa/Harare');
        });
    }

    public function down(): void
    {
        Schema::table('users', fn (Blueprint $t) => $t->dropColumn(['sync_version', 'timezone']));
    }
};
