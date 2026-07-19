# Product Vision

## Problem

Many people interested in Linux do not know, before migrating:

- whether their important hardware will retain full functionality;
- whether their most-played games will work;
- what Linux alternatives exist for proprietary vendor software;
- whether dual boot will damage or complicate Windows;
- how they would recover from boot problems;
- how they would remove Linux later.

Linux distributions often expose technical mechanisms but not a coherent migration and lifecycle experience.

## Vision

Create a general-purpose Linux desktop that feels approachable to a Windows power user while retaining Linux's openness, transparency, control, and modularity.

The system should treat the PC as a whole:

- OS coexistence;
- hardware capabilities;
- gaming compatibility;
- workstation use;
- media;
- development;
- recovery;
- updates;
- eventual removal.

## Product pillars

### 1. General-purpose first

Gaming, workstation, media, development, emulation, streaming, and daily desktop use are equal workloads.

### 2. Windows coexistence first-class

The project should support the user's choice to:
- keep Windows;
- dual boot;
- use separate drives;
- migrate gradually;
- remove Linux later.

### 3. Hardware Center

A dedicated experience for:
- device detection;
- capability-level support reporting;
- optional enhanced-support packages;
- drivers/kernel integration;
- firmware;
- vendor/community control software;
- updates.

The base OS should not install every optional hardware tool.

### 4. Migration intelligence

Before installation, users should be able to answer:
- Will my hardware work?
- Which features will I lose?
- Are Linux alternatives available?
- Will my important games work?
- Are any of my most-played games blockers?
- Is this PC ready for safe coexistence with Windows?

### 5. Lifecycle support

The long-term product includes:
- easy installation;
- safe dual boot;
- graphical boot settings;
- boot repair;
- automatic rollback;
- recovery media;
- guided Linux removal.

### 6. Honest compatibility

A headset producing stereo audio is not automatically “fully supported” if its vendor spatial audio, battery reporting, firmware update, or control functions are unavailable.

The UI must show capability-level detail.

## Design principle

**Complexity should be available, not required.**

A beginner sees:
- Install
- Repair
- Hardware Support
- Boot Settings

An expert can inspect:
- exact device IDs;
- driver/provider;
- EFI state;
- logs;
- raw compatibility evidence.

## Non-goals for early milestones

Do not initially:
- create a new kernel;
- write custom hardware drivers unnecessarily;
- fork major desktop environments;
- implement destructive partition management;
- build a complete app store;
- replace Steam/Proton compatibility ecosystems;
- support every hardware vendor at launch.

Integrate existing Linux projects first.
