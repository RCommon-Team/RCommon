# 3.3.0 Release

Status: changelog and migration note written 2026-11-30; Docusaurus cut and tag pending. Jira: waived (infrastructure code; roadmap is outside LeadVenture).

## Overview

Publish RCommon 3.3.0 and its documentation. The release is a minor version by deliberate decision, even though it removes frameworks and moves several dependency majors, so the changelog must be explicit about what breaks.

Why: consumers upgrading from 3.2.x need to know, before they upgrade, what they must change.

## Parent Domain

[Platform Support](./platform-support.md)

## Dependencies

All earlier stages merged: [Framework Matrix and Dependency Refresh](./framework-matrix-and-dependency-refresh.md), [Test Stack Upgrade](./test-stack-upgrade.md), [WolverineFx 6 Upgrade](./wolverine-6-upgrade.md), [Swashbuckle 11 and OpenAPI 3](./swashbuckle-11-openapi-3.md), [AWSSDK.S3 4 Upgrade](./aws-s3-4-upgrade.md).

## Core Requirements

### Must Have

- The 3.3.0 changelog entry has a "Breaking changes" section covering at least: net8.0 and net9.0 removed (net10.0 and net11.0 only); the WolverineFx 6 impact; the Swashbuckle 11 / Microsoft.OpenApi 3 impact; the AWSSDK.S3 4 impact; the new per-framework Microsoft dependency floors (10.0.15 / 11.0.0); and the held packages with the reason for each (MassTransit 8.5.x, MediatR 12.5.x, LocalStack `3`).
- The changelog states that the minor bump is deliberate.
- A short 3.2.x to 3.3.0 migration note links to the same items.
- Supported-framework statements are updated everywhere they appear: root README, per-package READMEs, and the website's installation, overview, and NuGet package pages.
- The Docusaurus docs version 3.3.0 is cut as its own change, following the pattern used for 3.2.0 and 3.2.1.
- The `3.3.0` tag is created only after the Docusaurus cut is merged to main, and the package publish succeeds from the tag.

### Must Not Do

- Must not tag before all stages and the Docusaurus cut are merged.
- Must not describe a breaking change as non-breaking, or omit one that a consumer would hit.
- Must not edit project version numbers; MinVer derives them from the tag.

### Nice to Have

- A short note telling net8.0/net9.0 consumers to stay on 3.2.x.

## Technical Constraints

- Inherited from [Platform Support](./platform-support.md). Website tooling uses `pnpm`.

## Resilience

Release depends on GitHub Actions and nuget.org. A failed publish is re-run from the same tag; if the tag is wrong, a new tag is cut rather than rewriting history.

## Observability

Package publication is confirmed by the package appearing on nuget.org with the expected assets for net10.0 and net11.0.

## Security

Publishing credentials are unchanged. No new surface.

## Performance & Scalability

Not applicable.

## Open Questions

- Resolved: the consumer-facing Wolverine, Swashbuckle, and AWSSDK.S3 changes are the ones recorded in each stage's Findings section, and the changelog is written from them. Also added: the S3 metadata-key fix, which changes what callers read back.
