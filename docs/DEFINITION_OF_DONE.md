# Definition of Done

## Repository-wide

A feature is done only when:

- acceptance criteria are met;
- relevant automated tests pass;
- error/unknown states are handled;
- documentation matches behavior;
- no unrelated regressions are known;
- no placeholder behavior is presented as complete;
- privacy/safety impact is reviewed;
- the code is reviewable and scoped.

## M1 — Migration & Compatibility Assistant

M1 is complete when a user on supported Windows versions can run the tool and receive a non-destructive report that:

### Hardware
- enumerates core system hardware;
- captures normalized identifiers for supported buses;
- distinguishes recognized from unknown devices;
- maps known devices to capability-level compatibility records;
- does not call unknown devices “supported.”

### Games
- finds Steam libraries when present;
- parses installed/owned-library data only through authorized/local mechanisms;
- reports compatibility with source/provenance;
- highlights known incompatibility among user-selected important games;
- highlights most-played games when reliable local/account data is available and user permits it;
- handles no-Steam and offline states gracefully.

### Windows readiness
- reports, without changing:
  - UEFI/legacy boot context;
  - Secure Boot state where detectable;
  - BitLocker state where detectable;
  - storage layout summary;
  - obvious coexistence blockers/warnings.

### Privacy
- performs scans locally by default;
- uploads nothing without explicit opt-in;
- clearly explains any external compatibility lookups;
- avoids exposing personal paths/usernames in exported reports where possible.

### Reliability
- has unit tests for normalization and matching;
- has fixtures for unknown/malformed devices;
- has fixtures for Steam library edge cases;
- has provider failure tests;
- has at least one clean Windows test run documented.

### UX
- clearly separates:
  - full;
  - partial;
  - alternative available;
  - experimental;
  - unknown;
  - unsupported.
- avoids implying that percentage support means important games are safe;
- surfaces blockers among important games prominently.

M1 does not include any system-changing action.
