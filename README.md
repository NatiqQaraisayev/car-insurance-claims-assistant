# car-insurance-claims-assistant

A car insurance claims assistant in .NET, built step by step while I learn AI engineering.

**Status:** early work. Today it is a console app that calls a model (a local one through Ollama, or
Anthropic's API), streams the answer, and logs the tokens and the cost of every call. It also reads accident reports
and turns them into checked records, and it can look up and change claims.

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

## Reading accident reports

`AccidentReportExtractor` turns a driver's report into a typed record: when, where, which vehicles, what
is damaged, and whether anyone was hurt or the police were told. C# code checks the record. If a check
fails, the model gets one chance to fix it. After that, the report is marked for a person to check.

The eval runs the extractor on invented reports and scores every field:

```
dotnet run --project src/ClaimsAssistant.Evals -- --Model:ReasoningEffort=None --Model:Temperature=0
```

Add `--Set=test` for the test set, `--Case=3` to run one report and print its record, and
`--MaxAttempts=1` to turn off the repair.

| Model | Dev set (12 reports) | Test set (8 reports) |
| --- | --- | --- |
| qwen3.5:4b, thinking off, temperature 0 | 170 of 172 fields (98.8%) | 89 of 100 fields (89%) |
| claude-haiku-5-5 | 172 of 172 fields (100%) | 98 of 100 fields (98%) |

All reports and plates are invented.

## The adjusters' assistant

The console app is now an assistant for the adjusters of NG Insurance, an invented insurer. It looks up
policies and claims, and changes a claim's status, through three tools: `GetPolicy`, `GetClaim` and
`UpdateClaimStatus`. The status rules, such as "no payment before approval", are checked in C#, and the
adjuster says yes before every change.

A second eval suite runs 12 requests and checks what the assistant did: which tools it called, the status
of each claim at the end, and the number of payments.

```
dotnet run --project src/ClaimsAssistant.Evals -- --Suite=tools --Model:ReasoningEffort=None --Model:Temperature=0
```

| Model | Cases passed (12) |
| --- | --- |
| qwen3.5:4b, thinking off, temperature 0 | 10 of 12 |
| claude-haiku-5-5 | 12 of 12 (two runs) |

The claims and policies are invented.


## License

MIT
