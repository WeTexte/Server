# WeText

Self-hosted messaging node for **WeText**, built with **C# (.NET 10)**, **SQLite** storage.

## Quick Start

### Option 1: Using Docker

```bash
docker compose up --build
```

Data (`wetext.db` and `public_key.pem`) is persisted in `./data`.

### Option 2: Locally (.NET 10 SDK)

```bash
dotnet run -- serve
```

### CLI Commands

```bash
dotnet run -- serve      # Start the HTTP API server
dotnet run -- tui        # Launch the terminal interface (coming soon)
dotnet run -- version    # Show the server version (-v, --version)
dotnet run -- help       # Show the help message (-h, --help)
```


## Configuration (Environment Variables)

| Variable | Default | Description |
| --- | --- | --- |
| `WETEXT_PORT` | `7874` | HTTP server listening port |
| `WETEXT_DATA_DIR` | `./data` | Directory containing `wetext.db` and `public_key.pem` |
| `WETEXT_SERVER_NAME` | `WeText Server` | Display name of the server |
| `WETEXT_ENV` | *(empty)* | If set to `dev`, generates a temporary RSA keypair and seeds test data if the database is empty |

In production, place the `public_key.pem` public key (fetched from the central web server via `POST /api/v1/auth/public-key`) in `WETEXT_DATA_DIR`.

## HTTP API (`/api/v1`)

All endpoints require an `Authorization: Bearer <jwt_token>` header.

### Node

* `POST /api/v1/node/load` — Registers or updates the user from their JWT, then returns server info, the user list, accessible channels, and the last 50 messages of the default channel.

### Messages

* `GET /api/v1/messages/{channel_id}/history?count=50&start=0` — Fetches message history for a channel (`count` between 1 and 100, `start` = optional cursor ID).
* `POST /api/v1/messages/{channel_id}/send` — Sends a message (`{ "content": "..." }`).
* `POST /api/v1/messages/{channel_id}/update` — Updates an existing message (`{ "message_id": 1, "content": "..." }`).
* `DELETE /api/v1/messages/{channel_id}/delete/{message_id}` — Deletes a message authored by the requester.
