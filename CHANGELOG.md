# Changelog

All notable changes to this project are documented in this file.

From 1.0.0 onward this project follows [Semantic Versioning](https://semver.org/spec/v2.0.0.html).
Pre-1.0 releases follow it in spirit; their breaking changes are marked **Breaking**.

The TypeSafe API version and the package version are **independent axes**. A new version of
TypeSafe's contract does not by itself cause a major bump: what decides the package version is
what changes for a caller of the package.

Each release records the contract it was generated from — the OpenAPI `info.version` and the
SHA-256 of the document TypeSafe served — because that is what actually determines the wire.

Dates are UTC, taken from when the packages went to nuget.org.

## [Unreleased]

## [0.3.2-alpha] - 2026-12-31

Generated from a newer snapshot of TypeSafe's contract: OpenAPI document `3.1.0`, `info.version`
`0.2.0` (document SHA-256 `9effe21f…989d917`, contract SHA-256 `13fe50c2…d2318e6b`). The public API
is unchanged.

### Changed

- `Kkdev92.Jev.Extensions.AI.Evaluation` takes exactly its own version of
  `Kkdev92.Jev.Extensions.AI`, whose internals it uses. Raising one without the other is reported
  when NuGet restores; it could have failed at run time.

### Fixed

- An error response whose JSON holds a string that does not decode, such as an escaped lone
  surrogate, is reported as the `JevHttpException` its status calls for, and is retried like any
  other when retries are on. It used to leave the call as an `InvalidOperationException`.
- `JevContent.FromJson` and `JevContent.FromJsonElement` refuse such a string wherever it is, and an
  element that nests far too deep, with the `ArgumentException` they document. Some of these used to
  come out as an `InvalidOperationException`.
- A response body that breaks off just as the call is canceled, or as its deadline passes, ends the
  call as the cancellation or as `JevTimeoutException`. It used to come out as a bare `IOException`.
- With an `HttpClient` of your own that decompresses, a body that is not in the coding its response
  names is `JevTransportException` with `ResponseBody` for an answer, and leaves an error its status
  and its retry. It used to come out as an `InvalidDataException` or an `InvalidOperationException`.
- `jev.client.operation.active` returns to zero after calls that were already in progress when a
  listener arrived. Each of them used to leave it one lower for as long as the listener ran.
- A typed state whose converter writes raw JSON with whitespace in front of it is sent. It used to be
  refused as something other than an object, an array or a string.
- Leaving a guarded or routed stream before its end no longer throws `JevPipelineTimeoutException` or
  a cancellation when `TotalTimeout` has passed or the caller has canceled by then. The exception
  came from disposing the stream, so it also replaced one the reader was leaving with. Asking the
  stream for the next update reports both as before.
- Two buffers borrowed from the process-wide array pool go back cleared, as the others do: one holds
  text of the state while it is searched for image references, the other a long question id or label
  while it is looked up. Their contents used to stay readable to the next borrower.

### Notes

- The newer document also takes the model as a query parameter. The SDK goes on naming it in the
  body of every request and never sends the parameter.
- The fixes are checked offline only. No keyed call was made for this version.

## [0.3.1-alpha] - 2026-12-13

Generated from the same TypeSafe contract as 0.3.0-alpha, OpenAPI `3.1.0`,
`info.version` `0.2.0` (document SHA-256 `3ca93b6e…75fbcf4`, contract SHA-256 `8b0cfc1c…79f4cddd`).
The public API is unchanged.

### Changed

- `Kkdev92.Jev.Extensions.AI` and `Kkdev92.Jev.Extensions.AI.Evaluation` now require
  `Microsoft.Extensions.AI` 11.1.0 or later (previously 11.0.1). The evaluation package
  also requires `Microsoft.Extensions.AI.Evaluation` 11.1.0 or later (previously 11.0.1).
- `Kkdev92.Jev.DependencyInjection` raises the minimum versions of
  `Microsoft.Extensions.Configuration.Abstractions`, `Microsoft.Extensions.Http` and
  `Microsoft.Extensions.Options` from 10.0.15 to 10.0.16.

## [0.3.0-alpha] - 2026-11-24

Generated from the same snapshot of TypeSafe's contract as 0.2.1-alpha: OpenAPI document `3.1.0`,
`info.version` `0.2.0` (document SHA-256 `3ca93b6e…75fbcf4`, contract SHA-256 `8b0cfc1c…79f4cddd`).
The public surface gains what is listed under Added; nothing in it is removed or changed. Three
behaviours change, each marked **Breaking** under Changed. `Kkdev92.Jev.Extensions.AI` and
`Kkdev92.Jev.Extensions.AI.Evaluation` are published for the first time.

### Added

- `JevClient.EvaluateManyAsync` and `EvaluateManyContentAsync` evaluate a list of states against one
  plan through a bounded number of workers, four by default, within the client's own admission
  limit. `JevBatchResult` holds one `JevBatchItemResult` per input, in input order — succeeded,
  failed, canceled or never started — with the transmission of all of its attempts.
  `JevBatchOptions` sets the workers, the most inputs accepted (1,024 by default), one deadline for
  the whole batch, and whether a failure stops it (`FailFast`, the default) or is recorded
  (`Collect`). A batch that stops throws `JevBatchException`, `JevBatchTimeoutException` or
  `JevBatchCanceledException`, each carrying that snapshot; `JevBatchException.Operation` is the new
  `JevOperation.EvaluateMany`.
- Questions without an id. `AddChoice`, `AddScore`, `AddNoul` and `AddBox` each gain an overload
  that takes none and names the question `q0`, `q1` and so on, skipping ids already taken.
- Scores in your own values. `JevDecisionPlanBuilder.AddScore<T>` takes `JevScoreLevel<T>` levels
  in the order they are sent, and `JevResult.GetScore` reads a `ScoreAnswer<T>`: the expectation
  over the levels' positions, the most probable level as your value (the first listed on a tie),
  and the probability of each.
- Servers other than TypeSafe's. `BaseAddress` can carry a path prefix, which the API's own paths
  are appended to. Plain HTTP is allowed to this machine with `JevClientOptions.AllowLoopbackHttp`,
  and to exact origins, port included, with `AllowedInsecureHttpOrigins`.
  `JevAuthenticationMode.None`, as the client's `AuthenticationMode` or a call's, sends no key and
  no `Authorization` header, and refuses a credential.
- `AddJev(IConfiguration, ...)` in `Kkdev92.Jev.DependencyInjection` reads the client's options from
  a configuration section, then runs the delegate, which supplies the credential and wins over the
  section. An unknown key or an unreadable value fails options validation, without echoing it.
- `Kkdev92.Jev.Extensions.AI`, a new package. `JevGuardChatClient` and `UseJevGuard` decide on a
  request before it reaches an `IChatClient`, and on the reply before it is returned, holding a
  streamed reply until it has been judged. `JevRoutingChatClient<TRoute>` sends a request to the
  client a decision picks, and `JevAIFunction.Create` exposes a decision as an `AIFunction`.
- `Kkdev92.Jev.Extensions.AI.Evaluation`, a new package. `JevEvaluator<T>` is an `IEvaluator` that
  turns one decision into numeric, boolean and string metrics.

### Changed

- **Breaking:** the handler `AddJev` gives the client keeps no cookies, and, when `BaseAddress` is
  plain HTTP, does not go through the system proxy. An application that relied on cookies through
  that handler configures a handler of its own.
- **Breaking:** a `JevTransportException`, and the `OperationCanceledException` of a call its caller
  canceled, no longer carry the exception they were translated from as `InnerException`: its
  message can name the host or quote a handler's text. `Failure`, `Transmission`, `Operation` and
  the caller's token say what happened.
- **Breaking:** `BaseAddress` is checked as written, before `Uri` normalizes it. A spelling with
  whitespace, a backslash, an empty port, a `.` or `..` segment or an encoded slash is refused,
  where one that normalized to a plain origin used to be accepted.
- `Kkdev92.Jev.DependencyInjection` also depends on `Microsoft.Extensions.Configuration.Abstractions`
  10.0.15 or later.

### Notes

- `Kkdev92.Jev.Extensions.AI` depends on `Microsoft.Extensions.AI` 11.0.1, and
  `Kkdev92.Jev.Extensions.AI.Evaluation` also on `Microsoft.Extensions.AI.Evaluation` 11.0.1. Those
  depend on the 11.x `Microsoft.Extensions` abstractions, which an application that references the
  AI packages resolves, on .NET 10 too. The core and the dependency-injection package stay on 10.x.
- Servers other than TypeSafe's are checked offline only: the tests decode response examples
  published for two of them. The AI packages are exercised offline, against a fake judge and a fake
  provider.

## [0.2.1-alpha] - 2026-11-19

Generated from the same snapshot of TypeSafe's contract as 0.2.0-alpha: OpenAPI document `3.1.0`,
`info.version` `0.2.0` (document SHA-256 `3ca93b6e…75fbcf4`, contract SHA-256 `8b0cfc1c…79f4cddd`).
The public surface is unchanged. Only a dependency floor moves.

### Changed

- `Kkdev92.Jev.DependencyInjection` depends on `Microsoft.Extensions.Http` and
  `Microsoft.Extensions.Options` 10.0.15 or later, up from 10.0.14.

## [0.2.0-alpha] - 2026-11-09

Generated from the same snapshot of TypeSafe's contract as 0.1.2-alpha: OpenAPI document `3.1.0`,
`info.version` `0.2.0` (document SHA-256 `3ca93b6e…75fbcf4`, contract SHA-256 `8b0cfc1c…79f4cddd`).
The public surface gains what is listed under Added; nothing in it is removed or changed.

### Added

- `JevClientOptions.UseLongContext` and `JevRequestOptions.UseLongContext` ask for long context:
  an evaluation is sent with `TypeSafe-Danger-Zone-Long-Context: true`, which raises the model's
  per-request and per-question context limits. Off by default. A call's own value wins over the
  client's, and listing models never sends the header.
- Images, experimental. `JevImage.FromBytes` takes a PNG or JPEG file and gives it a reference to
  write wherever the image belongs. An image the state shows is passed with the call, through new
  overloads of `EvaluateAsync` and `EvaluateContentAsync`; an image a question shows is added to
  the plan with `JevDecisionPlanBuilder.AddImage`, and every call sends it. A request with an image
  is sent as `multipart/form-data` with `TypeSafe-Danger-Zone-Images: true`, and the images count
  towards `MaxRequestBodyBytes`, which applies to the whole form.
- Box questions, experimental. `JevDecisionPlanBuilder.AddBox` asks where something is in an
  image, and `JevResult.Get(JevBoxHandle)` returns a `BoxAnswer`: four edges as fractions of the
  image, and a confidence that is `null` when the service sends none. Edges that cross are
  reported as `JevConsistencyCheck.BoxEdgeOrder`, like any other inconsistency.
- What images and box questions add is marked `[Experimental("JEV001")]`, as TypeSafe marks them
  experimental: add `JEV001` to `<NoWarn>` to use it. Images and references that do not match — an
  image no text references, a reference whose image is not sent — are refused before anything is
  sent, by `Build` for a plan's own and by the call for the state's, and so is a box question with
  no image to look at.

### Changed

- `JevHttpException.Message` names `max_tokens_exceeded`, the error type TypeSafe sends with a
  `400` for a request longer than the model's context length. `ErrorType` already carried it.
- `Kkdev92.Jev.DependencyInjection` depends on `Microsoft.Extensions.Http` and
  `Microsoft.Extensions.Options` 10.0.14 or later, up from 10.0.13.

### Notes

- Run against the live service with an API key: an evaluation that asks for long context is
  accepted, and a state too long for the default context, sent without it, is refused with `400`
  and `max_tokens_exceeded` in `detail.error_type`. No keyed call has yet sent a state that long
  with long context on.
- Run against the live service with an API key: a PNG in the state, a PNG in a question's
  instructions beside one in the state, and a box question were each accepted as the form this
  SDK writes, and the box answer came back in the documented shape, with a numeric confidence.
  JPEG has been checked offline only.

## [0.1.2-alpha] - 2026-10-24

Generated from a newer snapshot of TypeSafe's contract: OpenAPI document `3.1.0`, `info.version`
`0.2.0` (document SHA-256 `3ca93b6e…75fbcf4`, contract SHA-256 `8b0cfc1c…79f4cddd`). The public
surface is unchanged.

### Changed

- `Kkdev92.Jev.DependencyInjection` depends on `Microsoft.Extensions.Http` and
  `Microsoft.Extensions.Options` 10.0.13 or later, up from 10.0.12.

### Notes

- The newer document describes box questions, images sent with a request, and two opt-in headers
  for those and for long context. This SDK implements none of them: it never sends them, and a box
  answer is refused like any answer of a type it does not know
- The document now also declares the limits the SDK already enforced (at most 255 choice options,
  at least one, and at most 10 score levels) and the `400` the service was already seen to answer.
  What the SDK sends and how it reads answers and errors are what 0.1.1-alpha shipped, and this
  release was not run against the service with a key

## [0.1.1-alpha] - 2026-09-25

### Changed

- `JevHttpException.Message` names `api_usage_error`, the error type TypeSafe sends with a `400`
  for a request it will not serve, such as an unknown model. The server's own message, which names
  the model, still stays out.

### Notes

- **Verified against the live service with an API key.** The live tests pass, and the `400`,
  `401`, `403` and `422` bodies the service sends are the ones the SDK reads. A question without
  `instructions` is accepted, structured score levels come back in the legend exactly as sent, and
  over the documented limits the service answers `400`. `429` and `529` remain unobserved.

## [0.1.0-alpha] - 2026-09-23

First public build. Generated from TypeSafe's OpenAPI document `3.1.0`, `info.version` `0.2.0`,
retrieved 2026-09-22 (document SHA-256 `a191f8a7…c0360d5`, contract SHA-256
`167e85e6…91d852f6`).

### Added

- `JevClient`: `EvaluateAsync` for text state, `EvaluateAsync<TState>` for a typed state through
  source-generated metadata, `EvaluateContentAsync` for structured JSON, and `GetModelsAsync`.
- `JevDecisionPlanBuilder` and `JevDecisionPlan`: questions are validated and encoded once, when
  the plan is built, and every call copies the encoded bytes into its request. `AddChoice<T>` maps
  each option to a value of any type; `AddScore` takes 2 to 10 levels of text or JSON; `AddNoul`
  takes optional, one-sided criteria.
- Typed handles (`JevChoiceHandle<T>`, `JevScoreHandle`, `JevNoulHandle`) and non-allocating answer
  views (`ChoiceAnswer<T>`, `ScoreAnswer`, `NoulAnswer`). A handle is checked by reference against
  the plan a result answers, so a handle from another plan is refused rather than read.
- `JevContent`, which keeps text, JSON, an explicit `null` and "left out" apart, because the
  contract does.
- Requests keep text outside ASCII as UTF-8 instead of six-byte escapes, which halves what Japanese
  text adds to a body. HTML-sensitive characters, control characters, and everything beyond the
  Basic Multilingual Plane — most emoji among them — are still escaped.
- A response reader that checks the whole contract before any answer is exposed: every question
  answered exactly once, nothing answered that was not asked, types, labels and level keys matched
  exactly, numbers finite and within their documented range to the numerical tolerance, token
  counts exact integers, no known field repeated in any spelling, and no field name that does not
  decode — unknown fields' names included, though not the members inside their values, which are
  skipped unread. It is held to a second, independent decoder over fixed cases and over generated
  responses.
- Consistency checks — a distribution sums to one, a choice is the most probable option, a score is
  the expectation of its levels — reported as `JevConsistencyWarning`, or refused under
  `JevNumericalConsistency.Strict`. Nothing is ever renormalised or recomputed.
- One deadline per call (`Timeout`, 30 s by default) covering admission, the credential, every
  attempt, every backoff, the body and the decode.
- Opt-in retries (`AdditionalRetries`, 0 by default) of `408`, `429`, `502`, `503`, `504` and
  `529`, with full-jitter backoff. The wait the service asks for — `retry-after-ms`, or else
  `Retry-After` — is honoured or declined, never shortened, however large the number. Connection
  failures are retried only with `RetryNetworkFailures`.
- An optional concurrency limit with a bounded queue (`ConcurrencyLimit`, `MaxQueuedRequests`).
- Exceptions that say how far a request got (`JevRequestTransmission`), with messages that carry
  no content: `JevHttpException`, `JevProtocolException`, `JevTransportException`,
  `JevLimitException`, and `JevTimeoutException`, which derives from `TimeoutException`.
- An `ActivitySource` and a `Meter`, both named `Kkdev92.Jev`, with a fixed allowlist of tags.
- `Kkdev92.Jev.DependencyInjection`: `AddJev()` registers a typed client over
  `IHttpClientFactory` with an infinite `HttpClient.Timeout`, a primary handler that does not
  follow redirects, options validated on start, and one admission gate shared by every client the
  container creates.

### Notes

- Targets `net10.0` only.
- Nothing is retried unless asked. An evaluation can be billed again and need not give the same
  answer, so a client that silently re-sends one is a liability.
- **Not yet verified against the live service with a key.** Every call path is exercised offline,
  against hand-written fakes of the HTTP API shaped after TypeSafe's OpenAPI document. The live
  endpoint has been checked only without a key: the `401` and `403` bodies, the response headers
  and HTTP/2. What only a keyed call can settle is listed under Known Limitations in the README.

[Unreleased]: https://github.com/kkdev92/jev-dotnet/compare/v0.3.2-alpha...HEAD
[0.3.2-alpha]: https://github.com/kkdev92/jev-dotnet/compare/v0.3.1-alpha...v0.3.2-alpha
[0.3.1-alpha]: https://github.com/kkdev92/jev-dotnet/compare/v0.3.0-alpha...v0.3.1-alpha
[0.3.0-alpha]: https://github.com/kkdev92/jev-dotnet/compare/v0.2.1-alpha...v0.3.0-alpha
[0.2.1-alpha]: https://github.com/kkdev92/jev-dotnet/compare/v0.2.0-alpha...v0.2.1-alpha
[0.2.0-alpha]: https://github.com/kkdev92/jev-dotnet/compare/v0.1.2-alpha...v0.2.0-alpha
[0.1.2-alpha]: https://github.com/kkdev92/jev-dotnet/compare/v0.1.1-alpha...v0.1.2-alpha
[0.1.1-alpha]: https://github.com/kkdev92/jev-dotnet/compare/v0.1.0-alpha...v0.1.1-alpha
[0.1.0-alpha]: https://github.com/kkdev92/jev-dotnet/releases/tag/v0.1.0-alpha
