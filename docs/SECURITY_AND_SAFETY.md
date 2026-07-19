# Security and Safety Policy

## Principle

A migration tool that damages the machine it is evaluating has failed.

## M1 guarantee

The M1 application is read-only.

It must not:
- repartition disks;
- format filesystems;
- write EFI variables;
- alter boot order;
- disable encryption;
- change Windows power settings;
- install drivers;
- flash firmware.

## Future destructive operations

Before any Tier C feature is merged, the project must have:

1. virtual-disk test fixtures;
2. VM integration tests;
3. failure-interruption scenarios;
4. explicit rollback/recovery design;
5. human review;
6. clear user confirmation;
7. safe refusal for ambiguous layouts.

## Privacy

Hardware/game inventory is local data.

Default:
- no automatic uploads;
- no hidden telemetry;
- no collection of unrelated personal information.

External compatibility checks should use minimal identifiers and be documented.
