# Public stable release gates

This is a **proposed qualification checklist**, not a claim that any gate has passed. It complements the already accepted D-020 MVP and existing issue criteria. The release dossier must identify the immutable candidate, supported cohort and evidence owner. Use `verified`, `unverified`, `blocked` or `not applicable with rationale` per row; do not prefill passes from package presence or prior different-commit CI.

## Product journey

- [ ] Windows binary runs as a normal user on the supported Windows environment without an SDK/repo checkout.
- [ ] Hardware, important games and application alternatives have sourced outcomes or clear unresolved states.
- [ ] Per-app routing preserves native alternatives, Proton, suitable opt-in Bottles/Wine and Office-web choices with current evidence and explicit limits; optional VM/Cloud PC remains later.
- [ ] Migration profile is previewed, bounded, versioned, exported and imported; hostile inputs cannot trigger actions.
- [ ] Live media shows actual observations and functional tests without writing protected Windows volumes.
- [ ] Supported separate/empty-drive installation and resumable first boot complete.
- [ ] The accepted everyday/gaming choices, update channels and backup flow work together.
- [ ] Personal files/application data are actually restored into a clean test home.

## Supported environment and usability

- [ ] Architecture, firmware, disk layouts, graphics paths, encryption policy, reference machines and device capabilities are stated.
- [ ] Real login, ordinary app launch, Japanese/localized input and offline/reconnect behavior pass.
- [ ] Windows partitions appear read-only by default in the file manager in live and installed sessions; disposable-volume regression checks prove ordinary browsing does not write them.
- [ ] Audio, displays, Bluetooth, printing/scanning and suspend/resume pass where claimed.
- [ ] Keyboard, focus, screen reader, contrast and scaling have appropriate real-session evidence.
- [ ] User customizations survive updates; reset-to-defaults affects only its explained scope.
- [ ] Unknown/untested capability remains honest. Issue68 status promotion has physical evidence.

## Installation and recovery

- [ ] Target identity/eligibility is planned and revalidated before writes; ambiguous layouts refuse action.
- [ ] Disposable-disk fixtures prove unrelated disks/EFI/data preservation.
- [ ] Interrupted installation and failed first-boot operations have tested recovery/resume behavior.
- [ ] Healthy update, manual rollback and deliberate bad update exercise the exact image candidate.
- [ ] Missing/corrupt/full/unwritable health state, failed commands and interruption cannot create a recovery loop.
- [ ] Update/recovery authorities are coordinated and rejected candidates are not immediately reapplied.
- [ ] OS, app, firmware and personal-data recovery limitations are explained accurately.
- [ ] Required Tier C review is complete; real disks were not used as destructive test fixtures.

## Build and trust

- [ ] Source SHA, builder/base digest, package inventory/SBOM, toolchain versions, artifact checksums and test links are recorded.
- [ ] The tested digest is the promoted digest; rebuilding from moving inputs is treated as a new candidate.
- [ ] Installed clients enforce the intended image signer/identity policy.
- [ ] Unsigned and wrong-signer images are rejected through the actual registry path.
- [ ] Secure Boot and out-of-tree module signing are independently qualified where claimed.
- [ ] Production signing credentials are protected from untrusted PR execution; rotation/compromise response exists.
- [ ] CI-only accounts, autologin and privileged test helpers are absent from distributable images.

## Servicing and support

- [ ] Previous supported installations can upgrade through the supported registry/channel paths.
- [ ] Low space, network failure and interrupted staging are visible and recoverable.
- [ ] The release has clear version/build identity, changelog, known limitations and installation/recovery instructions.
- [ ] Local diagnostics have an allowlisted schema, redaction tests and a user review/export step.
- [ ] A bad-release response identifies how to stop promotion, quarantine a digest and help users recover.
- [ ] Upstream-base upgrade policy, supported overlap, security-report route and maintenance ownership are declared.
- [ ] Component rights, notices/source obligations, third-party redistributions and artwork/branding are reviewed.
- [ ] The final acceptance record identifies any remaining limits without presenting them as completed work.

## Later full-lifecycle release gates

These remain after the separate-drive MVP and must not disappear from the project plan.

- [ ] M5: supported alongside-Windows layouts, state discovery, reviewed plan, maintained backend, interruption/recovery, Windows boot/data preservation.
- [ ] M6: recovery media, read-only diagnosis, supported repair plans, narrow privileged operations and verified before/after recovery behavior.
- [ ] M7: removal preview, backup/recovery information, supported removal layouts, interruption recovery and proof that Windows remains usable.

The optional Windows productivity VM/Cloud PC path and parking-lot features have their own acceptance and support scope. They are not prerequisites invented for the first stable release.
