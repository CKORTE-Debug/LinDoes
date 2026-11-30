# LinDoes Active Task

Last live verification: 2026-11-30T12:40:00+09:00  
Repository: `CKORTE-Debug/LinDoes`  
Default branch: `main`  
Last-known `main`: `717b4a8131884acd6b43be40d6c9405defc57d74`

This is a drift-sensitive snapshot. Refresh it from live GitHub before acting.

## Current issue

Issue #43 — **M1: implement typed Overview / migration summary and functional WPF Overview page**

Status: `open_current`

Current one-sentence task:

> Add a pure Application `OverviewComposer` and `OverviewPageViewModel` over the existing Games/Hardware/Readiness page view models, plus a first-position WPF Overview page, without new scanning code, scores, verdicts, or readiness blocker classification.

## Current PR

None yet.

## Required shape

```text
Games / Hardware / Readiness page view models (unchanged lifecycles)
        ↓
typed Application OverviewComposer (pure)
        ↓
framework-light OverviewPageViewModel
        ↓
functional WPF Overview page
```

## Non-negotiable current scope

- The complete live Issue #43 body is authoritative (31 criteria at creation).
- Overview never calls providers; scans only via existing `ScanAsync` and the shared coordinator.
- Attention = Core game highlights (Core order) then `unsupported` hardware capabilities. Readiness warnings are coverage only.
- No percentages, ratios, install-ready verdicts, or the phrase *Everything will work*.
- Navigation order: Overview, Games, Hardware, Windows Readiness; Overview selected at startup.
- Existing page behavior and CI assertions must not regress.

## Validation limits

- Interactive Narrator/high-contrast/scaling/mixed-DPI validation requires an interactive Windows desktop (OQ-007).
- The dev-lead agent cannot read GitHub Actions logs directly (OQ-009).
