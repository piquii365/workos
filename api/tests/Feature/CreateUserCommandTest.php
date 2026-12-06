<?php

namespace Tests\Feature;

use App\Models\User;
use Illuminate\Foundation\Testing\RefreshDatabase;
use Illuminate\Support\Facades\Hash;
use Tests\TestCase;

class CreateUserCommandTest extends TestCase
{
    use RefreshDatabase;

    public function test_it_creates_an_account(): void
    {
        $this->artisan('workos:user', ['email' => 'me@example.com', '--name' => 'Me'])
            ->expectsQuestion('Password', 'a long enough password')
            ->assertSuccessful();

        $user = User::where('email', 'me@example.com')->sole();
        $this->assertTrue(Hash::check('a long enough password', $user->password));
        $this->assertSame('Africa/Harare', $user->timezone);
    }

    public function test_it_rejects_a_bad_timezone(): void
    {
        $this->artisan('workos:user', ['email' => 'me@example.com', '--timezone' => 'Mars/Olympus'])
            ->expectsQuestion('Password', 'a long enough password')
            ->assertFailed();
    }
}
