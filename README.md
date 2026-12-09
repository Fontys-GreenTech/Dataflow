# Dataflow

## Secrets
``dotnet user-secrets set "AgentOptions:Agents:Formatting:ApiKey" "*************"``
``dotnet user-secrets set "AgentOptions:Agents:Validation:ApiKey" "*************"``

## Libraries and frameworks
- WolverineFx
- StackExchange.Redis

## Docs
- [LLM and workflow metrics](docs/llm-metrics.md): recording token usage, cost and workflow steps with `DataflowMetrics`
- Test generators (`Dataflow.Monitoring.Generators`), only active when the API is started with their argument:
  - `--generate-telemetry`: sample logs, traces and workflow/LLM metrics, every second.
  - `--generate-load`: steady CPU and memory load, to see the system metrics move (`Logging:LoadGenerator`: `CpuThreads`, `CpuUtilizationPercent`, `MemoryMegabytes`).
  - e.g. `dotnet run --project Dataflow.Api -- --generate-telemetry --generate-load`, or the `http (generate telemetry)` / `http (generate load)` launch profiles.
