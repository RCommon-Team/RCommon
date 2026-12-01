# Swashbuckle 11 and AWSSDK.S3 4 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** `RCommon.Authorization.Web` runs on Swashbuckle.AspNetCore 11 / Microsoft.OpenApi 3 and `RCommon.Amazon.S3Objects` on AWSSDK.S3 4, with no consumer-visible behavior change beyond what the SDKs force, and the Microsoft.OpenApi CVE pins removed.

**Architecture:** Two independent library upgrades in one PR, one commit per stage. S3: bump, fix the nullable-response compile break, and keep S3-compatible stores working by relaxing SDK 4 checksum defaults only when `ServiceUrl` is set. OpenAPI: bump, remove the CVE pins, and make the security-requirement reference resolvable by binding it to the host document.

**Tech Stack:** AWSSDK.S3 4.1.3 (Apache-2.0), Swashbuckle.AspNetCore 11.0.1 (MIT), Microsoft.OpenApi 3.11.0 (MIT), xunit v3 on Microsoft.Testing.Platform, LocalStack `3`.

**Specs:** [aws-s3-4-upgrade](../../specs/platform-support/aws-s3-4-upgrade.md), [swashbuckle-11-openapi-3](../../specs/platform-support/swashbuckle-11-openapi-3.md).

**Out of scope:** the pre-existing S3 metadata-prefix test failures, the LocalStack image, MassTransit/MediatR holds.

---

## Task 1: AWSSDK.S3 4

- [x] Bump `AWSSDK.S3` to 4.1.3; fix `IsTruncated` (`bool?`) in `AmazonS3StorageService`.
- [x] Failing test, then fix: `ServiceUrl` stores get `WHEN_REQUIRED` request/response checksums; AWS (no `ServiceUrl`) keeps SDK defaults.
- [x] Document the checksum behavior in `website/docs/blob-storage/s3.mdx`.
- [x] Run the S3 tests against LocalStack 3; confirm the only failures also fail on SDK 3.7.410.7.

## Task 2: Swashbuckle 11 and OpenAPI 3

- [x] Bump Swashbuckle in `RCommon.Authorization.Web`, its tests, and the `HR.LeaveManagement.API` example; remove the Microsoft.OpenApi CVE pins.
- [x] Failing serialization test, then fix: `AuthorizeCheckOperationFilter` binds `OpenApiSecuritySchemeReference` to `context.Document`.
- [x] Apply the same binding in the example's `AddSecurityRequirement` callback.
- [x] Add the consumer requirement to `security-web/authorization.mdx` and the package README.

## Task 3: Verify

- [ ] Unit run on net10.0 and net11.0: counts match the baseline, 0 failed.
- [ ] Build `Src/RCommon.sln` and `Examples/Examples.sln` in Release.
- [ ] `dotnet list package --vulnerable --include-transitive` is clean; no Microsoft.OpenApi 2.x remains.

## Task 4: Close out

- [ ] Squash to one commit, push, and give the user the PR link and description (no `gh` CLI).
