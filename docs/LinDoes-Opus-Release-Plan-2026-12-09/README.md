# LinDoes: Opus implementation and release plan

Date: 9 December 2026, Japan Standard Time. The current QA baseline is unchanged. This package adds execution guidance and a proposed full-release/post-MVP plan; it does not change repository implementation or accepted scope.

## Use it now

1. Start with **NEXT-PROMPT.md**. It is a self-contained assignment for the current Plasma-session failure in PR #65.
2. Use **TASK-CONTRACT.md** with the selected implementation card. It gives Opus freedom over local design while requiring a complete outcome and real verification.
3. Read **03-Opus-Execution-and-Full-Release-Plan.md** for the MVP, public stable and later Windows-lifecycle sequence.
4. Use **ROADMAP.csv** to select the next eligible task and **RELEASE-GATES.md** when qualifying a candidate.
5. The nine cards in **task-cards/** cover the immediate image and application work. Cards with multiple substeps should produce separate coherent changes when their boundaries differ.

These are ordinary Markdown files to paste or attach. They do not rely on automatic Copilot instruction discovery, a specific subscription, terminal access, hosted agents or legacy `.prompt.md` support. No configuration or skill has been installed.

## What is preserved

The accepted D-020 MVP already includes Windows assessment/profile, live report, separate-drive install, first boot, everyday apps, hardware/gaming choices, health/recovery, signed update channels and home backup. Public stable adds reliable qualification and maintenance. Later M5/M6/M7 cover alongside-Windows installation, boot/recovery and safe removal. Optional Windows productivity virtualization/Cloud PC remains a later accepted direction. Parking-lot ideas remain optional.

The existing technical QA, patch and tested reference code remain in the prior package; this one avoids duplicating them:

- [QA report](https://docs.google.com/document/d/1ja6mGRzpe4kA6tpbODp7_PBHMTRz9rhwrXO7leRdKU4/edit)
- [Coding guide](https://docs.google.com/document/d/1EIrWpzKZFT3-K1ghRMR13IivA5v8NxyrnW43AqBW9Ak/edit)
- [Prior code and evidence archive](https://drive.google.com/file/d/1XbZOcDrrFRjx9HCuSkOfyshr1eg78Th_/view)
- [Current canonical index](https://docs.google.com/document/d/1rLAh1N99QAQAcR5hpQvvjpDE0rQyc81mOpl0pLZwtqw/edit)

Live records and the actual repository/CI govern current state. Recheck them before using a dated card. Explicitly report inaccessible records and ask the coordinator to supply the current decision/context; do not claim a read or update that did not happen.

[Live execution and full-release plan](https://docs.google.com/document/d/1pxYEUMNBqLH9BCSTtEAyRh5YMADVfpl5PRk5z2bXfwc/edit)
