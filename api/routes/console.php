<?php

use Illuminate\Support\Facades\Schedule;

// Reminders and follow-ups run on the device (local notifications), so the server schedule is housekeeping only.
Schedule::command('sanctum:prune-expired --hours=24')->daily();
Schedule::command('queue:prune-failed --hours=168')->daily();
