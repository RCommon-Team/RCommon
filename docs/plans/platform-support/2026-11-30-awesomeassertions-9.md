# AwesomeAssertions 9 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Every test project uses AwesomeAssertions 9.x and its `AwesomeAssertions` namespace. No behavior change, no lost tests.

**Architecture:** AwesomeAssertions 7.x shipped the old `FluentAssertions` namespace; 8.x+ renamed it. The package version lives in one place for library tests (`Tests/Directory.Build.props`) and is pinned individually in 11 Examples test projects. The namespace change is a mechanical `using` rewrite, so the rewrite and the version bump land in one commit (the tree does not build between them). Any API break in 7.2.1 to 9.6.0 beyond the namespace surfaces as a compile error and is fixed in a separate commit so the codemod stays reviewable.

**Tech Stack:** .NET SDK 10.0.x and 11.0.100, AwesomeAssertions 9.6.0 (Apache-2.0), xunit v2 (unchanged here), Python for byte-level edits (files are CRLF, some have a BOM; `sed -i` would damage them).

**Spec:** [test-stack-upgrade](../../specs/platform-support/test-stack-upgrade.md), first of its two stages. xunit v3 follows in its own plan and PR.

**Out of scope:** xunit v3, any production code, historical plans under `docs/superpowers/` (they record what was true when written).

---

## File Structure

**Modify**
- `Tests/Directory.Build.props` - package version 7.2.1 to 9.6.0; replace the comment that says 7.x preserves the old namespace.
- 11 `Examples/**/*.csproj` test projects - same version bump; `HR.LeaveManagement.Application.UnitTests.csproj` also carries the stale comment.
- 287 `*.cs` files under `Tests/` and `Examples/` - `using FluentAssertions;` becomes `using AwesomeAssertions;` (397 occurrences).
- `docs/specs/platform-support/test-stack-upgrade.md` - Jira waiver line.

---

## Task 0: Baseline

- [x] Build `Src/RCommon.sln` in Release and run `dotnet test --no-build --filter "Category!=Integration"` on `main` (before any change). Save per-assembly `Passed` counts for net10.0 and net11.0 as the comparison for Task 3.

## Task 1: Version bump and namespace rewrite (one commit)

- [x] Bump `AwesomeAssertions` to `9.6.0` in `Tests/Directory.Build.props` and the 11 Examples csproj files. Replace the explanatory comments so they no longer claim 7.x is current.
- [x] Rewrite `using FluentAssertions;` to `using AwesomeAssertions;` in every `.cs` file, byte-level, preserving BOM and CRLF.
- [x] Verify: `grep -r "FluentAssertions" --include=*.cs --include=*.csproj --include=*.props Tests Examples Src` returns nothing.
- [x] Commit: "Move tests to the AwesomeAssertions 9 namespace".

## Task 2: Fix any API breaks

- [x] Restore and build `Src/RCommon.sln` and `Examples/Examples.sln` (Release). Record every compile error.
- [x] Fix each at the call site with the 9.x equivalent. Assertions must keep asserting the same thing; do not weaken any. Separate commit per class of break, message says why.
- [x] If a break has no equivalent, stop and record it as an open question rather than deleting the assertion.

## Task 3: Verify against baseline

- [x] Unit run on both frameworks: 0 failed, per-assembly `Passed`/`Skipped` counts equal to Task 0.
- [x] Integration run on net10.0 (Podman env per memory note): same pass set as before (12 passed on net10.0).
- [x] `dotnet list package --vulnerable --include-transitive` on `Src/RCommon.sln` is clean.

## Task 4: Close out

- [x] Update the Jira line in the spec to record the waiver.
- [x] Push the branch and give the user the PR link and description (no `gh` CLI).
