# car-insurance-claims-assistant

A car insurance claims assistant in .NET, built step by step while I learn AI engineering.

**Status:** early work. Today it is a console app that calls a model (a local one through Ollama, or
Anthropic's API), streams the answer, and logs the tokens and the cost of every call.

## The company and the data

NG Insurance is an invented company. All policies, claims and accident reports in this repository
are invented or synthetic. No real people, no real insurer's documents, and nothing from any client
project.

## Run it

You need the .NET 11 SDK and [Ollama](https://ollama.com) with the model `qwen3.5:4b`:

```
ollama pull qwen3.5:4b
dotnet run --project src/ClaimsAssistant.Cli
```

For Anthropic models, store a key in user secrets and choose the model on the command line:

```
dotnet user-secrets set "Model:ApiKey" <your key> --project src/ClaimsAssistant.Cli
dotnet run --project src/ClaimsAssistant.Cli -- --Model:Provider=Anthropic --Model:ModelId=claude-haiku-5-5
```

## License

MIT