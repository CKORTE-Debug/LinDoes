# Architecture Principles

## 1. Shared data model, multiple clients

Long-term components should share normalized schemas where practical:

- Windows migration scanner;
- Live USB scanner;
- Hardware Center;
- compatibility website/API.

Do not create separate incompatible hardware databases.

## 2. Provider boundaries

External sources should be adapters/providers behind stable internal interfaces.

Examples:
- hardware catalog provider;
- firmware provider;
- game compatibility provider;
- anti-cheat compatibility provider.

The core model must tolerate providers being unavailable.

## 3. Local-first scanning

Hardware inventory and local game discovery should happen locally.

External lookups should send the minimum identifier needed.

## 4. Provenance

Compatibility data should support:
- source;
- retrieval/verification date;
- confidence;
- identifier/version context.

## 5. Read-only first

Build trustworthy discovery before building mutation.

The project should understand:
- hardware;
- games;
- Windows state;
- Linux state

before attempting:
- partition changes;
- boot changes;
- driver installation;
- firmware changes.

## 6. Safety boundary

Destructive/boot-critical operations belong in isolated modules with explicit interfaces and dedicated test harnesses.

UI code must not directly manipulate disks or EFI state.

## 7. Replaceable implementation

Prefer simple interfaces that allow replacing a provider or OS base later without premature generalization.

Do not build a plugin framework until at least two real implementations require one.
