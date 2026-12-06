<?php

namespace App\Ai\Gateways;

use App\Ai\Agents\ExplainImpactAgent;
use App\Ai\Contracts\ExplainsImpact;
use App\Models\User;

class LaravelAiImpactExplainer implements ExplainsImpact
{
    use RecordsUsage;

    public function explain(User $user, array $impact): array
    {
        $response = (new ExplainImpactAgent)->prompt(json_encode($impact, JSON_THROW_ON_ERROR | JSON_UNESCAPED_UNICODE));
        $this->record($user, 'explain_impact', $response->usage);

        return [
            'summary' => (string) ($response['summary'] ?? ''),
            'options' => array_values(array_map('strval', $response['options'] ?? [])),
        ];
    }
}
