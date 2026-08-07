# LinDoes Project Canonical Record Procedure

## Purpose

This Project preserves continuity for LinDoes, a private GitHub project intended to become a user-friendly, general-purpose Linux desktop/distribution. These canonical files record the stable product intent, current delivery state, accepted decisions, corrections, and working procedures that must survive across separate chats and coding tasks.

The canonical record set is maintained in the private repository under `docs/canonical/`. After a canonical change is merged, the version on the default branch is the durable canonical copy. Local working copies and uploaded ChatGPT Project Sources are mirrors, not independently authoritative forks.

The software repository remains the implementation source of truth. These canonical records are a continuity layer, not a replacement for the repository's `AGENTS.md`, assigned issue, ADRs, code, tests, or live GitHub state.

## Canonical files

| File | Purpose |
|---|---|
| `00_PROJECT_PROCEDURE.md` | Governs the structure, authority, classification, and maintenance of the Project records. |
| `01_CANONICAL_INDEX.md` | Navigation map and precedence notes for every canonical file. |
| `02_CURRENT_STATE.md` | Concise snapshot of the current live project state and immediate next work. |
| `03_DECISIONS_AND_CORRECTIONS.md` | Accepted decisions, rejected/superseded alternatives, and anti-regression corrections. |
| `04_CHANGE_LOG.csv` | Append-only log of material canonical-record changes. |
| `10_PROJECT_REQUIREMENTS_AND_INVARIANTS.md` | Durable product, architecture, semantic, privacy, and safety requirements. |
| `11_DELIVERY_HISTORY.csv` | Verified issue/PR delivery sequence and historical status. |
| `12_REVIEW_AND_ISSUE_WORKFLOW.md` | User-specific GitHub review, merge, issue-closing, and task-sequencing workflow. |
| `13_ACTIVE_TASK.md` | One short, drift-sensitive record for the current issue/PR, last-known live state, blockers, and next action. |
| `14_CUMULATIVE_REVIEW_HISTORY.md` | Accepted review findings and recurring failure patterns that later reviews must not lose or unnecessarily reopen. |
| `15_OPEN_QUESTIONS.md` | Genuine undecided matters so future chats do not promote proposals into decisions. |

Update this procedure and `01_CANONICAL_INDEX.md` whenever the record structure changes.

## Record schemas

### Markdown records

Use short sections with explicit status labels when a statement is not confirmed current:

- `confirmed_current`
- `confirmed_historical`
- `planned`
- `tentative`
- `tested`
- `superseded`
- `incorrect`

Decisions and corrections should include:

- stable identifier;
- status;
- decision or correction;
- rationale;
- superseded statement or alternative when applicable;
- source/evidence note.

### `04_CHANGE_LOG.csv`

Schema:

```csv
recorded_at,category,entity,change_type,previous_value,new_value,status,source,notes
```

### `11_DELIVERY_HISTORY.csv`

Schema:

```csv
status_checked_at,issue_number,pr_number,title,status,merged_at,merge_commit_sha,source,notes
```

All CSV files use UTF-8, one logical record per row, ISO dates/timestamps, and quoted fields when punctuation could make the value ambiguous.

## Authority and conflict resolution

Authority is domain-specific. Do not use one source category to overrule a different category of truth.

### Product intent and vision

1. The user's newest explicit decision or correction.
2. Accepted canonical Project decisions.
3. Merged repository vision, ADR, and design documents.
4. Verified previous Project conversations.
5. Model inference.

### Current repository state

1. Live connected GitHub state.
2. Current repository contents at the relevant branch/commit.
3. Exact-head CI and reviewed test evidence.
4. Canonical last-known repository state.
5. Verified previous Project conversations.
6. Model inference.

### Task requirements

1. The complete authoritative GitHub issue body.
2. The user's explicit task-specific correction, when it clearly changes the assigned scope.
3. The live PR description and acceptance matrix as implementation/evidence records; neither may silently weaken the issue.

The assigned issue controls what the task must deliver, including scope, acceptance criteria, non-goals, and required verification.

### Implementation policy

1. Current repository `AGENTS.md` and governance.
2. Accepted ADRs and merged design documents.
3. Current repository architecture, safety, security, privacy, and accessibility policy.
4. Applicable cumulative accepted review findings.
5. Canonical summaries.
6. Model inference.

The assigned issue controls task scope and acceptance criteria, but it does not silently override repository governance or accepted architecture. If they conflict, stop and report the conflict.

### External facts

1. Current primary/official sources.
2. Accepted repository research and ADRs, when still current.
3. Clearly attributed secondary sources.
4. Model memory or inference.

Additional rules:

- If the assigned issue conflicts with current repository policy or an accepted ADR, stop and report the conflict.
- Previous Project chats are authoritative for established product intent, accepted decisions, sequencing, and user workflow only when they do not conflict with newer explicit instructions or current repository governance.
- Live GitHub is always authoritative for time-sensitive facts such as current code, branches, SHAs, CI, changed files, merge state, issue state, and PR body.
- A last-known SHA or CI result in a canonical file is a snapshot, never permission to skip a live refresh when GitHub is available.
- Passing tests or a Codex completion claim cannot override an unmet issue acceptance criterion.
- Never silently combine incompatible values.
- Mark inference as inference. Do not promote it to a confirmed fact.

## ChatGPT continuity and Codex authority

Canonical Project files preserve continuity for the user and ChatGPT across Project chats. They are not a hidden implementation dependency for Codex.

Every Codex task must be self-contained through:

- repository `AGENTS.md`;
- the complete assigned GitHub issue;
- relevant ADRs, design documents, and repository documentation;
- direct explicit instructions supplied by the user.

Do not create a task whose correctness depends on Codex being able to read ChatGPT-only canonical files.

### Codex private-GitHub access failure

A Codex environment that cannot access a private repository, issue, PR, or CI run has an environment limitation. It is not evidence that the GitHub object does not exist.

If Codex cannot access private GitHub:

1. do not let it fabricate the issue, PR, branch, CI, or acceptance criteria;
2. supply the complete authoritative issue body and required direct instructions;
3. use a local checkout only after its content equivalence to the intended branch/commit has been externally established;
4. treat local commits and tests as local evidence only;
5. verify the live PR head/body and exact-head CI separately through authenticated GitHub access;
6. never present an internal PR tool or local SHA as a confirmed live GitHub update.

## Project-specific operating procedure

### Before any LinDoes-specific task

1. Read `01_CANONICAL_INDEX.md`.
2. Read `02_CURRENT_STATE.md`.
3. Read `13_ACTIVE_TASK.md`.
4. Read the relevant sections of `03_DECISIONS_AND_CORRECTIONS.md`, `10_PROJECT_REQUIREMENTS_AND_INVARIANTS.md`, `12_REVIEW_AND_ISSUE_WORKFLOW.md`, `14_CUMULATIVE_REVIEW_HISTORY.md`, and `15_OPEN_QUESTIONS.md`.
5. Verify drift-prone implementation facts against connected private GitHub.
6. For coding/review tasks, read the complete assigned issue and every repository document it requires.

### For a substantive feature task

Follow the repository's full protocol:

1. identify the issue number and exact title;
2. read the complete issue;
3. read every required repository document;
4. inspect the current relevant implementation;
5. enumerate every acceptance criterion;
6. map every criterion to implementation and verification;
7. implement the smallest correct change for the active milestone;
8. verify proportionately and maintain a complete PR acceptance matrix.

### For a corrective/review-fix task

Read the original issue, every unresolved/cumulative finding, the affected files, and exact-head evidence. Classify each finding as:

- will fix;
- already resolved;
- blocked;
- disagree with a technical reason.

Do not re-fix already-correct behavior or ignore older still-valid findings.

### For a PR review

Follow `12_REVIEW_AND_ISSUE_WORKFLOW.md`. Do not trust a PR description, Codex summary, passing tests, or claimed metadata update by itself.

### After the user merges

Verify the live merge first. The agent then:

1. records the issue number/title, PR number/title, final head, merge commit, and exact completion status;
2. moves the former active task into delivery/review history;
3. closes the completed issue with reason `completed`, if still open;
4. inspects the merged implementation, roadmap, backlog, and governing documents;
5. records new decisions, corrections, resolved blockers, and remaining limitations;
6. creates the next carefully scoped issue in the agreed sequence;
7. updates `02_CURRENT_STATE.md`, `11_DELIVERY_HISTORY.csv`, `13_ACTIVE_TASK.md`, `14_CUMULATIVE_REVIEW_HISTORY.md`, and `04_CHANGE_LOG.csv`;
8. updates `15_OPEN_QUESTIONS.md` when a decision was resolved or a new question was deliberately deferred;
9. keeps broad backlog items pending when only one vertical slice was delivered.

The user performs PR merges. Do not merge for the user unless the user explicitly changes this rule.

## Information maintenance rules

When confirmed Project information changes:

1. compare it with the current canonical record;
2. classify it as supplement, correction, replacement, plan, or historical fact;
3. preserve meaningful previous state;
4. update every affected current summary and specialized record;
5. add one or more change-log rows;
6. check the other canonical files for contradictions.

Do not create duplicate canonical files when an existing file fits. Do not delete useful history merely because it is old.

## Repository and local-file rules

- Files under `sources/` are synced, read-only references and must not be edited, renamed, moved, or deleted.
- The durable canonical records live at `docs/canonical/` in the private GitHub repository `CKORTE-Debug/LinDoes`.
- The default-branch version is authoritative after merge. A PR branch is a proposed canonical update until the user merges it.
- Local Project-root copies are editable working mirrors used to prepare complete replacements and repository changes.
- Uploaded ChatGPT Project Sources are read-only convenience snapshots. When they differ from the merged repository copies, use the merged repository copies and refresh or remove the stale uploads.
- Repository code, governance, and canonical records are maintained through GitHub review. Do not pretend this Project mirror is a repository clone.
- Never claim a repository, PR, issue, or canonical file was updated unless the write actually succeeded and was verified.

## Terminology and naming

- Project/repository name: `LinDoes`.
- Repository: `CKORTE-Debug/LinDoes`.
- Use exact canonical enum/status spellings recorded in `10_PROJECT_REQUIREMENTS_AND_INVARIANTS.md`.
- Distinguish a GitHub Issue from the PR that implements it. GitHub issues and PRs share one number sequence.
- Use `Windows readiness`, not language that implies the tool is making a safety or install-clearance decision.
- `Unknown` means insufficient evidence. It must never be rewritten as supported or unsupported.

## Source labels

Use these source labels when practical:

- `user_text`
- `user_uploaded_file`
- `project_chat`
- `live_github`
- `repository_document`
- `exact_head_ci`
- `verified_test`
- `official_source`
- `model_inference`

## Maintenance review

After several material changes, check:

- current state versus live GitHub;
- duplicate or contradictory current statements;
- superseded review targets still shown as current;
- stale branch/CI/SHA facts;
- index completeness;
- CSV parse validity;
- whether detailed history should be consolidated without losing decisions.
