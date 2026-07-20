# ADR 0003: Game Compatibility Provider Architecture

Status: Accepted

## Context

Issue #21 asks M1 to define how LinDoes converts locally discovered Steam App IDs into trustworthy Linux/Proton compatibility knowledge without committing the core architecture to one external service. The active milestone is still the read-only Migration & Compatibility Assistant, so this decision defines source-neutral models and provider boundaries only; it does not add production networking or change the `--steam` JSON contract.

The merged Steam inventory from Issue #19 / PR #20 already reports only local, privacy-safe Steam facts: detected client state, path-free library indexes, drive-letter hints, and app manifest fields (`appId`, `name`, `sizeOnDiskBytes`, `contentPresent`). Game compatibility lookup should consume the local Steam App ID and must not require local paths, Steam credentials, usernames, library layout, unrelated hardware inventory, or playtime/account data.

The hardware compatibility catalog uses conservative capability-level statuses plus provenance. Game compatibility needs a separate model because game outcomes include Proton behavior, manual tweaks, multiplayer-only anti-cheat blockers, and contradictory community/vendor evidence that do not map cleanly onto hardware device capabilities.

## Source research

| Source category | Facts available | Steam App ID mapping | API/feed availability | Auth | Rate limits | Licensing/terms and redistribution | Caching restrictions | Freshness | Reliability/failure behavior | Privacy implications | Suitability |
|---|---|---|---|---|---|---|---|---|---|---|---|
| ProtonDB/community Proton compatibility | Community reports, aggregate tiers, Proton versions, notes/tweaks, timestamps, hardware/context in reports. | Steam App ID is the practical primary key used by community API examples and data dumps. | ProtonDB contribution page says public reports are available in data exports under ODbL; third-party APIs exist but are unofficial. | Unknown for official exports; third-party APIs generally no auth but are not authoritative. | Unknown for official exports; third-party services may impose undocumented limits. | Public report exports are stated to be under the Open Database License; exact current export access/caching policy should be verified before bundling. | Unknown beyond license obligations; treat as build-time or optional cached ingestion only after terms review. | Community reports can be recent but may lag game/Proton regressions and vary by hardware. | Good breadth, variable quality; provider failure should produce unavailable/unknown, not unsupported. | Live lookup should send only Steam App ID; do not send local inventory or paths. | Good candidate for optional provider or build-time ingestion after export/terms review; do not depend on unofficial APIs for core behavior. |
| Steam Deck / Steam Hardware compatibility metadata | Valve review badges: Verified, Playable, Unsupported, Unknown; detailed criteria include input, display, seamlessness, Proton/system support, anti-cheat. | Valve ratings are per Steam title/App ID in store/library surfaces. | Valve documents the review process and customer-visible badges, but no public unauthenticated compatibility API was found in primary docs. Partner details live in Steamworks partner tools. | Partner-only review details require Steamworks access; public storefront data access policy is not documented here. | Unknown. | Steam Subscriber/Steamworks/store terms require legal review before scraping or redistribution; do not assume store scraping is allowed. | Unknown; avoid bundled scraped data without explicit permission. | Valve states the program is ongoing and retests when new information appears. | High authority when available, but incomplete catalog and unavailable API make it unsuitable as mandatory core dependency. | Live lookup must send only App ID if a lawful public endpoint is later identified; never Steam credentials. | Optional/manual reference or future official-provider candidate; reject scraping as an M1 basis. |
| PCGamingWiki or equivalent structured/manual references | Manual pages can include Linux, Proton/Wine, engine, middleware, storefront IDs, fixes, launch options, and known issues. | PCGamingWiki redirect API supports Steam App ID to page mapping; backend access uses MediaWiki/Cargo APIs. | PCGamingWiki documents a redirect API and points to MediaWiki/Cargo APIs for article data. | Public wiki APIs generally no auth for reads, but exact usage policy should be verified. | Unknown in reviewed docs; MediaWiki installations commonly throttle abusive clients, so clients must cache respectfully if allowed. | Page/API content licensing and redistribution terms require verification before bundling derived data; do not assume all structured fields are redistributable. | Unknown; cache only with documented policy and attribution/license compliance. | Manual updates can be high quality for fixes but may be stale or incomplete. | Good for supplemental limitation/tweak evidence, less reliable as sole compatibility verdict. | Live lookup should send only App ID; avoid local titles/paths because App ID is enough. | Optional provider/manual research source; build-time ingestion only after license and caching policy review. |
| Anti-cheat compatibility data, e.g. Are We Anti-Cheat Yet | Game-level anti-cheat status such as supported, running, planned, broken, denied; anti-cheat product names; notes and update dates. | Public list is game-name oriented; Steam App ID coverage/mapping is uncertain and may need curated mapping. | Website has non-JavaScript pages and RSS; GitHub project is open source. No stable public machine API was identified in primary project docs. | No auth for public pages/repo. | Unknown. | GitHub project is MIT licensed; verify whether site data/content is fully covered before bundling. | Unknown. | Useful for multiplayer blockers; can be stale and crowd-sourced. | Failure must not hide single-player compatibility; anti-cheat blockers should be mode-specific evidence. | App ID-only lookup may require local curated App ID mapping; do not send installed paths or credentials. | Optional anti-cheat provider or curated offline input after data-license and mapping review; not a broad compatibility source. |
| Curated project-owned offline compatibility data | Project-reviewed App ID records, normalized status, known blockers, provenance to original sources, verification dates, confidence. | Steam App ID can be mandatory key. | Version-controlled JSON/schema; no network required. | None. | None at runtime. | LinDoes controls schema; individual facts still need source licenses/attribution respected. | Not applicable at runtime. | Freshness depends on maintainer process and last-verified dates. | Deterministic and offline; limited breadth. | Best privacy: no external request. | Best bundled baseline for M1 once records exist; unknown by default when no record exists. |

Primary references reviewed include Valve's Steam Hardware compatibility documentation and Steam Deck user-facing compatibility page, ProtonDB's contribution/export statement, PCGamingWiki's redirect API repository/API page, and Are We Anti-Cheat Yet's site/repository.

## Decision

Create a source-neutral game compatibility boundary with these core types:

- `GameCompatibilityRequest`: contains only `SteamAppId` for M1.
- `IGameCompatibilityProvider`: a small replaceable interface with a provider name and `GetCompatibility(request)` result.
- `GameCompatibilityEvidence`: preserves normalized status, raw source-specific status/evidence, summary, provenance, confidence, and freshness.
- `GameCompatibilityProviderResult`: distinguishes provider availability from absence of evidence.
- `GameCompatibilityResult`: combined status plus all retained evidence and unavailable provider names.

The normalized game statuses are:

- `BroadlyCompatible`: credible evidence indicates the title broadly works on Linux/Proton without important caveats.
- `CompatibleWithLimitations`: credible evidence indicates the title works with limitations, manual tweaks, launcher/controller/performance caveats, or mode restrictions that are not hard blockers.
- `Unknown`: no usable evidence or insufficient evidence. Unknown must never silently become unsupported/incompatible.
- `Incompatible`: credible evidence indicates the game is blocked or nonfunctional for the relevant Linux/Proton use case.
- `MultiplayerBlocked`: anti-cheat or online-service evidence indicates multiplayer/online modes are blocked while other modes may still work.
- `ConflictingEvidence`: credible source evidence disagrees in a way that cannot be honestly collapsed into a single optimistic or pessimistic claim.

This model intentionally does not reuse hardware statuses automatically. Hardware compatibility remains capability/device oriented; game compatibility is title/mode/evidence oriented.

## Multi-provider semantics

Combination is deterministic and conservative:

1. No provider data -> `Unknown`.
2. Unknown App ID -> `Unknown` unless a provider returns specific evidence.
3. One source has data and another has no data -> use the source's normalized status and retain available evidence.
4. Provider unavailable -> record provider unavailability; combine remaining valid provider evidence.
5. All providers unavailable -> `Unknown` with unavailable-provider metadata.
6. Sources agree -> return the agreed non-unknown status.
7. Positive plus `MultiplayerBlocked` -> `ConflictingEvidence`, preserving both broadly playable and multiplayer-blocker evidence.
8. Strong blocker (`Incompatible` or `MultiplayerBlocked`) plus weak positive evidence -> `ConflictingEvidence`, not optimistic success.
9. Other disagreements -> `ConflictingEvidence`.
10. Evidence and unavailable provider names are ordered by stable ordinal provider/source/identifier keys so output does not depend on provider execution order.

## Privacy and offline behavior

The local `--steam` inventory remains useful without compatibility providers. It continues to report Steam inventory only and does not include compatibility results in this issue.

Future external providers must receive only the minimum identifier needed, expected to be Steam App ID for M1. Providers must not receive Windows usernames, Steam/library/game paths, library layout, unrelated hardware inventory, Steam credentials, authentication cookies, or API keys derived from a user's account.

No production networking is introduced by this ADR. Source-specific HTTP clients, API keys, background syncing, telemetry, or automatic uploads require later explicit issues and documentation of consent, caching, terms, and failure behavior.

## Consequences

Positive:
- Core compatibility logic is not coupled to ProtonDB, Steam, PCGamingWiki, or an anti-cheat project.
- Unknown, unavailable, blocked, mode-specific, and conflicting states are represented honestly.
- Synthetic-provider tests lock down deterministic combiner behavior before live providers exist.
- The design supports offline bundled data first and optional providers later.

Negative:
- This PR does not deliver production game compatibility lookup.
- Source-specific legal/terms questions remain explicit unknowns until implementation issues verify them.
- A later issue must define any JSON schema/API contract for bundled game compatibility records before adding real data.

## Out of scope for this ADR

- Live compatibility-provider networking.
- Source-specific ProtonDB, Steam, PCGamingWiki, or anti-cheat clients.
- API keys or authenticated Steam/Steamworks access.
- Changes to `--steam` JSON output.
- Game ranking, report UI, export workflows, or production compatibility results.
