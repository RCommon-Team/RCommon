# Docusaurus 3.10.2 Upgrade

Status: implemented 2026-11-30.
Jira: waived (infrastructure code; roadmap is outside LeadVenture).
Related: [website-maintenance.md](./website-maintenance.md) (the hygiene change that preceded this).

## Overview

The website moves from Docusaurus 3.4.0 to 3.10.2 as one change. All `@docusaurus/*` packages move together; the local search plugin moves to a release that supports 3.10. The upgrade closes the audit findings that came from the old framework tree and removes theme overrides that had become dead weight.

## Must Have

- Every `@docusaurus/*` dependency is pinned to the same version (`3.10.2`); `@easyops-cn/docusaurus-search-local` is `^0.55.3`.
- `pnpm build` succeeds with no deprecation warnings, and `pnpm typecheck` passes.
- `onBrokenMarkdownLinks` lives under `markdown.hooks` (the top-level option is deprecated).
- `pnpm audit` reports no known vulnerabilities. Transitive pins that upstream has not yet raised are forced with `pnpm.overrides` (see below), each one listed here so it can be dropped when upstream catches up.
- `engines.node` is `>=20.0`, which Docusaurus 3.10 requires. The deploy workflow already uses Node 20.
- The lockfile installs with `pnpm install --frozen-lockfile` under pnpm 9 (CI) as well as pnpm 10 (local).

## Theme overrides (`website/src/theme`)

Swizzled components copy upstream source, so they drift on every upgrade. Each was compared against the original 3.4.0 source (what we changed) and the 3.10.2 source (what upstream changed).

- **Removed, no real customization (identical to 3.4.0 upstream apart from formatting):** `DocItem` root, `DocItem/Paginator`, `DocItem/TOC/*`, `DocPaginator`, `DocRoot/*`, `DocSidebarItem/Html`, `Footer/*`, `Navbar/ColorModeToggle`, `Navbar/Layout`, `Navbar/Logo`, `Navbar/MobileSidebar/{Layout,PrimaryMenu,SecondaryMenu,Toggle}`, `Navbar/index`. Upstream now supplies them, including the new `inert` mobile panels and the three-state colour-mode toggle.
- **Removed, dead:** `AnnouncementBar` (no announcement bar is configured) and `CodeBlock/CopyButton` (upstream moved the component to `CodeBlock/Buttons/CopyButton`, so our copy was no longer used).
- **Kept and ported:** `DocItem/{Layout,Content,Footer,Metadata}`, `DocSidebarItem/{Category,Link}`, `Navbar/Content`, `Navbar/Search`, `Navbar/MobileSidebar/Header`, `TOC`, `Admonition/Icon/*`.
  - `useDoc`, `isActiveSidebarItem` and friends are imported from `@docusaurus/plugin-content-docs/client` (they left `theme-common/internal`).
  - `DocItem/Layout` uses `@theme/ContentVisibility` in place of the removed `@theme/Unlisted`.
  - `DocSidebarItem/Category` carries upstream's 3.10 logic (empty/collapsible split, click-to-collapse on the current page) plus our `addIconsToLabel` category icons.
  - `Navbar/Content` carries the new `ThemeClassNames.layout.navbar.*` classes and the cascade-layer padding rule.
  - `DocItem/Footer` no longer passes `formattedLastUpdatedAt`; `LastUpdated` formats the date itself.
  - `Navbar/Search` gets `z-index: 0` on the mobile container. The search plugin's icon sets `z-index: 1`, which otherwise paints it over the open mobile sidebar.

## Dependency overrides

| Override | Why | Drop when |
|---|---|---|
| `serialize-javascript` `^7.1.3` | `copy-webpack-plugin` pins `^6`; 6.x has RCE, DoS and XSS advisories | `copy-webpack-plugin` depends on 7.x |
| `tinypool` `^2.1.2` | `@docusaurus/core` pins `^1`; critical prototype-pollution advisories | `@docusaurus/core` depends on 2.x |
| `uuid@8` `^11.1.1` | `sockjs` (webpack-dev-server, dev only) pins `8.x` | `sockjs` upgrades |

All other findings cleared by regenerating the lockfile, which refreshed transitive dependencies within their existing ranges.

## Other changes forced by the upgrade

- `@types/react` and `@types/react-dom` (`^18`) are now devDependencies; they no longer arrive transitively and `typecheck` fails without them.
- `@docusaurus/tsconfig` 3.10 is stricter: `components/Thumbnail` gained explicit parameter types, and `DocItem/Content` reads the custom `is_guide` front-matter key through a cast.

## Must Not Do

- Must not adopt Docusaurus v4 future flags or `@docusaurus/faster`; both are optional and change build behaviour.
- Must not change documentation content.

## Verification

- `pnpm typecheck`, `pnpm build` (includes API reference and `llms-full.txt` generation), `pnpm audit`.
- Built site served and exercised in a browser: sidebar categories, icons and expand/collapse; navbar search returning results; colour-mode toggle; table of contents; paginator; JSON-LD; mobile sidebar; light and dark themes; no console errors.
- The lockfile installs with `--frozen-lockfile` under pnpm 9.15.

## Known issues, not changed here

- The "unreleased version" banner renders `RCommonNextversion` with no spaces. Cause: `.alert > div:first-child { display: flex }` in `custom.css` (written for admonition headings) also matches the version banner. This predates the upgrade.
- With `respectPrefersColorScheme`, the 3.10 colour-mode toggle is now three-state (light, dark, system) and shows a half-moon icon in system mode.

## Open Questions

- The `context7` widget, versioned-doc `editUrl`, GA consent, v4 future flags and `@docusaurus/faster` remain product or optional decisions.
