<?php

namespace App\Models\Concerns;

use App\Models\User;
use App\Services\SyncVersion;
use Illuminate\Database\Eloquent\Builder;
use Illuminate\Database\Eloquent\Concerns\HasUuids;
use Illuminate\Database\Eloquent\Relations\BelongsTo;
use Illuminate\Database\Eloquent\SoftDeletes;

/**
 * Shared by every table the app syncs. Ids are made on the device. Every write takes the owner's next
 * change counter, so a pull can ask "what changed after my cursor" without trusting any device clock.
 *
 * Ownership is explicit (scopeOwnedBy, the user relation), not a global auth() scope: queued jobs and the
 * scheduler have no signed-in user, so a global scope would hide every row from them.
 */
trait SyncsToDevices
{
    use HasUuids;
    use SoftDeletes;

    public static function bootSyncsToDevices(): void
    {
        static::saving(function (self $model): void {
            $model->sync_version = app(SyncVersion::class)->next($model->user_id);
        });
    }

    public function initializeSyncsToDevices(): void
    {
        $this->mergeHidden(['user_id', 'sync_version']);
        $this->mergeCasts([
            'created_at' => 'immutable_datetime',
            'updated_at' => 'immutable_datetime',
            'deleted_at' => 'immutable_datetime',
        ]);
    }

    /** Microseconds, like the device's version stamps. */
    public function getDateFormat(): string
    {
        return 'Y-m-d H:i:s.u';
    }

    /** @return BelongsTo<User, $this> */
    public function user(): BelongsTo
    {
        return $this->belongsTo(User::class);
    }

    /** @param Builder<static> $query */
    public function scopeOwnedBy(Builder $query, User|int $user): void
    {
        $query->where($this->qualifyColumn('user_id'), $user instanceof User ? $user->getKey() : $user);
    }

    /** The fields a device may send, in the order of the app's DTO. */
    public static function syncFields(): array
    {
        return (new static)->getFillable();
    }
}
