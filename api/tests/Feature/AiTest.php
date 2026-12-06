<?php

namespace Tests\Feature;

use App\Ai\Agents\ExplainImpactAgent;
use App\Ai\Agents\SortCaptureAgent;
use App\Ai\Gateways\LaravelAiCaptureSorter;
use App\Models\AiUsage;
use App\Models\User;
use Illuminate\Foundation\Testing\RefreshDatabase;
use Laravel\Sanctum\Sanctum;
use Tests\TestCase;

class AiTest extends TestCase
{
    use RefreshDatabase;

    public function test_the_sorter_prompts_the_agent_and_records_usage(): void
    {
        SortCaptureAgent::fake([['items' => [['kind' => 'task', 'title' => 'Pay rent']]]]);
        $user = User::factory()->create();
        $context = ['today' => 'Monday 2026-12-07', 'timezone' => 'Africa/Harare', 'spaces' => ['Home'], 'projects' => [], 'open_tasks' => []];

        $items = app(LaravelAiCaptureSorter::class)->sort($user, 'pay rent', $context);

        $this->assertSame('Pay rent', $items[0]['title']);
        SortCaptureAgent::assertPrompted('pay rent');
        $this->assertSame('sort_capture', AiUsage::sole()->agent);
    }

    public function test_the_sort_prompt_names_only_the_owners_spaces_and_tasks(): void
    {
        $agent = new SortCaptureAgent(['today' => 'Monday 2026-12-07', 'timezone' => 'Africa/Harare', 'spaces' => ['Home', 'Work'],
            'projects' => [], 'open_tasks' => [['id' => 'abc', 'title' => 'Get figures']]]);

        $prompt = $agent->instructions();

        $this->assertStringContainsString('Spaces: Home, Work', $prompt);
        $this->assertStringContainsString('Projects: (none)', $prompt);
        $this->assertStringContainsString('- abc: Get figures', $prompt);
    }

    public function test_explain_impact_returns_the_apps_dto(): void
    {
        ExplainImpactAgent::fake([['summary' => 'Launch slips 3 days.', 'options' => ['Cut scope', 'Ask Tendai']]]);
        Sanctum::actingAs(User::factory()->create());

        $this->postJson('/api/ai/explain-impact', ['task' => 'Launch', 'days_moved' => 3])
            ->assertOk()
            ->assertExactJson(['summary' => 'Launch slips 3 days.', 'options' => ['Cut scope', 'Ask Tendai']]);
    }

    public function test_explain_impact_refuses_an_empty_body(): void
    {
        Sanctum::actingAs(User::factory()->create());

        $this->postJson('/api/ai/explain-impact', [])->assertUnprocessable();
    }
}
