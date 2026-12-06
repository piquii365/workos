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
class ExplainImpactAgent implements Agent, HasStructuredOutput
{
    use Promptable;

    public function instructions(): string
    {
        return <<<'PROMPT'
        You get the result of a schedule calculation from a personal work tracker as JSON: which tasks move,
        by how many days, and what drives the delay. Explain it to the owner in two or three plain sentences,
        naming the tasks and dates that matter. Then give two to four concrete options they could take
        (cut scope, move a date, ask someone, drop a task). Use only facts in the JSON. Don't invent tasks,
        people or dates.
        PROMPT;
    }

    public function schema(JsonSchema $schema): array
    {
        return [
            'summary' => $schema->string()->required(),
            'options' => $schema->array()->required()->items($schema->string()),
        ];
    }
}
