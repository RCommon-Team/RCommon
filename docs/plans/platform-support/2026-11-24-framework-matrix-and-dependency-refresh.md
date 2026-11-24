# Framework Matrix and Dependency Refresh Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.
>
> **Repo conventions that override the skill defaults:** (1) `team.md` says never commit. Where a skill template says "commit", this plan says **stage and present for review**; the developer commits. (2) After each task, stage it and wait for developer review before checking the task off. (3) Do not create or switch branches without the developer's instruction (Task 0 asks for the branch).

**Goal:** RCommon's `Src/` packages and tests target `net10.0;net11.0` (net8.0 and net9.0 removed), CI runs on both, low-risk dependencies are current, and the legacy `Microsoft.AspNetCore.Mvc.Core 2.3.0` reference is gone.

**Architecture:** One shared MSBuild props file defines the per-framework Microsoft package versions (10.0.15 on net10.0, 11.0.0 on net11.0). `Src/` and `Tests/` import it and reference the properties instead of literal versions, so a net11.0 test project never pins an older Microsoft assembly than the library it references (NU1605). Examples stay on `net10.0` with literal 10.0.15 pins. The work is a build/infra change, so "tests" here are build, restore, and test-suite results on both frameworks; each task starts from an observable red state where one exists.

**Tech Stack:** .NET SDK 10.0.x and 11.0.100, MSBuild, NuGet, xunit v2 (unchanged in this stage), GitHub Actions, bash (Git Bash on Windows).

**Spec:** [framework-matrix-and-dependency-refresh](../../specs/platform-support/framework-matrix-and-dependency-refresh.md) | **Design:** [dotnet11-dependency-refresh-design](../../superpowers/specs/2026-11-24-dotnet11-dependency-refresh-design.md)

**Out of scope for this plan (separate stages):** WolverineFx, Swashbuckle/Microsoft.OpenApi, AWSSDK.S3, AwesomeAssertions, xunit. Do not bump these here. Docs and README framework statements belong to the 3.3.0 release stage.

---

## File Structure

**Create**
- `Directory.FrameworkVersions.props` (repo root) - the one place per-framework Microsoft versions live.

**Delete**
- `Src/RCommon.Core/RCommon - Backup.Core.csproj` and `Tests/RCommon.TestBase.Data/RCommon - Backup.TestBase.Data.csproj` - tracked stray copies, in no solution, still carrying net8.0.

**Modify**
- `Src/Directory.Build.props`, `Tests/Directory.Build.props` - import the shared props; Tests move to `TargetFrameworks`; coverlet output becomes per-framework.
- 36 `Src/*/*.csproj` - target frameworks; 7 of them also drop per-framework dependency groups (`RCommon.Core`, `RCommon.EFCore`, `RCommon.Finbuckle`, `RCommon.MemoryCache`, `RCommon.Persistence`, `RCommon.RedisCache`, `RCommon.Authorization.Web`).
- `Src/RCommon.Finbuckle/FinbuckleTenantIdAccessor.cs`, `FinbuckleMultiTenantBuilder.cs` - remove `#if NET10_0` (would silently pick the old branch on net11.0).
- `Src/RCommon.Authorization.Web/Filters/AuthorizeCheckOperationFilter.cs`, `AuthorizationHeaderParameterOperationFilter.cs` - remove `#if NET10_0_OR_GREATER` else-branches.
- `Src/RCommon.Persistence/Transactions/IUnitOfWorkBuilder.cs` - delete a stale "Unmerged change from project (net8.0)" comment.
- `Tests/**/*.csproj` - per-framework version properties; drop local TFM overrides; `RCommon.Authorization.Web.Tests` drops Mvc.Core 2.3.0.
- `Examples/**/*.csproj` - Microsoft packages to 10.0.15.
- `Tools/RCommon.ApiReferenceGenerator/Program.cs` and `.csproj` - framework preference lists.
- `.github/workflows/build-dotnet8.yml` (renamed to `build-dotnet.yml`), `.github/workflows/deploy-website.yml`, `dotnet-tools.json`.

---

## Task 0: Branch, SDK check, and baseline

**Why first:** every later "no regression" claim compares against numbers captured now, on unmodified code.

- [ ] **Step 1: Developer creates the implementation branch**

Ask the developer to commit the staged docs and create the branch (agents must not):

```bash
git switch -c feature/dotnet11-framework-matrix
```

- [ ] **Step 2: Verify the SDKs**

Run: `dotnet --list-sdks`
Expected: a `10.0.x` line and `11.0.100` (a `9.0.x` line may also be present).

- [ ] **Step 3: Capture the baseline build**

Run: `dotnet build Src/RCommon.sln -c Release --nologo 2>&1 | tee "$TEMP/baseline-build.txt" | tail -5`
Expected: `Build succeeded.` Note the `N Warning(s)` count; it is the "no new warnings" reference.

- [ ] **Step 4: Capture the baseline unit-test counts**

```bash
dotnet test Src/RCommon.sln -c Release --no-build --filter "Category!=Integration" --nologo 2>&1 \
  | tee "$TEMP/baseline-unit.txt" | grep -E "^(Passed|Failed)!"
```
Expected: every line starts `Passed!`, one per test assembly, each ending `(net10.0)`. If any line starts `Failed!`, stop and tell the developer: the baseline is not green.

- [ ] **Step 5: Normalize the counts for later comparison**

```bash
grep -E "^(Passed|Failed)!" "$TEMP/baseline-unit.txt" \
  | sed -E 's/.*Total: +([0-9]+).* - (.*)\.dll \((.*)\)/\2 \3 \1/' | sort > "$TEMP/baseline-counts.txt"
wc -l "$TEMP/baseline-counts.txt"
```
Expected: one line per test assembly (project, framework, total).

No files change in this task, so there is nothing to stage.

---

## Task 1: Shared per-framework version file

**Files:**
- Create: `Directory.FrameworkVersions.props`
- Modify: `Src/Directory.Build.props`, `Tests/Directory.Build.props`

- [ ] **Step 1: Confirm the property does not exist yet (red)**

Run: `dotnet msbuild Src/RCommon.Core/RCommon.Core.csproj -getProperty:MicrosoftPackagesVersion -p:TargetFramework=net11.0`
Expected: an empty line.

- [ ] **Step 2: Verify the version numbers to be used**

```bash
v() { curl -s "https://api.nuget.org/v3-flatcontainer/$1/index.json" | tr -d ' \n' | grep -oE '"[0-9]+(\.[0-9]+)*"' | tr -d '"' | sort -V; }
v microsoft.extensions.hosting | grep -E "^(10|11)\." | tail -3
v npgsql.entityframeworkcore.postgresql | grep -E "^(10|11)\." | tail -3
```
Expected: the 10.x list ends `10.0.15` and the 11.x list contains `11.0.0` for Microsoft.Extensions.Hosting; Npgsql EF Core shows `10.0.4` (latest 10.x) and `11.0.0`. If the latest 10.x patch is newer than `10.0.15` / `10.0.4`, use the newer value in Step 3.

- [ ] **Step 3: Create the shared props file**

`Directory.FrameworkVersions.props`:

```xml
<Project>
  <!--
    Single source of truth for Microsoft-owned package versions, per target framework.
    A net11.0 build must not mix 10.0.x and 11.0.x assemblies: a test project that pins an older
    Microsoft.Extensions.* than the library it references fails restore with NU1605. Every Src and
    Tests project therefore references $(MicrosoftPackagesVersion) instead of a literal version.

    Covers: Microsoft.Extensions.*, Microsoft.EntityFrameworkCore.*, Microsoft.Data.Sqlite and
    Microsoft.AspNetCore.* packages.

    Examples are net10.0-only and pin the net10.0 value below as a literal. When bumping the 10.0.x
    value here, bump the Examples to match.
  -->
  <PropertyGroup Condition="'$(TargetFramework)' == 'net10.0'">
    <MicrosoftPackagesVersion>10.0.15</MicrosoftPackagesVersion>
    <NpgsqlEfCoreVersion>10.0.4</NpgsqlEfCoreVersion>
  </PropertyGroup>
  <PropertyGroup Condition="'$(TargetFramework)' == 'net11.0'">
    <MicrosoftPackagesVersion>11.0.0</MicrosoftPackagesVersion>
    <NpgsqlEfCoreVersion>11.0.0</NpgsqlEfCoreVersion>
  </PropertyGroup>
</Project>
```

- [ ] **Step 4: Import it from both props files**

In `Src/Directory.Build.props` add as the first child of `<Project>`:

```xml
  <Import Project="$(MSBuildThisFileDirectory)..\Directory.FrameworkVersions.props" />
```

In `Tests/Directory.Build.props` add the identical line as the first child of `<Project>`.

- [ ] **Step 5: Verify (green)**

```bash
dotnet msbuild Src/RCommon.Core/RCommon.Core.csproj -getProperty:MicrosoftPackagesVersion -p:TargetFramework=net11.0
dotnet msbuild Src/RCommon.Core/RCommon.Core.csproj -getProperty:MicrosoftPackagesVersion -p:TargetFramework=net10.0
dotnet msbuild Tests/RCommon.Core.Tests/RCommon.Core.Tests.csproj -getProperty:NpgsqlEfCoreVersion -p:TargetFramework=net11.0
```
Expected, in order: `11.0.0`, `10.0.15`, `11.0.0`.

- [ ] **Step 6: Stage for review**

```bash
git add Directory.FrameworkVersions.props Src/Directory.Build.props Tests/Directory.Build.props
```
Present the staged diff to the developer. Suggested message: "Define per-framework Microsoft package versions in one shared props file so net10 and net11 builds cannot mix assembly majors".

---

## Task 2: Retarget `Src/` to net10.0;net11.0

**Files:** 36 `Src/*/*.csproj`; the 7 csproj files listed in File Structure; 2 Finbuckle `.cs`; 2 Authorization.Web filter `.cs`; `IUnitOfWorkBuilder.cs`. Delete the two stray backup csproj files.

- [ ] **Step 1: Delete the stray backup projects**

Confirm nothing references them, then remove:

```bash
grep -rn "Backup" --include=*.sln --include=*.csproj --include=*.yml --include=*.props . | grep -v node_modules | grep -v "/website/"
git rm "Src/RCommon.Core/RCommon - Backup.Core.csproj" "Tests/RCommon.TestBase.Data/RCommon - Backup.TestBase.Data.csproj"
```
Expected from the grep: no hits (they are in no solution). If anything references them, stop and ask the developer.

- [ ] **Step 2: Observe the starting point (red)**

Run: `grep -l "net8.0\|net9.0" Src/*/*.csproj | wc -l`
Expected: `36`.

- [ ] **Step 3: Retarget all Src projects**

```bash
for f in Src/*/*.csproj; do
  sed -i 's|<TargetFrameworks>net8.0;net9.0;net10.0</TargetFrameworks>|<TargetFrameworks>net10.0;net11.0</TargetFrameworks>|' "$f"
done
grep -L "<TargetFrameworks>net10.0;net11.0</TargetFrameworks>" Src/*/*.csproj
```
Expected: the final `grep -L` prints nothing. If it lists a project, that project uses a different format (for example `RCommon.Web`); open it and set `net10.0;net11.0` by hand.

- [ ] **Step 4: Replace the per-framework dependency groups in the 7 csproj files**

Delete every `<ItemGroup Condition=" '$(TargetFramework)' == 'net8.0' ">`, `net9.0`, and `net10.0` group in these files and replace them with the single unconditional group shown.

`Src/RCommon.Core/RCommon.Core.csproj`:
```xml
	<ItemGroup>
		<PackageReference Include="Microsoft.Extensions.Configuration.Binder" Version="$(MicrosoftPackagesVersion)" />
		<PackageReference Include="Microsoft.Extensions.Options" Version="$(MicrosoftPackagesVersion)" />
		<PackageReference Include="Microsoft.Extensions.Hosting" Version="$(MicrosoftPackagesVersion)" />
		<PackageReference Include="Microsoft.Extensions.DependencyInjection" Version="$(MicrosoftPackagesVersion)" />
		<PackageReference Include="Nito.AsyncEx.Context" Version="5.1.2" />
	</ItemGroup>
```

`Src/RCommon.EfCore/RCommon.EFCore.csproj`:
```xml
	<ItemGroup>
		<PackageReference Include="Microsoft.EntityFrameworkCore" Version="$(MicrosoftPackagesVersion)" />
		<PackageReference Include="Microsoft.EntityFrameworkCore.Relational" Version="$(MicrosoftPackagesVersion)" />
		<PackageReference Include="Microsoft.Extensions.Hosting.Abstractions" Version="$(MicrosoftPackagesVersion)" />
	</ItemGroup>
```

`Src/RCommon.Finbuckle/RCommon.Finbuckle.csproj` (the version is bumped to the latest in Task 4):
```xml
	<ItemGroup>
		<PackageReference Include="Finbuckle.MultiTenant" Version="10.0.8" />
	</ItemGroup>
```

`Src/RCommon.MemoryCache/RCommon.MemoryCache.csproj`:
```xml
	<ItemGroup>
		<PackageReference Include="Microsoft.Extensions.Caching.Memory" Version="$(MicrosoftPackagesVersion)" />
	</ItemGroup>
```

`Src/RCommon.Persistence/RCommon.Persistence.csproj` - replace the last `ItemGroup` (the three conditional `Microsoft.Extensions.Hosting.Abstractions` lines) with:
```xml
  <ItemGroup>
    <PackageReference Include="Microsoft.Extensions.Hosting.Abstractions" Version="$(MicrosoftPackagesVersion)" />
  </ItemGroup>
```

`Src/RCommon.RedisCache/RCommon.RedisCache.csproj` - this also removes the `System.IO.Pipelines 8.0.0` pin and its comment, which existed only for net8.0:
```xml
	<ItemGroup>
		<PackageReference Include="Microsoft.Extensions.Caching.StackExchangeRedis" Version="$(MicrosoftPackagesVersion)" />
	</ItemGroup>
```

`Src/RCommon.Authorization.Web/RCommon.Authorization.Web.csproj` (Swashbuckle and Microsoft.OpenApi move in a later stage; the pin now applies to both frameworks):
```xml
	<ItemGroup>
		<PackageReference Include="Swashbuckle.AspNetCore.SwaggerGen" Version="10.1.7" />
		<!-- Pin patched Microsoft.OpenApi: Swashbuckle 10.x pulls a vulnerable 2.x transitively
		     (CVE-2026-49451, GHSA-v5pm-xwqc-g5wc, affects <= 2.7.4). 2.7.5 is the patched 2.x. -->
		<PackageReference Include="Microsoft.OpenApi" Version="2.7.5" />
	</ItemGroup>
```

Verify no conditional framework groups remain:
Run: `grep -rn "Condition=.*TargetFramework" Src --include=*.csproj`
Expected: no output.

- [ ] **Step 5: Remove the Finbuckle `#if NET10_0` branches**

Both Finbuckle versions are now 10.x, so the `new()` constraint must go on every framework. Without this change net11.0 would compile the old `new()` branch (`NET10_0` is false on net11.0) and net10.0 and net11.0 consumers would see different public APIs.

`Src/RCommon.Finbuckle/FinbuckleTenantIdAccessor.cs` - replace the `<remarks>` and the `#if ... #endif` block with:
```csharp
    /// <remarks>
    /// No <c>new()</c> constraint -- see the remarks on <see cref="IFinbuckleMultiTenantBuilder{TTenantInfo}"/>.
    /// </remarks>
    public class FinbuckleTenantIdAccessor<TTenantInfo> : ITenantIdAccessor
        where TTenantInfo : class, ITenantInfo
```

`Src/RCommon.Finbuckle/FinbuckleMultiTenantBuilder.cs` - same treatment:
```csharp
    /// <remarks>
    /// No <c>new()</c> constraint -- see the remarks on <see cref="IFinbuckleMultiTenantBuilder{TTenantInfo}"/>.
    /// </remarks>
    public class FinbuckleMultiTenantBuilder<TTenantInfo> : IFinbuckleMultiTenantBuilder<TTenantInfo>
        where TTenantInfo : class, ITenantInfo
```

- [ ] **Step 6: Collapse the Authorization.Web `#if` blocks to the net10 branch**

`Src/RCommon.Authorization.Web/Filters/AuthorizeCheckOperationFilter.cs` - replace the `#if/#else/#endif` using block with `using Microsoft.OpenApi;`, and replace the `#if NET10_0_OR_GREATER ... #else ... #endif` body with only the first branch:
```csharp
            var oAuthScheme = new OpenApiSecuritySchemeReference("oauth2");

            operation.Security = new List<OpenApiSecurityRequirement>
                {
                    new OpenApiSecurityRequirement
                    {
                        [ oAuthScheme ] = new List<string> { "api" }
                    }
                };
```

`Src/RCommon.Authorization.Web/Filters/AuthorizationHeaderParameterOperationFilter.cs` - same: `using Microsoft.OpenApi;`, and:
```csharp
                operation.Parameters ??= [];
```

- [ ] **Step 7: Remove the stale merge comment**

In `Src/RCommon.Persistence/Transactions/IUnitOfWorkBuilder.cs` delete the `/* Unmerged change from project 'RCommon.Persistence (net8.0)' ... */` block at the top of the file (lines 2-10), keeping `using System;` and everything after it.

- [ ] **Step 8: Build every Src project on both frameworks**

```bash
for p in Src/*/*.csproj; do
  out=$(dotnet build "$p" -c Release --nologo -v:q 2>&1)
  echo "$out" | grep -E "error|warning" && echo "FAILED: $p" || echo "OK: $p"
done
```
Expected: `OK:` for all 36. Any `FAILED:` stops the task.

Decision gate: if a project fails only on `net11.0`, record the exact error and ask the developer before changing anything. Do not add a version cap to work around it.

- [ ] **Step 9: Stage for review**

```bash
git add -A Src Tests/RCommon.TestBase.Data
git status --short | head -60
```
Confirm only intended files are staged. Suggested message: "Retarget Src to net10.0;net11.0 and drop per-framework dependency branches that existed only for net8/net9".

---

## Task 3: Retarget `Tests/` and remove Mvc.Core 2.3.0

**Files:** `Tests/Directory.Build.props`; all `Tests/**/*.csproj`; `Tests/RCommon.Authorization.Web.Tests/RCommon.Authorization.Web.Tests.csproj`.

- [ ] **Step 1: Observe the failure (red)**

Run: `dotnet build Src/RCommon.sln -c Release --nologo 2>&1 | grep -c "NU1605"`
Expected: a number greater than 0. Test projects still pin literal `10.0.8` while the libraries now require `$(MicrosoftPackagesVersion)`, which is the downgrade error this task exists to remove.

- [ ] **Step 2: Move the test projects to both frameworks and make coverage output per-framework**

In `Tests/Directory.Build.props` replace `<TargetFramework>net10.0</TargetFramework>` with:
```xml
    <TargetFrameworks>net10.0;net11.0</TargetFrameworks>
```
and change the coverlet output line to:
```xml
    <CoverletOutput>$(MSBuildProjectDirectory)/TestResults/coverage/$(TargetFramework)/</CoverletOutput>
```
Why: with two frameworks, both inner test runs would otherwise write `coverage.cobertura.xml` to the same path, and parallel runs can collide on the file.

- [ ] **Step 3: Remove local framework overrides**

Delete the framework line (keep the rest of the file) in:
- `Tests/RCommon.ApplicationServices.Tests/RCommon.ApplicationServices.Tests.csproj`: `<TargetFramework>net10.0</TargetFramework>`
- `Tests/RCommon.Persistence.Tests/RCommon.Persistence.Tests.csproj`: `<TargetFramework>net10.0</TargetFramework>`
- `Tests/RCommon.TestBase/RCommon.TestBase.csproj`: `<TargetFrameworks>net10.0</TargetFrameworks>`
- `Tests/RCommon.TestBase.Data/RCommon.TestBase.Data.csproj`: `<TargetFrameworks>net10.0</TargetFrameworks>`

These now inherit `net10.0;net11.0` from `Tests/Directory.Build.props`. If the `PropertyGroup` becomes empty, remove it.

- [ ] **Step 4: Switch literal Microsoft versions to the shared properties**

```bash
for f in Tests/*/*.csproj; do
  sed -i -E \
    -e 's#(Include="(Microsoft\.Extensions\.[A-Za-z.]+|Microsoft\.EntityFrameworkCore(\.[A-Za-z]+)?|Microsoft\.Data\.Sqlite)" Version=")10\.0\.8"#\1$(MicrosoftPackagesVersion)"#' \
    -e 's#(Include="Npgsql\.EntityFrameworkCore\.PostgreSQL" Version=")10\.0\.0"#\1$(NpgsqlEfCoreVersion)"#' \
    "$f"
done
grep -rn 'Version="10\.0\.[0-9]*"' Tests --include=*.csproj
```
Expected: the final `grep` prints nothing. Anything it prints is a Microsoft package the pattern missed; add it to the pattern and re-run.

- [ ] **Step 5: Replace Mvc.Core 2.3.0 with the shared framework**

In `Tests/RCommon.Authorization.Web.Tests/RCommon.Authorization.Web.Tests.csproj`, remove `<PackageReference Include="Microsoft.AspNetCore.Mvc.Core" Version="2.3.0" />` and add:
```xml
  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
  </ItemGroup>
```
The tests use `Mvc.Abstractions`, `Mvc.ApiExplorer`, and `Mvc.Authorization`, all of which ship in the shared framework.

- [ ] **Step 6: Build the whole solution (green)**

Run: `dotnet build Src/RCommon.sln -c Release --nologo 2>&1 | tail -5`
Expected: `Build succeeded.` and `0 Error(s)`; the warning count is not higher than the baseline from Task 0, and the output contains no `NU1605`.

- [ ] **Step 7: Run the unit suite on both frameworks**

```bash
dotnet test Src/RCommon.sln -c Release --no-build --filter "Category!=Integration" --nologo 2>&1 \
  | tee "$TEMP/task3-unit.txt" | grep -E "^(Passed|Failed)!"
```
Expected: every line `Passed!`, each project appearing once for `(net10.0)` and once for `(net11.0)`.

Decision gate: if a project fails only on `net11.0`, the suspects are the EF Core 11 integrations that were built against EF Core 10 (`WolverineFx.EntityFrameworkCore`, `MassTransit.EntityFrameworkCore`). Record the failing project and the exception, then stop and ask the developer whether to cap the net11 asset or change the dependency. Do not decide this alone.

- [ ] **Step 8: Stage for review**

```bash
git add -A Tests
```
Suggested message: "Run every test project on net10.0 and net11.0, with Microsoft package versions taken from the shared per-framework props, and drop the legacy Mvc.Core 2.3.0 reference".

---

## Task 4: Low-risk dependency bumps (non-Microsoft)

**Files:** every `*.csproj` and `Directory.Build.props` that references a package in the table. Held and out-of-stage packages are untouched.

- [ ] **Step 1: List every pinned package with its latest stable version**

```bash
latest() { curl -s "https://api.nuget.org/v3-flatcontainer/$(echo "$1" | tr 'A-Z' 'a-z')/index.json" | tr -d ' \n' | grep -oE '"[0-9]+(\.[0-9]+)*"' | tr -d '"' | sort -V | tail -1; }
git ls-files '*.csproj' '*.props' | xargs grep -ohE 'Include="[^"]+" Version="[0-9][^"]*"' \
  | sed -E 's/Include="([^"]+)" Version="([^"]+)"/\1 \2/' | sort -u \
  | while read id cur; do echo "$id $cur $(latest "$id")"; done | tee "$TEMP/package-latest.txt"
```
Expected: one line per package: `Id current latest`. The regex matches stable versions only, so the `MediatR [12.5.0,13.0.0)` range and the `$(...)` property versions are not listed (correct: both are left alone).

- [ ] **Step 2: Decide the target list**

Create `$TEMP/bumps.txt` with `Id NewVersion` per line. Include every package whose latest is newer than current **except**:

| Exclude | Reason |
|---|---|
| `WolverineFx*`, `Swashbuckle.*`, `Microsoft.OpenApi`, `AWSSDK.S3`, `AwesomeAssertions`, `xunit`, `xunit.runner.visualstudio` | Own stages |
| `Microsoft.Extensions.*`, `Microsoft.EntityFrameworkCore*`, `Microsoft.AspNetCore.*`, `Microsoft.Data.Sqlite`, `Npgsql.EntityFrameworkCore.PostgreSQL` | Per-framework mechanism (Tasks 1, 3, 5) |
| `MassTransit`, `MassTransit.EntityFrameworkCore` | **License hold: set both to exactly `8.5.12`**, not the latest (9.x is commercial) |
| `Microsoft.VisualStudio.Web.CodeGeneration.Design` | Examples-only; no stable 11 build (Task 5) |

Starting point from the design (re-verify against `package-latest.txt`; the file is authoritative):

```
Finbuckle.MultiTenant 10.2.0
FluentValidation 12.2.0
FluentValidation.DependencyInjectionExtensions 12.2.0
Dapper 2.1.100
Dommel 3.5.3
linq2db.Extensions 6.6.0
linq2db.SQLite 6.6.0
Stateless 5.21.0
Azure.Storage.Blobs 12.30.2
Microsoft.Identity.Client 4.92.0
Microsoft.IdentityModel.JsonWebTokens 8.23.0
Serilog 4.4.0
Serilog.Extensions.Logging 11.0.0
Serilog.Settings.Configuration 11.0.0
Testcontainers.PostgreSql 4.17.0
Testcontainers.RabbitMq 4.17.0
Moq 4.21.0
Microsoft.NET.Test.Sdk 18.12.0
NUnit3TestAdapter 6.3.1
coverlet.collector 10.1.1
coverlet.msbuild 10.1.1
MinVer 8.0.0
Microsoft.Data.SqlClient 7.1.2
nunit 5.0.0
NuGet.Packaging 8.0.0
NuGet.Protocol 8.0.0
MassTransit 8.5.12
MassTransit.EntityFrameworkCore 8.5.12
```
Also include any other package in `package-latest.txt` that has a newer stable version and is not excluded above (for example `Azure.Identity`, `Bogus`, `Shouldly`, `SendGrid`, `Newtonsoft.Json`, `SQLitePCLRaw.lib.e_sqlite3`, `linq2db` family).

- [ ] **Step 3: License check for every major-version jump**

For each package in `bumps.txt` where the major number changes:
```bash
id=<lowercase id>; ver=<new version>
curl -s "https://api.nuget.org/v3-flatcontainer/$id/$ver/$id.nuspec" | grep -iE "<license|licenseUrl"
```
Expected: a permissive SPDX expression (`MIT`, `Apache-2.0`, `BSD-*`) or the same license as before. A package with no license field, or a commercial/reciprocal one, comes off the list and is added to the hold list the developer sees in the PR description. Stop and ask if anything is unclear.

- [ ] **Step 4: Apply the bumps**

```bash
while read id ver; do
  esc=$(printf '%s' "$id" | sed 's/\./\\./g')
  git ls-files '*.csproj' '*.props' | xargs sed -i -E \
    "s#(Include|Update)=\"$esc\" Version=\"[0-9][^\"]*\"#\1=\"$id\" Version=\"$ver\"#"
done < "$TEMP/bumps.txt"
git diff --stat | tail -3
```
Expected: the diff touches many csproj files and no source files.

- [ ] **Step 5: Confirm the holds survived**

```bash
grep -rhn "MassTransit" --include=*.csproj Src Tests | grep -o 'Version="[^"]*"' | sort | uniq -c
grep -rn "MediatR" --include=*.csproj Src
```
Expected: MassTransit versions are all `8.5.12`; the MediatR reference is still `[12.5.0,13.0.0)`.

- [ ] **Step 6: Restore, build, and test on both frameworks**

```bash
dotnet build Src/RCommon.sln -c Release --nologo 2>&1 | tail -5
dotnet test Src/RCommon.sln -c Release --no-build --filter "Category!=Integration" --nologo 2>&1 | grep -E "^(Passed|Failed)!"
```
Expected: `Build succeeded.`, no new warnings versus baseline, all `Passed!`.

Decision gate: if a bump breaks the build or a test, identify the package by bisecting `bumps.txt` (apply half, test, repeat). Revert that one package to its previous version, record why, and continue. Do not change test assertions to make a bump pass. Specific watch-points: `Serilog.Extensions.Logging` / `Serilog.Settings.Configuration` 11.x (may require Microsoft.Extensions.Logging 11 and fail on net10; if so, extend `Directory.FrameworkVersions.props` rather than pinning), `nunit` 5, `Microsoft.Data.SqlClient` 7, `MinVer` 8.

- [ ] **Step 7: Stage for review**

```bash
git add -A
git status --short | grep -v "\.csproj\|\.props" || true
```
Expected: nothing other than csproj/props files listed by the second command. Suggested message: "Bring non-Microsoft dependencies to their latest permissively licensed versions; hold MassTransit at 8.5.12 and MediatR at 12.5.x".

---

## Task 5: Examples and Tools to 10.0.15

**Files:** `Examples/**/*.csproj`, `Tools/RCommon.ApiReferenceGenerator/RCommon.ApiReferenceGenerator.csproj`, `Tools/RCommon.ApiReferenceGenerator/Program.cs`.

- [ ] **Step 1: Bump Microsoft packages in Examples**

Examples are `net10.0` only and pin literal versions:
```bash
for f in Examples/*/*/*.csproj; do
  sed -i -E 's#(Include="(Microsoft\.(Extensions|EntityFrameworkCore|AspNetCore)\.[A-Za-z.]+|Microsoft\.Data\.Sqlite)" Version=")10\.0\.[0-9]+"#\110.0.15"#' "$f"
done
grep -rhn 'Include="Microsoft\.\(Extensions\|EntityFrameworkCore\|AspNetCore\)' Examples --include=*.csproj | grep -v 'Version="10.0.15"'
```
Expected: the `grep` prints nothing. `Microsoft.VisualStudio.Web.CodeGeneration.Design` has no stable 11 build; set it to the latest stable 10.x (`10.0.3` per the design) by hand.

- [ ] **Step 2: Bump the generator's runtime package**

In `Tools/RCommon.ApiReferenceGenerator/RCommon.ApiReferenceGenerator.csproj` change `System.Reflection.MetadataLoadContext` from `10.0.0` to `10.0.15`.

- [ ] **Step 3: Update the generator's framework preference lists**

In `Tools/RCommon.ApiReferenceGenerator/Program.cs`:
```csharp
    var preferredTfms = new[] { "net10.0", "net11.0" };
```
(in `FindPackageAssemblies`, line ~88) and
```csharp
    var preferredTfmOrder = new[] { "net10.0", "net11.0", "netstandard2.1", "netstandard2.0" };
```
(in `FindNuGetLibraryPaths`, line ~144). net10.0 stays first so the generated reference describes the LTS asset.

- [ ] **Step 4: Build and test Examples**

```bash
dotnet build Examples/Examples.sln -c Release --nologo 2>&1 | tail -5
dotnet test Examples/Examples.sln -c Release --no-build --filter "Category!=Integration" --nologo 2>&1 | grep -E "^(Passed|Failed)!"
```
Expected: `Build succeeded.`; every test line `Passed!`. Examples that start containers (Testcontainers Postgres) need Podman or Docker; if the container host is unavailable, say so rather than reporting them as passed.

- [ ] **Step 5: Run two example apps**

```bash
dotnet run --project Examples/Json/Examples.Json.SystemTextJson -c Release
dotnet run --project Examples/Validation/Examples.Validation.FluentValidation -c Release
```
Expected: each runs to completion with exit code 0 and no unhandled exception. If an example needs external services, pick another from `Examples/StateMachines` or `Examples/Caching/Examples.Caching.MemoryCaching`.

- [ ] **Step 6: Verify the generator output is unchanged**

```bash
dotnet run --project Tools/RCommon.ApiReferenceGenerator -c Release -- Src website/static/api-reference-full.txt
git diff --stat website/static/api-reference-full.txt
```
Expected: no diff, or only a diff the developer recognizes as consequential (framework-related text). If the file is not tracked, `git status` shows it as untracked; leave it out of the stage and tell the developer.

- [ ] **Step 7: Stage for review**

```bash
git add Examples Tools
```
Suggested message: "Move Examples and the API reference generator to the 10.0.15 Microsoft packages and prefer net10/net11 assets".

---

## Task 6: CI workflows and tooling

**Files:** rename `.github/workflows/build-dotnet8.yml` to `build-dotnet.yml`; modify it, `.github/workflows/deploy-website.yml`, `dotnet-tools.json`.

- [ ] **Step 1: Verify action versions, the Azurite tag, and tool versions**

```bash
for r in actions/checkout actions/setup-dotnet actions/upload-artifact actions/download-artifact codecov/codecov-action actions/setup-node pnpm/action-setup actions/upload-pages-artifact actions/deploy-pages Azure/Azurite; do
  printf "%s " $r; curl -s https://api.github.com/repos/$r/releases/latest | grep -m1 '"tag_name"'
done
curl -s https://mcr.microsoft.com/v2/azure-storage/azurite/tags/list | tr -d ' \n' | grep -oE '"3\.[0-9]+\.[0-9]+"' | tr -d '"' | sort -V | tail -1
for p in minver-cli dotnet-reportgenerator-globaltool; do printf "%s " $p; curl -s https://api.nuget.org/v3-flatcontainer/$p/index.json | tr -d ' \n' | grep -oE '"[0-9]+(\.[0-9]+)*"' | tr -d '"' | sort -V | tail -1; done
```
Expected on 2026-11-24: checkout v7.x, setup-dotnet v6.x, upload-artifact v7.x, download-artifact v8.x, codecov-action v7.x, setup-node v7.x, pnpm/action-setup v6.x, upload-pages-artifact v5.x, deploy-pages v5.x, Azurite `3.38.0`, minver-cli `8.0.0`, reportgenerator `5.6.1`. Use the values this prints if they are newer. If a printed major is lower than expected, stop and report.

- [ ] **Step 2: Rename the workflow**

```bash
git mv .github/workflows/build-dotnet8.yml .github/workflows/build-dotnet.yml
```
Nothing in the repo links to the old name except historical plan documents, which stay unchanged.

- [ ] **Step 3: Edit `build-dotnet.yml`**

Apply these changes:

1. `name: Build, Test, and Publish .NET 10/11 Solution`
2. In both `Setup .NET SDKs` steps replace the three-line list with:
   ```yaml
          dotnet-version: |
            10.0.x
            11.0.x
   ```
3. In the `publish` job replace `dotnet-version: '8.0.x'` with `dotnet-version: '10.0.x'`.
4. Action versions: `actions/checkout@v7`, `actions/setup-dotnet@v6`, `actions/upload-artifact@v7` (both uses), `actions/download-artifact@v8`, `codecov/codecov-action@v7`.
5. `Install MinVer CLI`: `run: dotnet tool install --global minver-cli --version 8.0.0`
6. In `Start storage emulators`, pin Azurite and note the LocalStack hold:
   ```yaml
          # LocalStack is held at tag 3: newer tags reportedly require LOCALSTACK_AUTH_TOKEN
          # (see docs/specs/platform-support/platform-support.md, license-hold register).
          docker run -d --name localstack -p 4566:4566 -e SERVICES=s3 localstack/localstack:3
   ```
   and `mcr.microsoft.com/azure-storage/azurite:3.38.0` in place of `:latest`.
7. In the `integration-tests` job replace the single `Run integration tests` step with two sequential steps, so the two frameworks never hit the same fixed-endpoint emulators (LocalStack bucket, Azurite container) at the same time and the 2 GiB container host is not doubled:
   ```yaml
      - name: Run integration tests (net10.0)
        run: |
          dotnet test Src/RCommon.sln \
            --configuration Release \
            --no-build \
            --framework net10.0 \
            --verbosity normal \
            --filter "Category=Integration"

      - name: Run integration tests (net11.0)
        run: |
          dotnet test Src/RCommon.sln \
            --configuration Release \
            --no-build \
            --framework net11.0 \
            --verbosity normal \
            --filter "Category=Integration"
   ```

The `build-and-test` unit run keeps its single `dotnet test` command; unit tests touch no shared endpoints, so both frameworks run safely in one invocation and each result line already names its framework.

- [ ] **Step 4: Edit `deploy-website.yml`**

`actions/checkout@v7`, `pnpm/action-setup@v6`, `actions/setup-node@v7`, `actions/upload-pages-artifact@v5`, `actions/deploy-pages@v5`. Leave `node-version` and the pnpm `version` alone (website dependencies are out of scope).

- [ ] **Step 5: Align `dotnet-tools.json`**

Change `dotnet-reportgenerator-globaltool` from `5.5.1` to `5.6.1`.
Run: `dotnet tool restore && dotnet reportgenerator -h | head -3`
Expected: restore succeeds and prints the 5.6.1 banner.

- [ ] **Step 6: Lint the workflows**

Run (if a container engine is available):
```bash
docker run --rm -v "$PWD:/repo" --workdir /repo rhysd/actionlint:latest -color
```
Expected: no output. If no container engine is available, skip it; the pull-request run is the verification (Task 8).

- [ ] **Step 7: Stage for review**

```bash
git add .github dotnet-tools.json
```
Suggested message: "Run CI on SDK 10 and 11, publish from SDK 10, run integration suites per framework, and move actions and tool pins to supported versions".

---

## Task 7: Leftover scan

- [ ] **Step 1: Search for remnants**

```bash
grep -rnE "net8\.0|net9\.0|NET8_0|NET9_0|\.NET 8|\.NET 9" Src Tests Examples Tools .github dotnet-tools.json \
  --include=*.cs --include=*.csproj --include=*.props --include=*.yml --include=*.json | grep -v "/obj/\|/bin/"
```
Expected: no output. Anything printed gets fixed in the file it names (or, if it is in a README, left for the 3.3.0 release stage and noted to the developer).

- [ ] **Step 2: Search for literal Microsoft versions that should be properties**

```bash
grep -rnE 'Include="Microsoft\.(Extensions|EntityFrameworkCore|AspNetCore)[^"]*" Version="1[01]\.' Src Tests --include=*.csproj
```
Expected: no output.

- [ ] **Step 3: Stage anything changed**

```bash
git add -A Src Tests Examples Tools .github
```
(If nothing changed, there is nothing to stage.)

---

## Task 8: Full verification and hand-off

- [ ] **Step 1: Clean build from scratch**

```bash
git clean -xdn -- Src Tests Examples Tools | head
dotnet restore Src/RCommon.sln
dotnet build Src/RCommon.sln -c Release --no-restore --nologo 2>&1 | tail -5
```
Expected: `Build succeeded.`, `0 Error(s)`, warnings not above baseline, and no `NU1605`/`NU190x`. (The first command is a dry run that only lists build output; do not delete anything unless the developer asks.)

- [ ] **Step 2: Unit counts match the baseline**

```bash
dotnet test Src/RCommon.sln -c Release --no-build --filter "Category!=Integration" --nologo 2>&1 | tee "$TEMP/final-unit.txt" | grep -E "^(Failed)!" ; \
grep -E "^(Passed|Failed)!" "$TEMP/final-unit.txt" | sed -E 's/.*Total: +([0-9]+).* - (.*)\.dll \((.*)\)/\2 \3 \1/' | sort > "$TEMP/final-counts.txt"
diff <(grep " net10.0 " "$TEMP/baseline-counts.txt") <(grep " net10.0 " "$TEMP/final-counts.txt") && echo "net10 counts match baseline"
diff <(grep " net10.0 " "$TEMP/final-counts.txt" | sed 's/ net10.0 / X /') <(grep " net11.0 " "$TEMP/final-counts.txt" | sed 's/ net11.0 / X /') && echo "net11 counts match net10"
```
Expected: no `Failed!` lines, then both confirmation lines. A project present for net10.0 and missing or different for net11.0 is a failure to explain.

- [ ] **Step 3: Vulnerability and deprecation scan**

```bash
dotnet list Src/RCommon.sln package --vulnerable --include-transitive 2>&1 | grep -E "Severity|has the following vulnerable" | head
dotnet list Src/RCommon.sln package --deprecated 2>&1 | grep -E ">" | head
```
Expected: no vulnerable packages. The known `Microsoft.OpenApi` 2.7.5 pin stays until the Swashbuckle stage and must not be flagged. Report any other finding to the developer rather than fixing it silently.

- [ ] **Step 4: Integration suite**

Locally, if a container engine with enough memory is available (see the Podman note in the project memory index), start LocalStack and Azurite as in `build-dotnet.yml`, then run each framework in turn:
```bash
dotnet test Src/RCommon.sln -c Release --no-build --framework net10.0 --filter "Category=Integration" --nologo
dotnet test Src/RCommon.sln -c Release --no-build --framework net11.0 --filter "Category=Integration" --nologo
```
Expected: all pass. If the local environment cannot run containers, state that explicitly; the pull-request `integration-tests` job then becomes the required evidence. A container start timeout is an environment failure to re-run, not a code regression.

- [ ] **Step 5: Hand off for the pull request**

Present the developer with this checklist for the PR description, filled in with real results:

- Frameworks: Src and Tests on `net10.0;net11.0`; Examples on `net10.0`.
- Build clean on both frameworks; warning count vs baseline.
- Unit tests: totals per framework, matching baseline.
- Integration: local result or "see CI".
- Holds: MassTransit 8.5.12 (Apache-2.0; 9.x commercial), MediatR 12.5.x (13.x RPL-1.5/commercial), LocalStack `3` (unverified).
- Not in this PR: Wolverine 6, Swashbuckle 11/OpenAPI 3, AWSSDK.S3 4, AwesomeAssertions 9, xunit v3, docs and release.
- Any decision-gate outcomes (net11 EF Core, per-package reverts) with the evidence.

Then wait for the developer. The developer commits, pushes, and confirms that the PR checks (`build-and-test` and `integration-tests`) are green on both frameworks before merging.
