<?php

use Illuminate\Database\Migrations\Migration;
use Illuminate\Database\Schema\Blueprint;
use Illuminate\Support\Facades\Schema;

return new class extends Migration
{
    /** Columns every synced table shares: device-made uuid, owner, client timestamps, soft delete, change counter. */
    private function synced(string $table, Closure $columns): void
    {
        Schema::create($table, function (Blueprint $t) use ($columns) {
            $t->uuid('id')->primary();
            $t->foreignId('user_id')->constrained()->cascadeOnDelete();
            $columns($t);
            $t->timestampsTz(6);
            $t->softDeletesTz('deleted_at', 6);
            $t->unsignedBigInteger('sync_version')->default(0);
            $t->index(['user_id', 'sync_version']);       // what a pull queries by
        });
    }

    public function up(): void
    {
        $this->synced('spaces', function (Blueprint $t) {
            $t->string('name');
            $t->string('color_hex', 9)->default('#4F6BED');
            $t->integer('sort_order')->default(0);
        });

        $this->synced('projects', function (Blueprint $t) {
            $t->uuid('space_id')->nullable();
            $t->string('name');
            $t->timestampTz('deadline', 6)->nullable();
            $t->string('status')->default('active');
        });

        $this->synced('tasks', function (Blueprint $t) {
            $t->uuid('space_id')->nullable();
            $t->uuid('project_id')->nullable()->index();
            $t->uuid('parent_task_id')->nullable();
            $t->uuid('source_note_item_id')->nullable();
            $t->string('title');
            $t->text('notes')->nullable();
            $t->string('status')->default('open')->index();
            $t->string('priority')->default('normal');
            $t->unsignedInteger('effort_minutes')->nullable();
            $t->timestampTz('planned_start', 6)->nullable();
            $t->timestampTz('due_at', 6)->nullable()->index();
            $t->timestampTz('started_at', 6)->nullable();
            $t->timestampTz('done_at', 6)->nullable();
            $t->string('external_party')->nullable();
        });

        $this->synced('task_links', function (Blueprint $t) {
            $t->uuid('from_task_id')->index();
            $t->uuid('to_task_id')->index();
            $t->string('type');
            $t->integer('lag_days')->default(0);
            $t->timestampTz('expected_at', 6)->nullable();
        });

        $this->synced('task_events', function (Blueprint $t) {
            $t->uuid('task_id')->index();
            $t->string('kind');
            $t->text('old_value')->nullable();
            $t->text('new_value')->nullable();
            $t->text('reason')->nullable();
            $t->uuid('caused_by_task_id')->nullable()->index();
            $t->timestampTz('at', 6);
        });

        $this->synced('commitments', function (Blueprint $t) {
            $t->string('person');
            $t->text('what');
            $t->timestampTz('due_at', 6)->nullable();
            $t->string('source')->nullable();
            $t->string('status')->default('open');
            $t->text('renegotiation_note')->nullable();
            $t->uuid('task_id')->nullable();
        });

        $this->synced('captures', function (Blueprint $t) {
            $t->text('raw_text')->nullable();
            $t->string('status')->default('new');
            $t->json('suggestions_json')->nullable();
            $t->string('audio_path')->nullable();          // server-only: never sent to devices
        });

        $this->synced('notes', function (Blueprint $t) {
            $t->uuid('space_id')->nullable();
            $t->uuid('project_id')->nullable();
            $t->string('title');
            $t->longText('body')->default('');
            $t->string('kind')->default('quick');
            $t->string('status')->default('open');
            $t->string('meeting_with')->nullable();
            $t->timestampTz('meeting_at', 6)->nullable();
            $t->string('calendar_event_id')->nullable();
        });

        $this->synced('note_items', function (Blueprint $t) {
            $t->uuid('note_id')->index();
            $t->text('text');
            $t->string('kind')->default('action');
            $t->string('status')->default('open');
            $t->string('person')->nullable();
            $t->uuid('task_id')->nullable();
            $t->uuid('commitment_id')->nullable();
            $t->text('answer')->nullable();
            $t->timestampTz('follow_up_at', 6)->nullable();
            $t->unsignedInteger('nudge_count')->default(0);
            $t->timestampTz('resolved_at', 6)->nullable();
            $t->index(['status', 'follow_up_at']);
        });

        $this->synced('time_entries', function (Blueprint $t) {
            $t->uuid('task_id')->nullable();
            $t->timestampTz('started_at', 6);
            $t->timestampTz('ended_at', 6)->nullable();
            $t->string('source')->default('timer');
        });

        Schema::create('devices', function (Blueprint $t) {
            $t->id();
            $t->foreignId('user_id')->constrained()->cascadeOnDelete();
            $t->string('name');
            $t->string('push_token')->unique();
            $t->string('platform', 20);
            $t->timestamps();
        });

        // Tokens per user per call: you need this before you can price anything
        Schema::create('ai_usage', function (Blueprint $t) {
            $t->id();
            $t->foreignId('user_id')->nullable()->constrained()->nullOnDelete();
            $t->string('agent');
            $t->unsignedInteger('input_tokens')->default(0);
            $t->unsignedInteger('output_tokens')->default(0);
            $t->timestamp('created_at')->useCurrent();
            $t->index(['user_id', 'created_at']);
        });
    }

    public function down(): void
    {
        foreach (['ai_usage', 'devices', 'time_entries', 'note_items', 'notes', 'captures', 'commitments',
            'task_events', 'task_links', 'tasks', 'projects', 'spaces'] as $table) {
            Schema::dropIfExists($table);
        }
    }
};
