# Website Maintenance

Status: implemented 2026-11-30 (hygiene PR). The Docusaurus 3.10.2 upgrade is a separate change.
Jira: waived (infrastructure code; roadmap is outside LeadVenture).

## Overview

A review of the Docusaurus site (`website/`) after the 3.3.0 release found stale generated files tracked in git, a placeholder meta tag shipped on every page, stale framework statements, and build checks that were weaker than they looked. This change fixes what needs no dependency bump.

## Must Have

- Generated output is not tracked: `website/build/`, `website/.docusaurus/`, `website/static/api-reference-full.txt`, `website/static/llms-full.txt`. `pnpm build` regenerates them, and the deploy workflow always runs `pnpm build`.
- Hand-written `website/static/llms.txt` and the JSON-LD in `website/plugins/seo-structured-data.ts` state .NET 10 and .NET 11, not .NET 8, 9 and 10.
- No placeholder values ship in the page head. The `google-site-verification` meta tag held `YOUR_VERIFICATION_CODE`; it is removed. Add the real Search Console code when one exists.
- Broken heading anchors fail the build (`onBrokenAnchors: 'throw'`), the same as broken links already do. Verified by planting a broken anchor (build fails) and by the real docs (build passes).
- The deploy workflow installs the .NET SDK itself (`actions/setup-dotnet`), because `pnpm build` runs the API reference generator (`Tools/RCommon.ApiReferenceGenerator`, net10.0). It no longer depends on the runner image happening to ship an SDK.

## Must Not Do

- Must not upgrade any npm dependency here (see the Docusaurus upgrade change).
- Must not change documentation content.

## Considered and not done

- **Tailwind `content` path for `versioned_docs`:** no MDX under `docs/` or `versioned_docs/` uses Tailwind utility classes, so adding the path would only slow the build. Revisit if a versioned page starts using them.
- **Explicit `docs.lastVersion`:** the default is the first entry in `versions.json`, which is already the latest. Setting it would add an edit to every version cut.
- **`editUrl` for versioned docs, third-party `context7` widget, GA consent:** product decisions, not hygiene. Left for the owner.

## Open Questions

- Search Console verification code: obtain and add if the site is registered.
