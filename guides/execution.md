# Configure and run a client

[Jev](../README.md) · [All guides](README.md)

Choose the packages you need. The dependency injection example expects your application to supply its own credential.

## Installation

```bash
# --prerelease, because every version so far is one and the CLI does not consider
# pre-release versions unless asked.
dotnet add package Kkdev92.Jev --prerelease

# Optional: IHttpClientFactory and IServiceCollection integration.
dotnet add package Kkdev92.Jev.DependencyInjection --prerelease

# Optional: a guard, a router and a function for Microsoft.Extensions.AI.
dotnet add package Kkdev92.Jev.Extensions.AI --prerelease

# Optional: Microsoft.Extensions.AI.Evaluation metrics from a decision.
dotnet add package Kkdev92.Jev.Extensions.AI.Evaluation --prerelease
```

| Package | Purpose |
| --- | --- |
| `Kkdev92.Jev` | The client, decision plans, answers, errors, diagnostics |
| `Kkdev92.Jev.DependencyInjection` | `AddJev()`: a typed client over `IHttpClientFactory`, with the transport settings the client needs, optionally read from configuration |
| `Kkdev92.Jev.Extensions.AI` | A guard and a router for any `IChatClient`, and a decision as an `AIFunction` |
| `Kkdev92.Jev.Extensions.AI.Evaluation` | `JevEvaluator<T>`: an `IEvaluator` whose metrics all come from one decision |

With dependency injection:

```csharp
using Kkdev92.Jev;
using Kkdev92.Jev.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;

services.AddJev((provider, options) =>
{
    options.Credential = provider.GetRequiredService<IJevCredential>(); // yours: a secret store, a vault
    options.Timeout = TimeSpan.FromSeconds(15);
});

// JevClient is then an ordinary typed client: inject it where it is needed.
```

No credential is looked for on its own. Resolving `JevClient` with no credential set fails
immediately, naming the option, and a host that validates options on start fails there instead.

A complete console application, with error handling, is in
[`src/samples/Triage.Console`](../src/samples/Triage.Console/Program.cs).

## Per-call options

Each additional attempt can incur another charge. The SDK does not retry by default.

```csharp
await client.EvaluateAsync(text, plan, new JevRequestOptions
{
    Model = "jev-1.14.0",               // pin a version when results must stay comparable
    Timeout = TimeSpan.FromSeconds(5),
    AdditionalRetries = 2,              // 408, 429, 502, 503, 504 and 529 only
});
```

`jev-latest` is an alias that moves when TypeSafe ships a model. When confidence thresholds were
tuned on one version, pin it.

A request has to fit the model's context, which TypeSafe counts in tokens, per request and per
question; one that does not is refused with `400`, and `JevHttpException.ErrorType` is
`max_tokens_exceeded`. `UseLongContext = true` asks TypeSafe to raise both limits for that call.
TypeSafe documents long context as slower and less accurate than staying within the default
limits, so ask for it on the calls that need it; `JevClientOptions.UseLongContext` asks for it on
every evaluation. The limits are on TypeSafe's [models page](https://docs.typesafe.ai/models).

## Many states, one plan

Use the [triage plan](../README.md#build-a-decision-plan) and its `department`
handle. Each message is evaluated and billed separately.

```csharp
string[] messages = ["I was billed twice.", "The dashboard is down."];
var batch = await client.EvaluateManyAsync(messages, plan, new JevBatchOptions
{
    MaxConcurrency = 4,                          // the default; the client's ConcurrencyLimit still applies
    FailureMode = JevBatchFailureMode.Collect,   // carry on past a failed item; the default stops
});

foreach (var item in batch.Items)                // one per input, in input order
{
    if (item.Result is { } decision)
    {
        Console.WriteLine($"{item.Index}: {decision.Get(department).Value}");
    }
}
```

Every state is checked before the first is sent, and a list longer than `MaxItems`, 1,024 by
default, is refused. Each state is then one evaluation, under the client's deadline, retries and
admission like any other call, and billed as one. `EvaluateManyContentAsync` takes structured
states.

`FailFast`, the default, starts nothing new after a failure and throws `JevBatchException`, whose
`Snapshot` holds every outcome so far, the evaluations never started included. `Collect` records a
failed evaluation and carries on; anything that is not an SDK failure still stops the batch.
`OverallTimeout` and cancellation end a batch the same way, with `JevBatchTimeoutException` and
`JevBatchCanceledException`. Running a batch again sends again what had already succeeded, so read
the snapshot before replaying it. Each item's `Transmission` covers all of its attempts.

## Your own server

If a compatible server is already listening locally, replace `your-model`
with the name it serves. This sample mode sends no API key.

```bash
dotnet run --project src/samples/Triage.Console -- --local http://127.0.0.1:8080/ your-model "I was billed twice."
```

For your own code, the following client targets a server under the `/decision/` prefix.

```csharp
var client = new JevClient(httpClient, new JevClientOptions
{
    BaseAddress = new Uri("http://127.0.0.1:8080/decision/"),  // evaluations go to /decision/v1/systemone
    AllowLoopbackHttp = true,                                    // plain HTTP, to this machine only
    AuthenticationMode = JevAuthenticationMode.None,             // no key, no Authorization header
    DefaultModel = "your-model",                                 // jev-latest is TypeSafe's name
});
```

A server that serves the same API is used by pointing `BaseAddress` at it. Its path is a prefix:
the API's own paths are appended to it, so a server behind a gateway path works as it is.

Plain HTTP has to be allowed, in one of two ways: `AllowLoopbackHttp` for `localhost`, `127.0.0.1`
and `[::1]`, or `AllowedInsecureHttpOrigins` for an exact origin, port included, such as
`http://inference.lan:8080`. Everything else stays HTTPS. A key sent over plain HTTP travels in
clear text, so a server on another machine that asks for one belongs behind HTTPS.

The address is checked as written, before `Uri` normalizes it, so what reaches the wire is what was
configured: user information, a query, a fragment, an empty port, a `.` or `..` segment and an
encoded slash are refused.

`JevAuthenticationMode.None` sends no key. No credential is asked for, setting one is refused, and
so is an `HttpClient` that already carries an `Authorization` header by default. A call can choose
its own mode with `JevRequestOptions.AuthenticationMode`.

Such a server's model list, where it has one, is in a format of its own, which `GetModelsAsync`
refuses like any response outside the contract; name the model in `DefaultModel` instead.

## Settings from configuration

```csharp
// "Jev": { "BaseAddress": "https://api.typesafe.ai", "Timeout": "00:00:15", "AdditionalRetries": 2 }
services.AddJev(configuration.GetSection("Jev"), (provider, options) =>
{
    options.Credential = provider.GetRequiredService<IJevCredential>();
});
```

The section is read when the options are built, and the delegate runs after it, so code wins over
configuration. The keys are the names of `JevClientOptions` properties, durations are written as
`TimeSpan` values, and `AllowedInsecureHttpOrigins` is a list. A key the client does not know, or a
value it cannot read, fails options validation without echoing what was written. There is no key
for a credential: it comes from code.
