# Contract, live checks and limits

[Jev](../README.md) · [All guides](README.md)

Keep observed service behavior separate from expectations derived from the API contract.

## Live test history

The project ran [integration tests](../src/tests/Kkdev92.Jev.IntegrationTests)
against TypeSafe on September 25, 2026. Coverage included choices, scores, yes/no
questions, structured inputs, model listing and HTTP 400, 401, 403 and 422 errors.
November 9 added context limits, images and box questions. The tests passed again
on November 24 on the source for `0.3.0-alpha`. These dates describe historical
runs. See [known limitations](#known-limitations) for cases covered only by fakes.

## What Is Guaranteed

- **An answer is the service's, or the call fails.** Nothing is renormalised, recomputed, clamped
  or defaulted. Probabilities that do not add up are reported as a warning, or refused in strict
  mode; a number outside its documented range by more than the numerical tolerance is refused in
  either
- **A handle reads only its own plan's answers.** Ownership is checked by reference, so a handle
  from another plan with the same question id cannot read the wrong answer
- **The deadline is the deadline.** A result is never returned after it, and a server-requested
  wait longer than what is left ends the call instead of holding it
- **A batch accounts for every input.** Each one ends succeeded, failed, canceled or not started, in
  input order, and an exception that ends a batch carries that snapshot
- **Nothing is retried unless you ask**, and a connection failure — whose outcome is unknown — is
  retried only if you ask for that separately
- **Exception messages, traces and metrics carry no content.** Asserted by a test that plants
  markers in the key, the state, question ids, instructions, labels, levels, criteria, model names
  and the server's error text, and looks for them in every one of those outputs — an exception's
  `ToString()` included — after a success and after each kind of failure. A result prints its size
  and the model that answered; an answer and a plan print their size
- **The checked-in generated sources match the contract.** `codegen verify` regenerates and
  compares byte for byte on Linux and Windows
- **The public surface does not move by accident.** An approved API snapshot covers every
  package; an addition, a removal or a changed signature shows up as a diff a reviewer has to
  accept
- **A published package contains only what it should.** Its entries, and those of its symbols
  package, are asserted against an allowlist, and every binary is read for build-machine paths

---

## Known Limitations

- **Rate limiting and overload have not been seen.** The bodies of `429` and `529`, and whether
  `Retry-After` or `retry-after-ms` accompany them, follow TypeSafe's documents rather than an
  observation. What a keyed call has settled is recorded in `spec/typesafe-v1/semantics.json`
- **The limits the SDK enforces are partly its own.** At most 255 choice options and 10 score
  levels, and at least one option per choice, are what TypeSafe's OpenAPI document and HTTP
  reference declare. At least two levels is the advice of its page on scores, where those two
  documents require one and the service accepts one. Past the limits the service answers `400`;
  the SDK refuses before sending. 1,024 questions and 1 MiB of encoded questions per plan are this
  SDK's. A request under every local limit can still exceed the model's context, which is counted
  in tokens the SDK cannot count
- **Images and box questions are experimental, at TypeSafe and here.** Keyed calls have shown the
  service accepting the form as this SDK writes it — a PNG in the state, a PNG in a question's
  instructions beside one in the state, and a box question — and answering in the documented
  shape. JPEG has been checked offline only, and the base64 form of an image is not used. The SDK
  checks an image's format and its references, not its size: the pixel and byte limits on
  TypeSafe's images page can change between its releases, so they are left to the service, which
  refuses an image outside them
- **That long context raises the limits is TypeSafe's word.** A keyed evaluation that asks for it
  is accepted, and a state too long for the default context, sent without it, is refused with `400`
  and `max_tokens_exceeded`; no keyed call has yet sent a state that long with long context on
- **No streaming, and batching is the SDK's.** The API offers neither. `EvaluateManyAsync` sends one
  evaluation per state, each counted and billed as one
- **Other servers of the API are checked offline only.** The tests decode response examples
  published for two of them, and no model on such a server has answered a call of this SDK. Their
  model lists come in another format, which `GetModelsAsync` refuses, and structured state, long
  context, images and box questions sent to them are untried
- **The AI packages have only met fakes.** The guard, the router, the function and the evaluator are
  exercised offline, with a fake judge and a fake provider; none has run in front of a real model
- **One target.** `net10.0` only; no multi-targeting is planned
- **The consistency tolerance is provisional, and tighter than the service's rounding.** `1e-6`
  absolute and relative is this SDK's choice. TypeSafe's OpenAPI document and HTTP reference say
  the probabilities sum to "approximately 1", and its page on scores that they sum to 1; none gives
  a precision. The keyed runs have seen probabilities with at most two decimals, and distributions
  that summed to exactly 1. A score can still sit off the probability-weighted mean of the
  probabilities beside it: on 2026-11-24, `jev-1.14.0` answered a three-level score 0.01 away from
  that mean, and the page on scores itself shows the calculation as approximate, to two decimals.
  `Report` mode, the default, returns such an answer with a `ScoreIsExpectation` warning; `Strict`
  refuses the whole response unless `NumericalAbsoluteTolerance` covers the gap. The tolerance
  stays provisional until more runs are in
- **Exceptions cannot be constructed by callers.** To test your own error handling, answer with the
  status from a fake `HttpMessageHandler` — which also tests the mapping you depend on

---

## How It Works

The project extracts the contract structure and records the source digest
without retaining the OpenAPI document. The offline generator applies the
reviewed overrides. CI compares the generated internal wire types byte for byte.

The generated types are internal. The public surface — plans, handles, answers, errors — is
written by hand over them, so a change in TypeSafe's document can never reshape it on its own.

Where TypeSafe's own descriptions of the API differ — the OpenAPI document, the HTTP reference and
the other documentation pages — the difference is recorded in `spec/typesafe-v1/semantics.json`
with its sources and the decision taken, and the generator stops if a later contract no longer says
what a decision relies on.

---

## Platform Requirements

| Component | Requirement |
| --- | --- |
| .NET | `net10.0` — single target, no multi-targeting |
| Language | C# 14; `LangVersion` is never `latest` or `preview` |
| Runtime dependencies | none in `Kkdev92.Jev`; `Microsoft.Extensions.Http`, `.Options` and `.Configuration.Abstractions` 10.x in `.DependencyInjection`; `Microsoft.Extensions.AI` 11.x in `.Extensions.AI`; `Microsoft.Extensions.AI.Evaluation` 11.x in `.Extensions.AI.Evaluation` |
| Native AOT | supported, and exercised in CI on consumer applications with and without the AI packages |
| Trimming | `IsAotCompatible`; the trim and AOT analyzers report no warnings |
| SDK (to build) | exactly the version in `global.json`; `rollForward: disable` |
| TypeSafe API | OpenAPI `3.1.0`, `info.version` `0.2.0`, contract extracted 2026-12-31 |

The TypeSafe API version and this package's version are **independent axes**.

`Microsoft.Extensions.AI` 11 depends on the 11.x `Microsoft.Extensions` abstractions, so an
application that references the AI packages resolves those, on .NET 10 too. Without them, nothing
here asks for more than 10.x.

---

## Security and Privacy

- **No Telemetry**: the packages collect no usage data, and open no connection that a call of
  yours does not map to. They do make network requests — an API client is nothing else — but only
  these: an evaluation or a model listing, sent to the `BaseAddress` you configured. Nothing goes
  anywhere on a timer
- **The Key Only Goes Where You Point It**: `BaseAddress` is HTTPS unless you allow plain HTTP — to
  this machine, or to an origin you name — and the key is placed in one header of one request,
  never in `DefaultRequestHeaders`. The client the DI package builds follows no redirects and keeps
  no cookies, so a key is never replayed to wherever a redirect points
- **No Implicit Key**: `Credential` is required unless you choose to send none, with
  `JevAuthenticationMode.None`, and `StaticJevCredential.FromEnvironmentVariable()` reads the
  variable only when you call it. Nothing is written to disk
- **Content Stays Out of Diagnostics**: exception messages, traces and metrics are built from
  values of the SDK's own — the operation, the outcome, the status, sizes, counts and the request
  id — and the service's machine-readable codes, and never from the key, the state, your
  instructions or labels, the answers, or the server's own error text, which can quote your input
- **Responses Are Untrusted Input**: a body is read under a byte limit and checked against the plan
  in full before any answer is exposed; what the contract does not allow is refused, never repaired
- **Bounded Reads and Waits**: request, response and error bodies each have a byte limit, and a
  server-requested wait longer than `MaximumServerRetryWait`, or than the time left, ends the call
  instead of holding it

Using this SDK does not by itself make an application compliant with TypeSafe's
[terms of use](https://typesafe.ai/legal/terms) or with any data protection regime. What is sent as
state and instructions, whether it may be sent at all, and how results are stored remain your
responsibility.

For vulnerability reporting, see [SECURITY.md](../SECURITY.md).

## Documentation

| Resource | Contents |
| --- | --- |
| XML documentation | Every public type and member, in the package: what each call does, what it throws and when |
| [Changelog](../CHANGELOG.md) | What changed in each release, and the TypeSafe contract it was generated from |
| [Project guide](../PROJECT_GUIDE.md#development-instructions) | Building, testing, and the rules a change has to follow |
| [Security](../PROJECT_GUIDE.md#security-and-private-reports) | What is and is not recorded, and how to report a vulnerability |
| [Benchmarks](../src/benchmarks/BASELINE.md) | What is measured, on what, and the numbers |
| [Where TypeSafe's descriptions differ](../spec/typesafe-v1/semantics.json) | Each difference, its sources, and what this SDK does about it |
