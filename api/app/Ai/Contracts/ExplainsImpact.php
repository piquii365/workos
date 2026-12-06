<?php

namespace App\Ai\Contracts;

use App\Models\User;

interface ExplainsImpact
{
    /**
     * Explain a schedule impact (the app's what-if or why-late result) in plain words.
     *
     * @param  array<string, mixed>  $impact
     * @return array{summary: string, options: list<string>}
     */
    public function explain(User $user, array $impact): array;
}
