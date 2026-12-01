# AWSSDK.S3 4 Upgrade

Status: implemented 2026-11-30 (AWSSDK.S3 4.1.3). Jira: waived (infrastructure code; roadmap is outside LeadVenture).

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

## Findings

- SDK 4 response properties are nullable. The only affected call site was the list-paging loop (`IsTruncated` is now `bool?`); it stops on `null`, which is the same as `false`. No public RCommon signature changed.
- SDK 4 sends and validates checksums by default (`WHEN_SUPPORTED`), which S3-compatible stores can reject. When a consumer sets `ServiceUrl` (MinIO, LocalStack, other S3-compatible stores), `AmazonS3ObjectsBuilder` now sets request and response checksums to `WHEN_REQUIRED`. Without a `ServiceUrl` (real AWS) the SDK defaults are untouched. Both paths are covered by unit tests, and the behavior is documented in `blob-storage/s3.mdx`.
- The LocalStack image stays at `3`; no image change was needed.
- Pre-existing, not caused by this stage, and fixed afterwards: `GetPropertiesAsync` returned metadata keys with the SDK's `x-amz-meta-` header prefix (on 3.7.410.7 and 4.1.3 alike), so a key uploaded as `env` came back as `x-amz-meta-env`. The service now strips the prefix; a mocked-client unit test covers it and the two LocalStack tests pass.

## Open Questions

- Resolved: the `x-amz-meta-` prefix mismatch was a defect in `GetPropertiesAsync`, not in the tests, and is fixed there. Callers who worked around it by reading prefixed keys will see unprefixed keys in 3.3.0 (changelog entry).
