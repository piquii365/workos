# WorkOS

A personal work tracker. Tasks, promises, notes, quick captures sorted by AI, and an impact graph
that shows what a slip pushes back. It works offline first and syncs to its own API.

| Folder | What | Stack |
|---|---|---|
| `app/` | Android and Windows app | .NET 10 MAUI, CommunityToolkit.Mvvm, SQLite |
| `api/` | Sync and AI server | Laravel 13, Sanctum, laravel/ai |

## App layout

`app/src/WorkOS.Core` holds all logic, and has no MAUI dependency. Each feature keeps its parts together:

```
WorkOS.Core/<Feature>/
  Entities/     domain objects and their rules
  Dto/          wire format and mappers
  Interfaces/   what Logic needs from the outside
  Logic/        services and calculations
  Dal/          SQLite and HTTP implementations
  ViewModels/   what the pages bind to
```

The features are Tasks, Notes, Promises, Inbox, Projects, Time, Graph, Today, Auth, Sync, Reminders and Shared.
`tests/WorkOS.Core.Tests/Architecture/LayerRules.cs` fails the build if a layer reaches where it shouldn't,
for example Logic using Dal or anything using ViewModels.

`app/src/WorkOS` is the MAUI shell. It holds pages, platform services and DI wiring only.

## Run it

**API**:

```bash
cd api
composer install
cp .env.example .env && php artisan key:generate
php artisan migrate
php artisan workos:user you@example.com --name="You"   # there's no public sign-up
php artisan serve
php artisan queue:work                                 # AI sorting and transcription run on the queue
```

Set `OPENAI_API_KEY` in `.env` for capture sorting and transcription. Without it, captures still sync, but nothing sorts them.

**App**: open `app/WorkOS.slnx` in Visual Studio 2026 with the .NET MAUI workload, then run the Android emulator or Windows target.
Debug builds call `http://10.0.2.2:8000/api/` on Android and `http://localhost:8000/api/` on Windows (`AppConfig.cs`).

**Tests**:

```bash
cd app && dotnet test WorkOS.Core.slnx      # 103 tests, runs on Linux too
cd api && php artisan test                  # 36 tests
```

## Where this differs from the build guide, and why

| Guide | Here | Why |
|---|---|---|
| Pull "rows updated since my last pull" by `updated_at` | Server change counter (`users.sync_version`) as the cursor | Device clocks drift, and an edit made offline then pushed late carries an old time. The guide's pull would skip it for ever. |
| Push writes whatever the device sends | Fillable whitelist, FormRequest validation, ownership check, last writer wins on `updated_at` | Stops one user overwriting another's row by id, and stops an older edit beating a newer one. |
| Upload audio, then push the capture | Push, then upload audio, then pull | The server can't attach audio to a capture it hasn't received yet. |
| Global `auth()` scope on models | Explicit `ownedBy($user)` | Queued jobs have no signed-in user, so a global scope hides every row from them. |
| .NET 11 | .NET 10 | .NET 10 is the LTS release. |
| 500 errors treated as "offline" | `OfflineException` for network failures, `ApiException` for server errors | A server bug shouldn't look like bad signal. |
| Note reminders keyed by `noteitem:` but cancelled by `note:` | One key per note, re-planned after every decision | The old reminders never got cancelled. |
| Impact engine | Topological order that tolerates cycles | The guide's recursion overflows the stack on a dependency loop. |
| Note editor always created a new note | Opens the existing note by id | Tapping a note made a copy. |
| Follow-up ladder | Uses the real nudge count | The ladder stopped after the first nudge. |
| Server jobs for reminders, follow-ups and the Friday review | Not built: reminders and follow-ups run on the device as local notifications | Running them in two places would double the nudges and fight over `nudge_count`. Add them when Firebase push exists. |
| Code in OneDrive | Git | OneDrive locks `bin/` and `obj/` mid-build, and it isn't version control. |

## Not done yet

- **Firebase push**: `devices` table and `POST /api/devices` are ready, but there's no sender.
- **Production API URL**: set it in `app/src/WorkOS/AppConfig.cs`, and serve over HTTPS. Debug builds allow cleartext, release builds don't.
- **Android release signing**: the keystore belongs outside the repo.
- **Pull paging**: one pull returns every change. That's fine for one person, but add paging before a first sync could be large.
- **Audio retention**: uploaded audio is kept. Decide how long to keep it.
