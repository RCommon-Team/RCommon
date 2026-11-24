# Swashbuckle 11 and OpenAPI 3

Status: draft, 2026-11-24. Jira: not yet linked.

## Overview

Move `RCommon.Authorization.Web` to Swashbuckle.AspNetCore.SwaggerGen 11 and Microsoft.OpenApi 3.x, which must move together. Remove the Microsoft.OpenApi vulnerability pins that exist only to override the old transitive version.

Why: the package currently ships a Microsoft.OpenApi 2.7.5 pin with a CVE comment (CVE-2026-49451). Upgrading removes the vulnerable transitive dependency and leaves RCommon on a supported Swashbuckle major. Swashbuckle 11 is MIT licensed.

## Parent Domain

[Platform Support](./platform-support.md)

## Dependencies

[Framework Matrix and Dependency Refresh](./framework-matrix-and-dependency-refresh.md) and [Test Stack Upgrade](./test-stack-upgrade.md).

## Core Requirements

### Must Have

- The Swagger/OpenAPI filters in `RCommon.Authorization.Web` produce the same effective OpenAPI document content as today (security requirements, authorization-related parameters and responses) under Swashbuckle 11 and OpenAPI 3.
- Existing `RCommon.Authorization.Web` tests pass, and any test that asserted on removed OpenAPI 2.x types is rewritten to assert the same behavior on the new types.
- The Microsoft.OpenApi CVE pins are removed from the library and test project. The resolved graph contains no vulnerable Microsoft.OpenApi.
- The consumer impact is documented: which Swashbuckle and Microsoft.OpenApi versions a consumer app must use alongside RCommon.Authorization.Web.
- The impact is called out under Breaking changes in the 3.3.0 changelog.

### Must Not Do

- Must not change authorization behavior; this stage only affects OpenAPI documentation output.
- Must not keep per-framework Swashbuckle version branches (8.x/9.x) for dropped frameworks.

### Nice to Have

- Minimize the public surface touched by the new object model.

## Technical Constraints

- Inherited from [Platform Support](./platform-support.md).
- The OpenAPI 3 object model changes the types the filters use; this is a source- and binary-breaking change for any consumer subclassing or calling the filters.

## Resilience

No external dependencies at runtime. No resilience strategy required.

## Observability

No new logging. Swagger document generation errors surface as they do today.

## Security

Removes a known-vulnerable transitive dependency. No authentication or authorization behavior changes.

## Performance & Scalability

No change expected.

## Open Questions

- Do any consumers depend on the public filter types directly, and therefore need a documented source-compatibility note?
- Is a Swashbuckle 11 / OpenAPI 3 consumer requirement acceptable for a minor version, or does it need stronger wording in the migration note?
