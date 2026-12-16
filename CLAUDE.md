# CLAUDE.md

Dataflow is a .NET 10 API (Fontys Greentech) that collects species observations (*waarnemingen*) from NDFF/GBIF for a bounding box and date range, using two LLM agents.

## Commands

```powershell
dotnet build
dotnet test Dataflow.Core.Tests          # no external services needed
dotnet test Dataflow.IntegrationTests    # needs Docker (Testcontainers starts Redis)
dotnet run --project Dataflow.Api
dotnet format --verify-no-changes        # CI lint job (allowed to fail)
docker compose -f dev/docker-compose.yml up -d   # local Redis and Seq (UI on http://localhost:8081)
```

Running the API needs an API key per agent, as user secrets on `Dataflow.Api`:

```powershell
dotnet user-secrets set "AgentOptions:Agents:Formatting:ApiKey" "<key>" --project Dataflow.Api
dotnet user-secrets set "AgentOptions:Agents:Comparison:ApiKey" "<key>" --project Dataflow.Api
```

The Development settings also expect an NDFF MCP server on `http://localhost:5000/mcp` and Seq on `http://localhost:5341`. If an MCP server fails to connect at startup, the app still starts, but jobs for an agent that uses it fail until the app is restarted.

`--generate-telemetry` and `--generate-load` start the test generators for monitoring.

## Projects

- `Dataflow.Api`: controllers, request and response models, export modules.
- `Dataflow.Core`: agents, prompts (embedded resources in `Prompts/`), features, diagnostics.
- `Dataflow.ResultStore`: the `Waarneming` model and its JSON schema, job store, result store.
- `Dataflow.Monitoring.Generators`: test logs, traces, metrics and load.

## Request flow

1. `POST /orchestrator` calls `JobHandler.CreateJob`, which adds a job and returns its id at once.
2. The work runs in a background task with **its own DI scope**, because it outlives the request.
3. `WaarnemingHandler` runs `FormattingAgent` (collect), then `ComparisonAgent` (merge duplicates), and stores the `MergeResult` in `WaarnemingResultStore` under the job id.
4. `JobHandler` marks the job `Completed` or `Failed`.
5. `GET /orchestrator/{jobId}` returns the status; `GET /orchestrator/{jobId}/waarnemingen` returns the result.

## Things to know

- Agents are **scoped** and keep their own chat history. Do not register them as singletons.
- Store the result before marking a job `Completed`; the waarnemingen endpoint relies on that order.
- Jobs live in memory (`JobStore`), are lost on restart, and finished ones are dropped after `ResultStore:ExpirationTimeInHours`. Results live in a SQLite cache on disk and expire after `ResultStore:ExpirationTimeInHours` without being read. This is why the deployment runs one replica.
- `AddDataflowCore` also registers a Redis `IDistributedCache`, but the SQLite registration that follows it wins.
- The `Waarneming` `[Description]` and `[JsonPropertyName]` attributes form the schema sent to the agents. Changing them changes the prompts. `Id`, `JobId` and `CreatedAt` are filled in by our code, not by the model.
- Endpoints return HTTP 200 with `errored: true` in `OrchestratorResponse<T>` for not-found cases.
- `ExportController` still exports hard-coded sample data; it is not linked to jobs yet.
- Tests must not call a real model. See `Dataflow.Core.Tests/Agents/AgentChatHistoryTests.cs` for faking `IChatCompletionService`.

## Conventions

- `ImplicitUsings` is off: write every `using`.
- Nullable warnings are errors.
- Domain names are Dutch (`Waarneming`, `Coordinaten`); other code is English.
- Longitude comes before latitude in `Coordinaten`.
- Line endings and indentation follow `.editorconfig`.
- A new project referenced by the API also needs a `COPY` line in `Dataflow.Api/Dockerfile`.

## CI/CD

- CI builds and tests pull requests to `main`, `develop` and `release/**`.
- A push to `main` builds the image to GHCR; Flux then updates the cluster (`k8s/`, `clusters/`).
- `*.sops.yaml` files in `k8s/` are encrypted. Never commit private keys.
