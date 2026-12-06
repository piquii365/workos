<?php

namespace App\Services;

use App\Enums\CaptureStatus;
use App\Jobs\ProcessCapture;
use App\Models\Capture;
use App\Models\User;
use Carbon\CarbonImmutable;
use Illuminate\Database\Eloquent\Model;
use Illuminate\Support\Facades\DB;

/**
 * Push: last writer wins on updated_at, which is the device's own edit time. Pull: every row whose change
 * counter is above the device's cursor, so an edit pushed late by an offline device is still seen.
 */
class SyncService
{
    public function __construct(private readonly SyncVersion $versions) {}

    /**
     * @param  array<string, list<array<string, mixed>>>  $batch  validated rows, keyed like SyncTables
     * @return array{applied: int, skipped: int}
     */
    public function push(User $user, array $batch): array
    {
        $applied = 0;
        $skipped = 0;
        $newCaptures = [];

        DB::transaction(function () use ($user, $batch, &$applied, &$skipped, &$newCaptures): void {
            // One push at a time per user: the counter must rise in commit order.
            DB::table('users')->where('id', $user->id)->lockForUpdate()->first();

            foreach (SyncTables::all() as $key => $class) {
                foreach ($batch[$key] ?? [] as $row) {
                    $result = $this->apply($user, $class, $row);
                    $result === null ? $skipped++ : $applied++;

                    if ($result instanceof Capture && $result->wasRecentlyCreated
                        && $result->status === CaptureStatus::New && filled($result->raw_text)) {
                        $newCaptures[] = $result->id;
                    }
                }
            }
        });

        // After commit, so the job always finds the row.
        foreach ($newCaptures as $id) {
            ProcessCapture::dispatch($id);
        }

        return ['applied' => $applied, 'skipped' => $skipped];
    }

    /**
     * @return array<string, mixed> every table's changed rows plus the new cursor
     */
    public function pull(User $user, int $cursor): array
    {
        // Read the committed counter first, then only rows up to it: a push that commits in between
        // shows up on the next pull instead of being half-seen now.
        $upTo = $this->versions->current($user->id);
        $result = ['cursor' => $upTo];

        foreach (SyncTables::all() as $key => $class) {
            $result[$key] = $class::withTrashed()
                ->ownedBy($user)
                ->where('sync_version', '>', $cursor)
                ->where('sync_version', '<=', $upTo)
                ->orderBy('sync_version')
                ->get()
                ->all();
        }

        return $result;
    }

    /**
     * @param  class-string<Model>  $class
     * @param  array<string, mixed>  $row
     */
    private function apply(User $user, string $class, array $row): ?Model
    {
        /** @var Model|null $existing */
        $existing = $class::withTrashed()->find($row['id']);

        // Someone else's id: never overwrite, never reveal it exists.
        if ($existing !== null && (int) $existing->user_id !== $user->id) {
            return null;
        }

        // Older than what we hold: the other device's edit wins.
        $incoming = CarbonImmutable::parse($row['updated_at']);
        if ($existing !== null && $existing->updated_at !== null && $existing->updated_at->gte($incoming)) {
            return null;
        }

        // The app leaves null fields out of its JSON, so a missing field means "now empty", not "unchanged".
        // Devices always send whole rows; a partial row would otherwise keep a stale due date forever.
        $model = $existing ?? new $class;
        $model->forceFill(['user_id' => $user->id]);
        $model->fill(collect($model->getFillable())->mapWithKeys(fn (string $f) => [$f => $row[$f] ?? null])->all());
        $model->save();

        return $model;
    }
}
