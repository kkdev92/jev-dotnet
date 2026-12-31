# Integrate with Microsoft.Extensions.AI

[Jev](../README.md) · [All guides](README.md)

Select the optional package for guards and routing, or the evaluation package for metrics. [Package list](execution.md#installation).

## With Microsoft.Extensions.AI

Supply a configured `JevClient` named `judge` and an `IChatClient` named
`provider`. Each judgment sent to TypeSafe is billed. A request passing both
an input and an output guard can incur two evaluations plus provider charges.

```csharp
using Kkdev92.Jev;
using Kkdev92.Jev.Extensions.AI;
using Microsoft.Extensions.AI;

var questions = new JevDecisionPlanBuilder();
var abusive = questions.AddNoul("abusive", "Is the message abusive or harassing?");

var screen = new JevGuardPolicy(new JevProjection<JevGuardDecision>(questions.Build(), result =>
    result.Get(abusive).Probability switch
    {
        >= 0.9 => JevGuardDecision.Block,
        >= 0.5 => JevGuardDecision.Review,
        _ => JevGuardDecision.Allow,
    }));

// The judge is a JevClient of its own; provider is any IChatClient.
IChatClient chat = new ChatClientBuilder(provider)
    .UseJevGuard(judge, inputPolicy: screen)
    .Build();
```

An input policy is decided before the provider is called. `Allow` passes the request on, `Review`
throws `JevReviewRequiredException`, and `Block` throws `JevGuardRejectedException`, or answers
with `BlockedMessage` when `BlockBehavior` is `ReturnMessage`. An output policy decides on the
reply before it is returned. Streaming under an output policy is refused unless
`OutputStreamingMode` is `Buffer`, which holds the reply, within byte and update limits, until it
has been judged. A blocked reply has still been generated: a decision afterwards cannot undo what a
tool did meanwhile, so authorize tools where they run.

The updates a buffered stream releases are copies with the text, the role, the identifiers, the
finish reason and the usual token counts. The provider's raw representation, additional properties
and annotations are not in them, and content other than text and usage, such as a function call,
fails the call. A call that does not stream returns the provider's own response.

`JevRoutingChatClient<TRoute>` judges each request and sends it to the `IChatClient` registered for
the route the decision picks, to a fallback, or nowhere: `RequireReview()` throws, as the guard
does. `JevAIFunction.Create` exposes a decision as an `AIFunction` a model can call, with one
argument, `state`, the text to judge, and your projection, serialized through the `JsonTypeInfo`
and schema you give it, as the result.

`JevEvaluator<T>`, in `Kkdev92.Jev.Extensions.AI.Evaluation`, turns one decision about a request and
its reply into as many named metrics as you define:

```csharp
using Kkdev92.Jev;
using Kkdev92.Jev.Extensions.AI;
using Kkdev92.Jev.Extensions.AI.Evaluation;

// Supply messages (IEnumerable<ChatMessage>) and reply (ChatResponse).

var review = new JevDecisionPlanBuilder();
var answered = review.AddNoul("answered", "Does the reply answer what the customer asked?");

var evaluator = new JevEvaluator<double>(judge,
    new JevProjection<double>(review.Build(), result => result.Get(answered).Probability),
    [
        JevMetric.Numeric<double>("answered", p => p),
        JevMetric.Boolean<double>("needs_follow_up", p => p < 0.5),
    ]);

var evaluation = await evaluator.EvaluateAsync(messages, reply);   // one evaluation, two metrics
```

What the judge sees is the conversation's text, as JSON: the last user message for an input policy
or a router, the assistant's reply for an output policy, and both for the evaluator.
`JevChatStateOptions` widens or narrows that, or replaces it with a projection of your own, and
content other than text is refused unless it is told to skip it. A decision is made on the messages
it is given, so stateful requests — a continuation token, background responses, and for a router a
conversation id — are refused.

Each decision is one evaluation, billed like any other: a request through a guard with both
policies is judged twice. `TotalTimeout` puts one deadline over all of it, the provider included,
and ends it with `JevPipelineTimeoutException`. The thresholds above are illustrations; calibrate
yours on your own data.

A pipeline with every piece — an input guard, a router, a buffered output guard, a function and an
evaluator, all against fakes — is in
[`src/tests/Kkdev92.Jev.AiAotSmokeTests`](../src/tests/Kkdev92.Jev.AiAotSmokeTests), which CI publishes
with Native AOT and runs. [`src/samples/Evaluation.Reporting`](../src/samples/Evaluation.Reporting/Program.cs)
stores an evaluation with Microsoft.Extensions.AI.Evaluation.Reporting, which the packages do not
reference.
