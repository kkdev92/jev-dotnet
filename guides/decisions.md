# Choose questions and read the answers

[Jev](../README.md) · [All guides](README.md)

Start with the [client setup](../README.md#build-a-decision-plan) and
`using Kkdev92.Jev;`. Use the plan below in place of the triage plan.
Each evaluation sent to TypeSafe is billed, so run only the examples you need.

## Three kinds of question

```csharp
var builder = new JevDecisionPlanBuilder();

// Choice: one option from 1 to 255. The value can be anything: an enum, a string, your own struct.
var route = builder.AddChoice<int>("route", "Where should this be queued?",
[
    new(3, "standard"),
    new(1, "priority", "Outages, security reports, legal deadlines"),
]);

// Score: 2 to 10 ordered levels, low to high. A level can be text, or structured JSON.
var severity = builder.AddScore("severity", "How severe is the reported problem?",
[
    "Cosmetic",
    JevContent.FromJson("""{"level":"degraded","means":"a workaround exists"}"""),
    JevContent.FromJson("""{"level":"down","means":"no workaround"}"""),
]);

// Noul: yes or no, answered with the probability of yes. Criteria are optional, and one-sided is fine.
var refund = builder.AddNoul("refund", "Is the customer asking for money back?",
    new JevNoulCriteria("A refund, chargeback or credit", "Anything else"));

var plan = builder.Build();
```

Ids, labels and text are sent exactly as given — never trimmed, normalised or re-cased — and
compared ordinally. A question id is only a key: TypeSafe's
[page on questions](https://docs.typesafe.ai/primitives) says ids are for your code and are not
sent to the model. `default` instructions leave the field out; `JevContent.Null` sends an
explicit `null`.

An id can be left out where nothing outside the plan refers to it:
`builder.AddNoul("Does the customer need an answer today?")` names the question `q0`, the next one
left unnamed `q1`, and so on, skipping any id already taken. A generated id depends on the order
the questions were added in, so give one yourself to anything stored, compared across revisions of
a plan, or read by a person.

A fourth kind, the box question, finds where something is in an image. It is experimental, and
has [its own section](images.md#images-and-box-questions-experimental).

## Three ways to send the state

Choose one form. The text example supplies the `result` used below.

```csharp
var result = await client.EvaluateAsync("Our dashboard has been down since 9am.", plan);
```

For a typed object, supply your own `ticket` and source-generated JSON context.
For existing JSON, pass `conversationJson` to `JevContent.FromJson`. Passing a
JSON string to the text overload treats it as text.

```csharp
// Alternatives to the text call above
var fromObject = await client.EvaluateAsync(ticket, AppJsonContext.Default.Ticket, plan);
var fromJson = await client.EvaluateContentAsync(JevContent.FromJson(conversationJson), plan);
```

## Reading the answers

```csharp
var answer = result.Get(route);
Console.WriteLine($"Queue {answer.Value} ({answer.Label}), confidence {answer.Confidence:P0}");
double standardProbability = answer.GetProbability("standard");
double[] optionProbabilities = answer.Probabilities.ToArray();

var score = result.Get(severity);
Console.WriteLine($"Severity {score.Value:F2} on a 0–2 scale");
var highestLevel = score.Legend[2];
double refundProbability = result.Get(refund).Probability;

Console.WriteLine($"Model {result.ActualModel}, input tokens {result.Usage.InputTokens}");
var requestId = result.Metadata.RequestId;
```

A handle only reads a result of the plan it came from. Every question has exactly one answer, or
the call failed: there is no partial result to check for gaps.

## Scores in your own values

This example creates a new plan and uses its own result. Running it sends one evaluation.

```csharp
var priorityBuilder = new JevDecisionPlanBuilder();
var priority = priorityBuilder.AddScore<int>("priority", "How soon does this need an answer?",
[
    new(10, "This week"),
    new(50, "Tomorrow"),
    new(90, "Today"),
]);

var priorityResult = await client.EvaluateAsync("Our site is down.", priorityBuilder.Build());
var priorityAnswer = priorityResult.GetScore(priority);
Console.WriteLine($"Most likely value: {priorityAnswer.MostLikely}");
Console.WriteLine($"Expected position: {priorityAnswer.Value:F2}");
double tomorrowProbability = priorityAnswer.GetProbabilityOf(50);
int firstValue = priorityAnswer.GetLevel(0);
```

The levels are sent in the order they are listed, low to high. `Value` stays on the scale of their
positions: it is not an average of your values, which need not be numbers at all.
