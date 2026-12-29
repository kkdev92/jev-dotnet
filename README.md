# Kkdev92.Jev

<a name="features"></a><a name="why-kkdev92jev"></a>

**Turn a support message into a routing decision in C#.**

This unofficial .NET 10 SDK for TypeSafe's Jev (System One) API lets you ask
several questions in one evaluation. Define a plan once, then read each answer
through a typed handle.

[![NuGet](https://img.shields.io/nuget/v/Kkdev92.Jev)](https://www.nuget.org/packages/Kkdev92.Jev)
[![CI](https://github.com/kkdev92/jev-dotnet/actions/workflows/ci.yml/badge.svg)](https://github.com/kkdev92/jev-dotnet/actions)
[![OpenSSF Best Practices](https://www.bestpractices.dev/projects/14773/badge)](https://www.bestpractices.dev/projects/14773)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)

> **Status:** `0.3.1-alpha`. Public APIs may change before 1.0.

## Quick Start

Imagine a customer writes, “I was charged twice this month and need a refund
by Friday.” The [triage sample](src/samples/Triage.Console/Program.cs)
asks three questions in a single call.

| Question | What the application gets |
| --- | --- |
| Who should reply? | A `Department` value such as `Billing` |
| How frustrated is the customer? | A score across the levels you defined |
| Does this need a reply today? | The probability of a yes answer |

The results depend on the model and the question definitions.

### Run the sample

**Each run against TypeSafe is a billed evaluation.** Set `TYPESAFE_API_KEY`
in your environment and use fictional messages. From a checkout with the
[exact .NET SDK in global.json](global.json), run the following command at the repository root.

```bash
dotnet run --project src/samples/Triage.Console -- "I was charged twice this month and need a refund by Friday."
```

For an existing compatible local server, see [your own server](#your-own-server).

<a name="installation"></a><a name="platform-requirements"></a>

### Build a decision plan

To use the SDK in your own .NET 10 console app, install the package from
that project's directory. Running the code below makes a separate billed call.

```bash
dotnet add package Kkdev92.Jev --prerelease
```

```csharp
using Kkdev92.Jev;

// Build once, reuse for every message. The handles are how the answers are read back.
var builder = new JevDecisionPlanBuilder();

var department = builder.AddChoice<Department>(
    "department",
    "Which team should handle this message?",
    [
        new(Department.Billing, "billing", "Payments, invoices, refunds"),
        new(Department.Technical, "technical", "Bugs, outages, integrations"),
        new(Department.Sales, "sales", "Pricing, upgrades, new accounts"),
    ]);

var frustration = builder.AddScore(
    "frustration", "How frustrated is the customer?", ["Calm", "Frustrated", "Very angry"]);
var urgent = builder.AddNoul("urgent", "Does the customer need an answer today?");

var plan = builder.Build();

// One long-lived HttpClient. No timeout of its own: the client's deadline is the one that applies.
using var httpClient = new HttpClient(new SocketsHttpHandler { UseCookies = false, AllowAutoRedirect = false })
{
    Timeout = Timeout.InfiniteTimeSpan,
};

var client = new JevClient(httpClient, new JevClientOptions
{
    Credential = StaticJevCredential.FromEnvironmentVariable(), // TYPESAFE_API_KEY, read now and only now
});

var result = await client.EvaluateAsync("I was charged twice this month and need a refund by Friday.", plan);

Department team = result.Get(department).Value;          // e.g. Department.Billing
double mood = result.Get(frustration).Value;              // an expectation over 0..2, such as 1.05
double today = result.Get(urgent).Probability;            // the probability of yes

Console.WriteLine($"Team: {team}. Frustration: {mood:F2}/2. Urgency: {today:P0}.");

enum Department { Billing, Technical, Sales }
```

The example opts in to reading the key from the environment. In a service,
reuse the plan and HTTP client. Read [error handling](guides/operations.md#handle-errors)
before retrying a failed evaluation. A request may already have been processed.

<a name="table-of-contents"></a><a name="documentation"></a>
<a name="three-kinds-of-question"></a><a name="three-ways-to-send-the-state"></a><a name="reading-the-answers"></a>
<a name="per-call-options"></a><a name="handle-errors"></a><a name="observe"></a>

## Usage

[Choose question types](guides/decisions.md) · [Per-call options](guides/execution.md#per-call-options) · [Inspect errors and traces](guides/operations.md) · [Browse all guides](guides/README.md)

### Many states, one plan

[Evaluate several messages](guides/execution.md#many-states-one-plan) with a shared plan.
Each state still incurs a separate evaluation.

### Scores in your own values

[Map levels to application values](guides/decisions.md#scores-in-your-own-values)
when an index alone would be hard to interpret.

### Your own server

[Configure a compatible endpoint](guides/execution.md#your-own-server)
and check the differences in model discovery and authentication.

### Settings from configuration

[Register a typed client](guides/execution.md#settings-from-configuration)
and supply credentials separately.

### With Microsoft.Extensions.AI

[Guard or route requests, expose a function or score evaluations](guides/ai.md).

### Images and box questions (experimental)

[Try image input](guides/images.md) after reviewing the experimental API and service limits.

<a name="security-and-privacy"></a><a name="what-is-guaranteed"></a><a name="how-it-works"></a>

## Known Limitations

The API does not stream answers. Some response shapes, including overload
errors, have only been checked offline. See [tested behavior and limits](guides/contract.md)
and [what diagnostics record](guides/contract.md#security-and-privacy).

<a name="contributing"></a><a name="support--maintenance-policy"></a>

## Help and contributions

Read the [project guide](PROJECT_GUIDE.md) before opening an issue or working on a change.
It covers [bug reports](PROJECT_GUIDE.md#reporting-a-problem), [development](PROJECT_GUIDE.md#development-instructions) and [verification](PROJECT_GUIDE.md#verifying-a-change).
Report vulnerabilities [privately](SECURITY.md).

[Changes](CHANGELOG.md) · [Contributing](https://github.com/kkdev92/.github/blob/main/CONTRIBUTING.md) · [Best-effort support](https://github.com/kkdev92/.github/blob/main/SUPPORT.md)

<a name="acknowledgments"></a>

## License

[MIT](LICENSE) · [NOTICE](NOTICE). The repository contains an extracted contract
with descriptions, examples and schema titles removed. The source OpenAPI
document is not redistributed. See [TypeSafe's terms](https://typesafe.ai/legal/terms).

This project is independent of TypeSafe. TypeSafe, Jev and System One are
used here to identify the service.
