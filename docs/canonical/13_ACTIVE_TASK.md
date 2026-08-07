# LinDoes Active Task

Last live verification: 2026-08-07T21:30:56+09:00  
Repository: `CKORTE-Debug/LinDoes`  
Default branch: `main`  
Last-known `main`: `2eacdbb8396c6e5b227653a21bb5e61d47ec2786`

This is a drift-sensitive snapshot. Refresh it from live GitHub before acting.

## Current issue

Issue #37 — **M1: implement typed Hardware report pipeline and functional WPF Hardware compatibility page**

Live URL:

```text
https://github.com/CKORTE-Debug/LinDoes/issues/37
```

Status: `open_current`

Current one-sentence task:

> Extend the merged typed Application/Core/WPF architecture with a privacy-safe, deterministic Hardware report pipeline and functional virtualized WPF Hardware compatibility page, without adding placeholder pages, remediation, networking, or system mutation.

## Current PR

No Issue #37 implementation PR was found during the `2026-08-07T21:30:56+09:00` live check.

The only open PR was PR #5. It is stale, non-mergeable, and superseded; it is unrelated to the current task.

## Required shape

```text
existing Windows hardware inventory providers
        ↓
Core normalization + compatibility matching/presentation
        ↓
typed Application-layer Hardware report orchestration
        ↓
framework-light Hardware view model
        ↓
functional WPF Hardware compatibility page
```

## Non-negotiable current scope

- Preserve the complete live Issue #37 body as authoritative.
- Preserve the established Core/Application/WPF dependency direction.
- Expose exactly the working Games and Hardware pages after this slice.
- Do not expose fake Overview or Windows-readiness pages.
- Preserve the six hardware capability states exactly.
- Keep match state, capability status, provenance state, and scan/source failure separate.
- Unmatched devices remain no-match/unknown; never fabricate unsupported.
- Use privacy-safe normalized identifiers and provenance only.
- Reuse the established one-scan, previous-data, atomic-publication, safe-failure lifecycle.
- Preserve Games session-only importance, Core ranking/highlights, and CLI contracts.
- Use virtualization and native accessible controls.
- Keep the broad Compatibility Report UI backlog item pending.
- Map every acceptance criterion in the current live Issue #37 body in the eventual PR evidence matrix (38 at the last verified snapshot).

## Current blockers and validation limits

- Implementation has not started in a live PR.
- Real Narrator, high-contrast, scaling, mixed-DPI, and full keyboard validation require an interactive Windows desktop. Hosted CI must not be used as substitute evidence.
- Conservative/sparse hardware catalog coverage is expected and must remain truthful `unknown`/no-match rather than fake compatibility.

## Next action

Give Codex a self-contained Issue #37 task using:

- the complete Issue #37 body;
- current repository `AGENTS.md`;
- every Required Reading item listed by Issue #37;
- current `main`;
- direct instruction not to merge.

When a PR exists, apply the complete workflow in `12_REVIEW_AND_ISSUE_WORKFLOW.md` and reconcile `14_CUMULATIVE_REVIEW_HISTORY.md`.
