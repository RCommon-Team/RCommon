# AWSSDK.S3 4 Upgrade

Status: draft, 2026-11-24. Jira: not yet linked.

## Overview

Move `RCommon.Amazon.S3Objects` from AWSSDK.S3 3.7.x to 4.x.

Why: 3.7.x is the previous major. Staying on it leaves the blob-storage package behind the SDK's supported line. The AWS SDK retains its Apache-2.0 license.

## Parent Domain

[Platform Support](./platform-support.md)

## Dependencies

[Framework Matrix and Dependency Refresh](./framework-matrix-and-dependency-refresh.md) and [Test Stack Upgrade](./test-stack-upgrade.md). Independent of the Wolverine and Swashbuckle stages.

## Core Requirements

### Must Have

- `RCommon.Amazon.S3Objects` builds and works against AWSSDK.S3 4.x on net10.0 and net11.0.
- The S3 blob-storage integration tests pass against the LocalStack CI image (tag `3`).
- Any change in SDK behavior that reaches consumers (for example default request checksum behavior or API signature changes) is identified and documented.
- A public RCommon change forced by the SDK is listed under Breaking changes in the 3.3.0 changelog.

### Must Not Do

- Must not change blob-storage behavior seen by consumers beyond what the SDK forces.
- Must not move the LocalStack image to a version requiring an auth token just to make tests pass.

### Nice to Have

- None.

## Technical Constraints

- Inherited from [Platform Support](./platform-support.md).
- LocalStack `3` compatibility with the SDK 4 default behaviors is unverified.

## Resilience

External dependency: Amazon S3 (and LocalStack in tests). Failure behavior of the blob-storage package (retries, timeouts) is the SDK's and is unchanged by design; any default change in SDK 4 is documented.

## Observability

No change to RCommon logging.

## Security

No new surface. The SDK handles credentials as before. License unchanged (Apache-2.0).

## Performance & Scalability

No change expected.

## Open Questions

- If LocalStack `3` is incompatible with SDK 4 defaults, what is the acceptable resolution: change the client's configuration, or change the test image? Decision required at that point.
- The AWSSDK.S3 4 breaking-change list in the design was inferred; confirm against release notes.
