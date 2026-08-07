# LinDoes Canonical Index

Last materially updated: 2026-08-07

## Authority summary

The assigned issue controls what a task must deliver. Current repository `AGENTS.md`, accepted ADRs/designs, and repository architecture/safety/security policy control how work may be implemented. Current `main` and live GitHub control repository and delivery state. The merged canonical set at `docs/canonical/` preserves product decisions, corrections, cumulative review knowledge, and the user-specific workflow.

Local copies and uploaded Project Sources are mirrors. If a mirror conflicts with the merged GitHub copy, use the merged copy and refresh the mirror. See `00_PROJECT_PROCEDURE.md` for the complete domain-specific precedence rules.

## Records

| Filename | Purpose | Information type | Time scope | Last materially updated | Authority / precedence note |
|---|---|---|---|---|---|
| `00_PROJECT_PROCEDURE.md` | Defines canonical structure and maintenance procedure. | Procedure, schemas, classification, conflict resolution | Current | 2026-08-07 | Governs these Project records; repository `AGENTS.md` governs repository work. |
| `01_CANONICAL_INDEX.md` | Directs future chats to the correct record. | Navigation and authority map | Current | 2026-08-07 | Read first for Project-specific work. |
| `02_CURRENT_STATE.md` | Summarizes the live LinDoes state and next work. | Current goals, status, priorities, open problems | Current | 2026-08-07 | Must be refreshed from live GitHub when drift is plausible. |
| `03_DECISIONS_AND_CORRECTIONS.md` | Preserves accepted decisions and prevents old mistakes from returning. | Decisions, rejected alternatives, corrections | Current and historical | 2026-08-07 | New explicit user corrections and accepted repository ADRs supersede older entries. |
| `04_CHANGE_LOG.csv` | Tracks material canonical-record updates. | Structured change history | Historical | 2026-08-07 | Append-only except to correct a transcription error. |
| `10_PROJECT_REQUIREMENTS_AND_INVARIANTS.md` | Collects stable LinDoes product and technical invariants. | Product, architecture, semantics, privacy, safety | Current | 2026-08-07 | Summary only; current repository docs/ADRs and assigned issue remain higher authority. |
| `11_DELIVERY_HISTORY.csv` | Records the verified issue/PR sequence and superseded work. | Deliveries, merges, historical status | Historical and current | 2026-08-07 | Merge dates/SHAs were verified from live GitHub. Recheck open rows. |
| `12_REVIEW_AND_ISSUE_WORKFLOW.md` | Defines how PRs are reviewed and how work advances after merge. | User preference, review protocol, lifecycle | Current | 2026-08-07 | Follow unless the user explicitly changes the workflow. |
| `13_ACTIVE_TASK.md` | Isolates the one current issue/PR and its drift-sensitive last-known state. | Active issue, PR, branch/head, blockers, next action | Current | 2026-08-07 | Refresh from live GitHub before acting; never treat the recorded SHA as permanently current. |
| `14_CUMULATIVE_REVIEW_HISTORY.md` | Preserves accepted review outcomes and recurring defects. | Review findings, resolution state, anti-regression evidence | Current and historical | 2026-08-07 | Use after the assigned issue; do not reopen accepted fixes without regression evidence. |
| `15_OPEN_QUESTIONS.md` | Records genuinely undecided matters. | Open decisions, tentative proposals, deferred designs | Current | 2026-08-07 | An open question is not implementation authorization or a confirmed decision. |

## Common lookup paths

- Current task or “what is next”: `13_ACTIVE_TASK.md`, then `02_CURRENT_STATE.md`
- Product scope, statuses, architecture, privacy, safety: `10_PROJECT_REQUIREMENTS_AND_INVARIANTS.md`
- Prior decisions or a likely recurring mistake: `03_DECISIONS_AND_CORRECTIONS.md`
- PR review or post-merge actions: `12_REVIEW_AND_ISSUE_WORKFLOW.md`
- Accepted cumulative findings: `14_CUMULATIVE_REVIEW_HISTORY.md`
- Genuinely unresolved decisions: `15_OPEN_QUESTIONS.md`
- Which issues/PRs delivered what: `11_DELIVERY_HISTORY.csv`
- How to update records: `00_PROJECT_PROCEDURE.md`
