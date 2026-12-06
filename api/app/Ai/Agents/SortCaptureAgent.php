<?php

namespace App\Ai\Agents;

use Illuminate\Contracts\JsonSchema\JsonSchema;
use Laravel\Ai\Attributes\Timeout;
use Laravel\Ai\Attributes\UseCheapestModel;
use Laravel\Ai\Contracts\Agent;
use Laravel\Ai\Contracts\HasStructuredOutput;
use Laravel\Ai\Promptable;

#[UseCheapestModel]
#[Timeout(60)]
class SortCaptureAgent implements Agent, HasStructuredOutput
{
    use Promptable;

    /** @param  array{today: string, timezone: string, spaces: list<string>, projects: list<string>, open_tasks: list<array{id: string, title: string}>}  $context */
    public function __construct(private readonly array $context) {}

    public function instructions(): string
    {
        $c = $this->context;
        $tasks = collect($c['open_tasks'])->map(fn ($t) => "- {$t['id']}: {$t['title']}")->implode("\n") ?: '(none)';

        return <<<PROMPT
        You sort one person's quick capture into items for their work tracker. Split it into as few items as it
        really holds; most captures hold one.

        Kinds:
        - task: something they must do.
        - commitment: something they promised someone else ("I'll send Tendai the report by Friday").
        - waiting_on: something they are waiting for from someone else.
        - note_item: anything worth keeping that isn't an action.

        Rules:
        - Today is {$c['today']} in {$c['timezone']}. Write due as an ISO 8601 date-time in that zone with
          its offset, or null when no date is stated or clearly implied. Never invent a date.
        - space and project: use one of the names below exactly, or null. Never make up a new one.
        - effort_minutes only when stated or obvious; priority is low, normal, high or urgent, default normal.
        - person: the other person for commitment and waiting_on, else null. what: the promise in their words.
        - blocked_by_task_id: the id of an open task below only if the capture says this waits on it.
        - reason: one short line on why you chose this kind.

        Spaces: {$this->names($c['spaces'])}
        Projects: {$this->names($c['projects'])}
        Open tasks:
        {$tasks}
        PROMPT;
    }

    public function schema(JsonSchema $schema): array
    {
        $nullableString = fn (string $description) => $schema->string()->nullable()->required()->description($description);

        return [
            'items' => $schema->array()->required()->items($schema->object([
                'kind' => $schema->string()->required()->enum(['task', 'commitment', 'note_item', 'waiting_on']),
                'title' => $nullableString('Short imperative title'),
                'space' => $nullableString('An existing space name, or null'),
                'project' => $nullableString('An existing project name, or null'),
                'due' => $nullableString('ISO 8601 date-time with offset, or null'),
                'effort_minutes' => $schema->integer()->nullable()->required(),
                'priority' => $schema->string()->nullable()->required()->enum(['low', 'normal', 'high', 'urgent']),
                'person' => $nullableString('The other person, or null'),
                'what' => $nullableString('What was promised or awaited, or null'),
                'blocked_by_task_id' => $nullableString('Id of an open task this waits on, or null'),
                'reason' => $nullableString('Why this kind, one line'),
            ])->withoutAdditionalProperties()),
        ];
    }

    /** @param  list<string>  $names */
    private function names(array $names): string
    {
        return $names === [] ? '(none)' : implode(', ', $names);
    }
}
