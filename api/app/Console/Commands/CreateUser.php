<?php

namespace App\Console\Commands;

use App\Models\User;
use Illuminate\Console\Attributes\Description;
use Illuminate\Console\Attributes\Signature;
use Illuminate\Console\Command;
use Illuminate\Support\Facades\Validator;

use function Laravel\Prompts\password;

/** There's no public sign-up: this is how an account is made, or its password reset. */
#[Signature('workos:user {email} {--name=} {--timezone=Africa/Harare}')]
#[Description('Create a WorkOS account, or reset its password')]
class CreateUser extends Command
{
    public function handle(): int
    {
        $data = [
            'email' => $this->argument('email'),
            'name' => $this->option('name') ?? strstr((string) $this->argument('email'), '@', true),
            'timezone' => $this->option('timezone'),
            'password' => password('Password', required: true, validate: fn (string $v) => strlen($v) < 12 ? 'Use at least 12 characters.' : null),
        ];

        $validator = Validator::make($data, [
            'email' => ['required', 'email'],
            'name' => ['required', 'string', 'max:255'],
            'timezone' => ['required', 'timezone:all'],
        ]);
        if ($validator->fails()) {
            foreach ($validator->errors()->all() as $error) {
                $this->error($error);
            }

            return self::FAILURE;
        }

        $user = User::updateOrCreate(['email' => $data['email']], $data);
        $this->info(($user->wasRecentlyCreated ? 'Created ' : 'Updated ').$user->email);

        return self::SUCCESS;
    }
}
