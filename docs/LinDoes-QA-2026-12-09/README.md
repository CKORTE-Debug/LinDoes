# LinDoes: QA, completion plan and coding package

Review date: 9 December 2026, Japan Standard Time.

Start with **01-QA-and-Completion-Plan.md** for the assessment and ordered completion stages. Use **02-Coding-Guide.md** for implementation tasks, exact code areas, acceptance tests and a ready-to-use next coding task. **03-Task-Plan.csv** provides 25 task rows with dependencies and exit evidence.

The strongest next step is to diagnose and pass PR #65's real Plasma-session gate, while preparing independent fixes for PR #64, recovery state, and the application defects. Keep Fedora bootc/KDE and the typed application architecture. The proposed completion target is the entire Windows assessment → live tryout → separate-drive install → first boot → daily use → update/recover/restore journey.

## Contents and verification

| Path | Purpose | Verification boundary |
|---|---|---|
| `01-QA-and-Completion-Plan.md` | Full review, strengths, findings, stages and finish criteria | Source, automated tests and exact-commit CI; physical/manual gaps labelled |
| `02-Coding-Guide.md` | Detailed coding order, examples and acceptance criteria | Proposed implementation; no claim of merged fixes |
| `03-Task-Plan.csv` | 25 ordered tasks and dependencies | Proposed plan, with existing issues identified |
| `patches/PR64-build-order.patch` | Concrete build composition fix | Applies cleanly to exact PR #64 head; Bash syntax passes; image/VM not run |
| `code/rollback/` | Conservative durable recovery-state templates | Inert-command behavioral tests; no real bootc/systemctl/reboot |
| `code/migration-profile/` | Bounded profile reader and pure review-plan builder | .NET 10 build, zero warnings/errors, 19 checks passed; no executor |
| `reproductions/application/` | Compiled synthetic reproducer against unmodified repository | Demonstrates publication, display-name, comparer and catalog-loading observations |
| `reproductions/rollback/` | Original rollback control-flow reproducer | Relocates paths, substitutes bootc/systemctl/sync, uses temporary directories |
| `appendices/` | Detailed specialist audits | Supporting source-level detail; main report resolves cross-area sequencing |
| `evidence/` | Test summaries, observed output, exact source and CI links | Distinguishes executed tests from proposed work |

The existing portable project suites passed **501 tests**, with zero failed or skipped. Windows-native/WPF runtime checks were not executed locally. The profile and rollback-template checks are separate from those 501 tests. The recovery templates pass 31 hermetic checks; see their README and captured output for the cases.

The source checkout and all PR heads were rechecked before completion. No tracked repository source was changed, no PR was merged, and no real installation, reboot or public release was performed. The code is a reviewable starting point; boot-critical integration still needs the exact installed bootc/greenboot versions and full VM evidence.

## Run the application reproduction

Use a disposable clone at main commit `401e24e12bfc13cd709c231b0e0d8f931d0f7213` and a .NET 10 SDK. From `reproductions/application`:

```sh
dotnet build RegressionHarness.csproj -c Release --disable-build-servers -m:1 -p:UseSharedCompilation=false -p:LinDoesRepository=/absolute/path/to/LinDoes
dotnet bin/Release/net10.0/RegressionHarness.dll
```

The names, IDs and path marker in the reproduction are synthetic. A path appearing in a result demonstrates incomplete filtering; it does not show that anyone's real data was disclosed. The comparer case is an intentional M2 scope limit that needs expansion before future per-device claims.

## Run the original rollback reproduction

From `reproductions/rollback`:

```sh
python3 reproduce-auto-rollback.py --repository /absolute/path/to/LinDoes --output original-rollback-reproduction.json
```

This harness does not invoke real boot-management commands. Do not directly execute the production-target scripts in `code/rollback/` on a host; use their documented inert-command test harness, then integrate through the project's disposable VM workflow.

## Continue from the live records

- [Current status and review index](https://docs.google.com/document/d/1rLAh1N99QAQAcR5hpQvvjpDE0rQyc81mOpl0pLZwtqw/edit)
- [Whole-project QA and completion plan](https://docs.google.com/document/d/1ja6mGRzpe4kA6tpbODp7_PBHMTRz9rhwrXO7leRdKU4/edit)
- [Step-by-step coding and verification guide](https://docs.google.com/document/d/1EIrWpzKZFT3-K1ghRMR13IivA5v8NxyrnW43AqBW9Ak/edit)

These live records carry project continuity; this archive preserves the dated evidence and proposed code from this review. Read the current records and recheck current source/PR heads before integrating a patch.
