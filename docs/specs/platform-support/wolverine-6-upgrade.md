# WolverineFx 6 Upgrade

Status: draft, 2026-11-24. Jira: not yet linked.

## Overview

Move `RCommon.Wolverine` and `RCommon.Wolverine.Outbox` from WolverineFx 5.39.1 to 6.x. WolverineFx 6 is MIT licensed, so no license hold applies.

Why: staying on 5.x leaves RCommon on a superseded major with a fixed support window, and the event-handling and transactional-outbox work shipped in 3.2.x depends on Wolverine.

## Parent Domain

[Platform Support](./platform-support.md)

## Dependencies

[Framework Matrix and Dependency Refresh](./framework-matrix-and-dependency-refresh.md) and [Test Stack Upgrade](./test-stack-upgrade.md), so that failures here are attributable to Wolverine.

## Core Requirements

### Must Have

- `RCommon.Wolverine` and `RCommon.Wolverine.Outbox` build and run on WolverineFx 6.x on net10.0 and net11.0.
- Every existing event-handling, mediator, and outbox test passes without being weakened.
- The transactional outbox guarantees documented for 3.2.x are preserved.
- Everything a consumer must change is identified and documented: the Wolverine changes that reach consumers (the separate runtime-compilation package, the service-location default, Newtonsoft support moving to its own package) and whether RCommon exposes or hides each.
- Where the change forces a public RCommon change, it is called out under Breaking changes in the 3.3.0 changelog.

### Must Not Do

- Must not weaken outbox or delivery guarantees to make tests pass.
- Must not leave consumers to discover missing packages at runtime; either RCommon references what it needs or the docs say what to add.

### Nice to Have

- No change in consumer-facing configuration code for users who only used RCommon's fluent verbs.

## Technical Constraints

- Inherited from [Platform Support](./platform-support.md).
- `WolverineFx.EntityFrameworkCore` has no net11-specific build upstream; its EF Core 11 behavior is untested by its authors.

## Resilience

Wolverine provides RCommon's durable messaging and outbox, so delivery semantics (retry, dead-lettering, recovery after restart) are the behaviors to protect. They are regression-tested by the existing outbox suite; this stage adds no new fallback strategy.

## Observability

Existing logging from the Wolverine integration is unchanged. Any change in log categories or messages caused by the upgrade is noted in the changelog.

## Security

No new surface. License confirmed MIT.

## Performance & Scalability

No target. Generated-code and startup behavior changes are noted if observed.

## Open Questions

- Which of the Wolverine 6 breaking changes actually reach RCommon consumers? The list in the design was inferred; confirm against upstream release notes first.
- Does the EF Core integration work on EF Core 11 / net11?
