# WorkOS API

Laravel 13 API for the WorkOS app. See the [root README](../README.md) for setup and design notes.

| Endpoint | Purpose |
|---|---|
| `POST /api/auth/token` | Email, password and device name in; a Sanctum token out. Throttled to 5 a minute. |
| `DELETE /api/auth/token` | Sign this device out. |
| `POST /api/sync` | Push changed rows. Last writer wins on `updated_at`. |
| `GET /api/sync?cursor=N` | Pull every row changed after cursor `N`, plus the new cursor. |
| `POST /api/captures/{id}/audio` | Voice capture upload. It's transcribed, then sorted, on the queue. |
| `POST /api/captures/{id}/confirm` | Turn accepted suggestions into tasks, promises and note items. Safe to retry. |
| `POST /api/ai/explain-impact` | Plain-words explanation of a schedule impact. |
| `POST /api/devices` | Register a push token, for when Firebase is added. |

AI calls go through `app/Ai/Contracts`. The laravel/ai implementations live in `app/Ai/Gateways`, and they log tokens to `ai_usage`.
Tests swap in fakes, so they never call a model.
