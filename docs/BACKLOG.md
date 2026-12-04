# Backlog

The backlog is prioritized by milestone, not excitement. Verification levels follow `docs/canonical/02_CURRENT_STATE.md`.

## Completed — Phase 0

- [x] Repository, foundation documents, ADR process, schemas, CI baseline, first inventory spike.

## M1 — code complete (D-015)

- [x] Hardware, system, readiness, BitLocker, Steam inventories; game catalog, ranking, report model; CLI.
- [x] WPF Overview, Games, Hardware, Windows Readiness pages; privacy-safe export.
- [ ] Interactive accessibility validation (OQ-007, owner checklist).
- [ ] Offline/error handling verification on a real machine.

## M2 — first slice delivered

- [x] `lindoes-live-probe` and Windows comparison.
- [ ] Owner live-USB run (checklist section L).

## Now — M4 OS image

- [x] M4.1 minimal base and KDE desktop image with Discover and Flathub.
- [x] M4.2 VM install, boot, health checks, update, manual and automatic rollback.
- [x] M4.3 full codecs (D-021).
- [x] M4.3 Japanese/CJK input, fonts, printing, Bluetooth, power profiles.
- [x] M4.3 identity, colour schemes, wallpapers, boot splash (content-verified only).
- [ ] M4.3 image trim without capability loss (Issue #62, PR #64).
- [ ] M4.3 VM visual baseline: boot, login screen, Plasma desktop (PR #65).
- [ ] M4.3 look part 3: angled corners, taskbar neon edge, login screen (after the baseline).
- [ ] M4.4 NVIDIA proprietary variant with Secure Boot-signed modules.
- [ ] M4.4 device matrix; gamepads; major peripheral brands.
- [ ] M4.5 gaming variant.
- [ ] M4.6 LinDoes live USB with "what works on this PC".
- [ ] M4.7 installer and first-boot wizard applying the migration profile; home backup.
- [ ] M4.8 Stable/Testing channels, signing, SBOM, releases.

## Next after M4.4 — M1.5

- [ ] Migration profile export.
- [ ] Windows app alternatives catalog (Windows Apps routes: native, Proton, Wine, web; D-022).

## Later

See `docs/ROADMAP.md`.

## Rule

New ideas go here or to the Roadmap Parking Lot before implementation. Adding an idea here does not make it active scope.
