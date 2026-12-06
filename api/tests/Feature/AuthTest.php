<?php

namespace Tests\Feature;

use App\Models\User;
use Illuminate\Foundation\Testing\RefreshDatabase;
use Tests\TestCase;

class AuthTest extends TestCase
{
    use RefreshDatabase;

    public function test_a_device_gets_a_token_and_the_name(): void
    {
        $user = User::factory()->create(['name' => 'Piquii', 'password' => 'correct horse battery']);

        $this->postJson('/api/auth/token', ['email' => $user->email, 'password' => 'correct horse battery', 'device_name' => 'Pixel'])
            ->assertOk()
            ->assertJsonStructure(['token', 'name'])
            ->assertJsonPath('name', 'Piquii');
    }

    public function test_a_wrong_password_is_a_422_not_a_401(): void
    {
        $user = User::factory()->create();

        // 401 would make the app think an existing session expired.
        $this->postJson('/api/auth/token', ['email' => $user->email, 'password' => 'nope', 'device_name' => 'Pixel'])
            ->assertUnprocessable()
            ->assertJsonValidationErrors('email');
    }

    public function test_signing_in_again_on_a_device_replaces_its_token(): void
    {
        $user = User::factory()->create(['password' => 'correct horse battery']);
        $login = fn () => $this->postJson('/api/auth/token', ['email' => $user->email, 'password' => 'correct horse battery', 'device_name' => 'Pixel']);

        $login();
        $login();

        $this->assertSame(1, $user->tokens()->count());
    }

    public function test_sign_in_is_throttled(): void
    {
        $user = User::factory()->create();
        foreach (range(1, 5) as $_) {
            $this->postJson('/api/auth/token', ['email' => $user->email, 'password' => 'nope', 'device_name' => 'Pixel']);
        }

        $this->postJson('/api/auth/token', ['email' => $user->email, 'password' => 'nope', 'device_name' => 'Pixel'])
            ->assertTooManyRequests();
    }

    public function test_api_needs_a_token(): void
    {
        $this->getJson('/api/sync')->assertUnauthorized();
    }

    public function test_sign_out_revokes_the_token(): void
    {
        $user = User::factory()->create();
        $token = $user->createToken('Pixel')->plainTextToken;

        $this->withToken($token)->deleteJson('/api/auth/token')->assertNoContent();

        $this->assertSame(0, $user->tokens()->count());
    }
}
