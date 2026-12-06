<?php

namespace App\Providers;

use App\Ai\Contracts\ExplainsImpact;
use App\Ai\Contracts\SortsCaptures;
use App\Ai\Contracts\TranscribesAudio;
use App\Ai\Gateways\LaravelAiCaptureSorter;
use App\Ai\Gateways\LaravelAiImpactExplainer;
use App\Ai\Gateways\LaravelAiTranscriber;
use Illuminate\Cache\RateLimiting\Limit;
use Illuminate\Database\Eloquent\Model;
use Illuminate\Http\Request;
use Illuminate\Support\Facades\RateLimiter;
use Illuminate\Support\ServiceProvider;

class AppServiceProvider extends ServiceProvider
{
    /** AI sits behind small interfaces so tests, and a later provider switch, never touch callers. */
    public array $bindings = [
        SortsCaptures::class => LaravelAiCaptureSorter::class,
        ExplainsImpact::class => LaravelAiImpactExplainer::class,
        TranscribesAudio::class => LaravelAiTranscriber::class,
    ];

    public function boot(): void
    {
        // Lazy loading and silently dropped attributes are bugs; make them loud outside production.
        Model::shouldBeStrict(! $this->app->isProduction());

        RateLimiter::for('login', fn (Request $r) => Limit::perMinute(5)->by(mb_strtolower((string) $r->input('email')).'|'.$r->ip()));
        RateLimiter::for('api', fn (Request $r) => Limit::perMinute(120)->by($r->user()?->id ?: $r->ip()));
        RateLimiter::for('ai', fn (Request $r) => Limit::perMinute(10)->by($r->user()?->id ?: $r->ip()));
    }
}
