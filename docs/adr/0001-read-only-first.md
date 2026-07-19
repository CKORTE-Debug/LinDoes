# ADR 0001: Build Read-Only Migration Intelligence Before System Mutation

Status: Accepted

## Context

The long-term vision includes installation, boot repair, partition handling, and Linux removal. These are high-risk capabilities.

The project first needs reliable models for hardware, games, Windows state, compatibility, and uncertainty.

## Decision

The first product milestone is a read-only Windows Migration & Compatibility Assistant.

No destructive or system-changing installation features will be implemented in M1.

## Consequences

Positive:
- useful standalone product appears earlier;
- lower risk;
- shared compatibility schemas can mature;
- easier testing;
- provides value even to users who do not install the distro.

Negative:
- the project will not produce an installable distro immediately;
- some users may perceive early progress as “just a scanner.”

## Alternatives considered

Starting with a custom distro image was rejected because it would create packaging and maintenance work before validating the project's unique differentiators.
