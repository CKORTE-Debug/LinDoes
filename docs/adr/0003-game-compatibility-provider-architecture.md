# ADR 0003: Game Compatibility Provider Architecture

Status: Accepted

Review/access date for source research: 2026-07-20.

## Context

Issue #21 asks M1 to define how LinDoes converts locally discovered Steam App IDs into trustworthy Linux/Proton compatibility knowledge without committing the core architecture to one external service. The active milestone is still the read-only Migration & Compatibility Assistant, so this decision defines source-neutral models and provider boundaries only; it does not add production networking or change the `--steam` JSON contract.

The merged Steam inventory from Issue #19 / PR #20 already reports only local, privacy-safe Steam facts: detected client state, path-free library indexes, drive-letter hints, and app manifest fields (`appId`, `name`, `sizeOnDiskBytes`, `contentPresent`). Game compatibility lookup should consume the local Steam App ID and must not require local paths, Steam credentials, usernames, library layout, unrelated hardware inventory, or playtime/account data.

The hardware compatibility catalog uses conservative capability-level statuses plus provenance. Game compatibility needs a separate model because game outcomes include Proton behavior, manual tweaks, multiplayer-only anti-cheat blockers, and contradictory community/vendor evidence that do not map cleanly onto hardware device capabilities.

## Source research

| Source category | Facts available | Steam App ID mapping | API/feed availability | Auth | Rate limits | Licensing/terms and redistribution | Caching restrictions | Freshness | Reliability/failure behavior | Privacy implications | Suitability |
|---|---|---|---|---|---|---|---|---|---|---|---|
| ProtonDB/community Proton compatibility | Community reports, aggregate tiers, Proton versions, notes/tweaks, timestamps, hardware/context in reports. | Steam App ID is the practical title key used by ProtonDB pages and report export records. | ProtonDB's current dashboard says reports are available under an ODbL license in monthly exports; the reviewed primary material does not define a stable public live API contract. | No auth requirement was found for public monthly export statements; live API auth is not applicable because no official live API contract is accepted here. | No official live API rate limit was found in reviewed primary material; do not use unofficial endpoints as a contract. | Monthly report exports are represented by ProtonDB as ODbL. Redistribution/bundling must comply with ODbL attribution/share-alike/database obligations and should be reviewed before shipping derived bundled data. | Not documented beyond ODbL/license obligations in reviewed material; no runtime cache/downloader should be implemented until policy is verified. | Monthly export cadence implies export-level freshness; individual reports may lag game/Proton regressions and vary by hardware. | Good breadth, variable quality; provider failure should produce provider warnings/unknown, not unsupported. | Live or ingestion requests should send/use only Steam App ID and export records; do not send local inventory or paths. | Good candidate for later build/release-time ingestion after license review; optional local cache only if policy is verified; no M1 live lookup. |
| Steam Deck / Steam Hardware compatibility metadata | Valve review badges: Verified, Playable, Unsupported, Unknown; detailed criteria include input, performance, seamlessness, Proton/system support, device-specific display requirements, and developer-visible review details. | Valve ratings are per Steam title/App ID in store/library surfaces. | Valve documents the review process and customer-visible badges, but no public unauthenticated compatibility API was found in primary docs. Detailed results are available through Steamworks partner tools. | Partner-only review details require Steamworks partner access; public storefront/library access policy for automated extraction is not documented here. | Unknown for public automated access. | Steam/Steamworks/store terms require legal review before scraping or redistribution; do not assume store scraping or bundling is allowed. | Unknown; no cache or bundled scraped data until explicit permission/API terms exist. | Valve says retesting can occur when new information, builds, internal QA, or user data warrant it. | High authority when available, but incomplete public API access makes it unsuitable as a mandatory core dependency. | A lawful future provider must send only App ID and no Steam credentials or account cookies. | Manual reference/future official-provider candidate only; do not use automated scraping in M1. |
| PCGamingWiki structured/manual references | Manual pages can include Linux, Proton/Wine, engine, middleware, storefront IDs, fixes, launch options, and known issues. | Official custom redirect API accepts registered Steam App IDs and redirects to the relevant page; article data can then be queried through MediaWiki APIs. | Official API page documents Redirect API and MediaWiki API usage; the page notes it may not reflect all endpoints/functionality. | No auth requirement for public reads was identified, but a proper custom User-Agent with contact information is expected. | Current documented rate limit is 30 requests/minute; excess returns HTTP 429 and temporarily blocks the IP for 60 seconds. Generic User-Agent or excessive traffic may produce HTTP 403/bans. | Page content is under Creative Commons Attribution-NonCommercial-ShareAlike unless otherwise noted; redistribution/bundling must honor that license and non-commercial/share-alike constraints. | The API page encourages clients to index/cache what they can for a while, but exact long-term cache and redistribution policy must still respect content license and attribution. | Manual updates can be high quality for fixes but may be stale or incomplete; page revision timestamps can support freshness metadata. | Useful for supplemental limitation/tweak evidence, less reliable as sole compatibility verdict. | Live lookup should send only App ID with a proper LinDoes User-Agent; avoid local titles/paths because App ID is enough. | Optional future live provider with strict rate limiting and User-Agent; no bundled data until license compatibility is confirmed. |
| Anti-cheat compatibility data, e.g. Are We Anti-Cheat Yet | Game-level anti-cheat status such as supported, running, planned, broken, denied; anti-cheat product names; notes, source links, and update dates. | Public list is game-name oriented; Steam App ID coverage/mapping is uncertain and may require a curated mapping. | Website has non-JavaScript pages and RSS; repository documents that the maintained list lives in `games.json`. No stable public API contract was identified in primary docs. | No auth for public site/repo reads. | Unknown. | Repository/software is MIT licensed, but that does not automatically settle rights for the compiled game-status dataset, third-party source links, logos, or other content; data redistribution rights must be verified separately. | Unknown; no caching/bundling until data/content rights and update expectations are verified. | Useful for multiplayer/anti-cheat blockers; can be stale and crowd-sourced. | Failure must not hide single-player/general compatibility; anti-cheat blockers are mode/aspect-specific evidence. | App ID-only lookup may need a local curated App ID mapping; do not send installed paths or credentials. | Manual reference or future curated offline input after rights and mapping review; no automatic bundled dataset in M1. |
| Curated project-owned offline compatibility data | Project-reviewed App ID records, normalized status, known blockers, provenance to original sources, retrieval dates, evidence last-updated/last-verified dates, confidence, dataset/build versions. | Steam App ID should be mandatory key. | Version-controlled JSON/schema in a later issue; no network required. | None. | None at runtime. | LinDoes controls schema, but each imported fact still needs source licenses/attribution respected. | Not applicable at runtime. | Freshness depends on maintainer process and recorded dataset version/last-verified timestamps. | Deterministic and offline; limited breadth; unknown by default when no record exists. | Best privacy: no external request. | Preferred M1 baseline once records/schema exist; bundled offline dataset is suitable only for facts with verified redistribution rights. |

## Cache/dataset strategy

| Source category | Intended M1 usage | Caching allowed? | Redistribution/bundling allowed? | Freshness metadata | Invalidation/update strategy | Behavior when stale | Behavior when unavailable |
|---|---|---|---|---|---|---|---|
| ProtonDB | Research/design only in this PR; later build/release-time ingestion candidate from monthly exports after ODbL review. | Unknown for runtime caching; do not implement cache until verified. | Potentially allowed under ODbL for exports, but must complete license compliance review before bundling derived records. | Export month/version, retrieval timestamp, report timestamp when present. | Update only through explicit release/build ingestion with recorded dataset version. | Retain evidence, mark `game_compat.stale_cached_data`, and lower/flag confidence according to later policy. | Provider outcome `provider_unavailable` if an optional provider exists; bundled stale data remains evidence with stale warning. |
| Steam Hardware compatibility | Manual reference/future official provider only. | Unknown; no cache. | Unknown; no bundling/scraped data. | If a future lawful API exists: retrieval timestamp and Valve review/update timestamp if provided. | Do not ingest until official access/terms are documented. | Treat cached records as stale warning if future terms allow cache; otherwise do not retain. | Provider outcome `provider_unavailable`; do not infer unsupported. |
| PCGamingWiki | Future optional live provider only if rate limiting/User-Agent/license requirements are implemented; no networking in this PR. | Short-term client-side caching is encouraged by API etiquette, but implementation must still respect license/attribution. | CC BY-NC-SA makes bundled redistribution legally constraining; do not bundle until license compatibility is accepted. | Retrieval timestamp, page revision timestamp, source URL/page title. | Honor 30 requests/minute; cache by App ID/page revision; invalidate on age/revision mismatch in a later design. | Retain with stale warning if allowed by cache policy; otherwise treat as unavailable/unknown. | Use typed outcomes: `rate_limited` for HTTP 429, `provider_unavailable` for connection/403 access failures, `malformed_response` for parse/schema failures. |
| Are We Anti-Cheat Yet | Manual reference only; future curated anti-cheat evidence possible after rights and App ID mapping review. | Unknown; no cache. | Unknown for dataset/content despite MIT software license; no bundling until verified. | Source URL, recorded update date from list/source link, retrieval timestamp, curated mapping dataset version if used. | Manual review or curated import only; record source links and verification dates. | Retain blocker evidence with stale warning rather than dropping it, but do not upgrade unknown to incompatible solely from stale data. | Provider outcome `provider_unavailable`; general game compatibility remains independent. |
| Curated LinDoes offline data | Preferred future M1 bundled baseline once a schema and verified records are added. | Yes, because it is the bundled dataset. | Yes for project-authored records and externally sourced facts only after license compliance is verified. | Dataset version/build ID, record verification date, source last-updated date where known, source URL. | Update through normal repository releases; records expire or warn based on age thresholds in a later implementation issue. | Retain evidence, emit `game_compat.stale_cached_data`, and keep provenance visible. | If absent/unreadable, provider outcome `provider_unavailable`; if App ID absent, `success_no_evidence`. |

Conservative rule: where rights, caching, or redistribution policies remain unverified, LinDoes must not bundle, redistribute, or cache that source's data until a later implementation issue documents permission and compliance.

## Decision

Create a source-neutral game compatibility boundary with these core types:

- `GameCompatibilityRequest`: contains only `SteamAppId` for M1.
- `IGameCompatibilityProvider`: a small replaceable interface with a provider name and `GetCompatibility(request)` result.
- `GameCompatibilityEvidence`: preserves normalized status, evidence scope, raw source-specific status/evidence, summary, provenance, and stale-cache state.
- `GameCompatibilityProvenance`: preserves provider identifier, underlying source/dataset identifier, stable source reference/URL when available, LinDoes retrieval timestamp when available, source evidence last-updated/last-verified timestamp when available, bundled dataset/build version when applicable, confidence, and matched identifier. Retrieval time and source verification/update time are distinct fields because “LinDoes retrieved this on X” is not the same claim as “the underlying evidence was verified on Y.” Unknown timestamps or versions remain null rather than fabricated.
- `GameCompatibilityProviderResult`: uses a typed provider outcome instead of a boolean/free-text reason and retains optional human-readable detail separately. A combined result accepts at most one provider result per provider identifier; duplicate provider identifiers are rejected instead of tie-broken because the intended architecture is one deterministic answer per configured provider per App ID.
- `GameCompatibilityResult`: combined status plus all retained evidence, provider outcomes, and canonical warning identifiers.

The normalized game statuses are:

- `BroadlyCompatible`: credible general evidence indicates the title broadly works on Linux/Proton without important caveats.
- `CompatibleWithLimitations`: credible evidence indicates the title works with limitations, manual tweaks, launcher/controller/performance caveats, or mode restrictions, including when general compatibility coexists with a multiplayer/anti-cheat blocker.
- `Unknown`: no usable evidence or insufficient evidence. Unknown must never silently become unsupported/incompatible.
- `Incompatible`: credible general evidence indicates the game is blocked or nonfunctional for the relevant Linux/Proton use case.
- `MultiplayerBlocked`: scoped evidence that anti-cheat or online-service behavior blocks multiplayer/online modes while other modes may still work.
- `ConflictingEvidence`: credible source evidence disagrees about the same relevant compatibility question/scope and cannot be honestly collapsed into a single optimistic or pessimistic claim.

Evidence scopes are deliberately small and source-neutral: `General`, `SinglePlayer`, `Multiplayer`, and `AntiCheat`. They exist only to avoid treating orthogonal facts as contradictions; this is not a generalized capability framework.

This model intentionally does not reuse hardware statuses automatically. Hardware compatibility remains capability/device oriented; game compatibility is title/mode/evidence oriented.

## Provider outcome and warning semantics

Provider outcomes are machine-readable:

- `SuccessWithEvidence`: provider successfully returned one or more evidence records.
- `SuccessNoEvidence`: provider successfully answered but has no record for the App ID or insufficient evidence to produce a record.
- `ProviderUnavailable`: provider could not be reached/accessed, or a bundled provider/dataset could not be read.
- `MalformedResponse`: provider response or bundled record was present but invalid or unparseable.
- `RateLimited`: provider refused service due to rate limiting, such as HTTP 429.

Canonical warning concepts/identifiers:

- `game_compat.provider_unavailable`: a provider technically failed or could not be reached/read.
- `game_compat.provider_malformed_response`: a provider returned malformed/unusable data.
- `game_compat.provider_rate_limited`: a provider rate limit prevented lookup.
- `game_compat.app_unknown_to_provider`: provider successfully returned no evidence for the App ID.
- `game_compat.conflicting_evidence`: evidence conflicts within the same relevant scope/question.
- `game_compat.stale_cached_data`: retained cached/bundled evidence is older than the provider or dataset freshness policy.
- `game_compat.all_providers_unavailable`: every configured provider failed technically. Technical failure outcomes are `ProviderUnavailable`, `MalformedResponse`, and `RateLimited`; this warning is not emitted when any provider returns `SuccessWithEvidence` or `SuccessNoEvidence`.

Neutral unknown compatibility is separate from technical provider failure. A provider successfully saying “no record for App ID 123” is `SuccessNoEvidence` plus `game_compat.app_unknown_to_provider`; it is not `ProviderUnavailable`. If all providers successfully return no evidence, the combined status is `Unknown` without technical failure warnings. If all providers are technically unavailable, the combined status is also `Unknown`, but with `game_compat.all_providers_unavailable` and provider failure outcomes.

## Multi-provider semantics

Combination is deterministic and conservative:

1. No provider data -> `Unknown`.
2. Unknown App ID -> `Unknown` unless a provider returns specific evidence.
3. One source has evidence and another returns `SuccessNoEvidence` -> use the evidence source's normalized status and retain the app-unknown provider outcome/warning.
4. Provider unavailable, malformed, or rate-limited -> record the typed provider outcome/warning; combine remaining valid provider evidence.
5. All providers successfully return no evidence -> `Unknown` with app-unknown warning, not a technical failure warning.
6. All providers are technically unavailable -> `Unknown` with all-providers-unavailable warning.
7. Sources agree within the same scope -> return the agreed non-unknown status.
8. Credible general compatibility or general `CompatibleWithLimitations` plus scoped `MultiplayerBlocked`/`AntiCheat` blocker -> `CompatibleWithLimitations`, retaining the blocker evidence and provenance; it is not inherently conflicting or generally incompatible.
9. Same-scope high-confidence `Incompatible` evidence plus only low-confidence positive evidence (`BroadlyCompatible` or `CompatibleWithLimitations`) -> normalized `Incompatible`, retaining all evidence/provenance and emitting `game_compat.conflicting_evidence`. Low-confidence positive community evidence must not override a high-confidence blocker.
10. Same-scope positive multiplayer evidence (`BroadlyCompatible` or `CompatibleWithLimitations`) plus same-scope `MultiplayerBlocked` evidence is contradictory and resolves to `ConflictingEvidence` unless a future explicitly documented confidence rule resolves that exact contradiction. The accepted cross-scope rule still applies when general compatibility and multiplayer blocker evidence describe different scopes.
11. Any unresolved same-scope conflict in any scope makes the overall result `ConflictingEvidence`, even if another scope is locally resolved by the high-confidence-blocker/low-confidence-positive rule.
12. Cross-scope status differences are not automatically conflicts. Conflict arises from contradictory evidence about the same scope/relevant question, not from orthogonal facts. General incompatibility may still determine overall incompatibility unless credible same-scope general evidence conflicts with it.
13. Provider results must contain at most one result per provider identifier for a given App ID. Duplicate provider identifiers are invalid input and must be rejected to keep provider outcome ordering deterministic without a registry or plugin framework.
14. Evidence, provider outcomes, and warnings are ordered by stable ordinal keys so output does not depend on provider execution order, including when records share provider/source/matched-ID/scope/raw-status fields.


## App-ID batching policy

The current core request remains one Steam App ID. Future provider adapters may batch App IDs internally only where the provider's documented contract supports batching. Batches may contain only the minimum required identifiers, normally Steam App IDs. Batching must never reveal local paths, Windows usernames, Steam library indexes/layout, unrelated hardware inventory, Steam credentials, account cookies, API keys derived from a user's account, or the user's full local inventory structure. Batched responses must map independently and deterministically back to individual App IDs so one title's result cannot affect another title's result. Where a provider does not document batching, implementations must use individual lookup or build/release-time dataset ingestion as applicable. No batching implementation or network client is introduced by this ADR.

## Privacy and offline behavior

The local `--steam` inventory remains useful without compatibility providers. It continues to report Steam inventory only and does not include compatibility results in this issue.

Future external providers must receive only the minimum identifier needed, expected to be Steam App ID for M1. Providers must not receive Windows usernames, Steam/library/game paths, library layout, unrelated hardware inventory, Steam credentials, authentication cookies, or API keys derived from a user's account.

No production networking is introduced by this ADR. Source-specific HTTP clients, API keys, background syncing, telemetry, or automatic uploads require later explicit issues and documentation of consent, caching, terms, and failure behavior.

## References

Primary references reviewed on 2026-07-20:

- ProtonDB, “Report data now available under ODbL,” https://www.protondb.com/news/report-exports-odbl
- ProtonDB dashboard/export statement, https://www.protondb.com/dashboard
- Valve Steamworks, “Steam Deck and Steam Machine Compatibility Review,” https://partner.steamgames.com/doc/steamhardware/compat
- PCGamingWiki, “PCGamingWiki:API,” https://www.pcgamingwiki.com/wiki/PCGamingWiki:API
- Are We Anti-Cheat Yet website, https://areweanticheatyet.com/
- Are We Anti-Cheat Yet repository, https://github.com/AreWeAntiCheatYet/AreWeAntiCheatYet

## Consequences

Positive:
- Core compatibility logic is not coupled to ProtonDB, Steam, PCGamingWiki, or an anti-cheat project.
- Unknown, app-unknown, provider-failed, stale, blocked, mode-specific, and conflicting states are represented honestly.
- Synthetic-provider tests lock down deterministic combiner behavior before live providers exist.
- The design supports offline bundled data first and optional providers later only after source rights and caching policies are documented.

Negative:
- This PR does not deliver production game compatibility lookup.
- Source-specific legal/terms questions remain explicit blockers for bundling/caching until implementation issues verify them.
- A later issue must define any JSON schema/API contract for bundled game compatibility records before adding real data.

## Out of scope for this ADR

- Live compatibility-provider networking.
- Cache/downloader implementation.
- Source-specific ProtonDB, Steam, PCGamingWiki, or anti-cheat clients.
- API keys or authenticated Steam/Steamworks access.
- Changes to `--steam` JSON output.
- Game ranking, report UI, export workflows, launcher integrations, or production compatibility results.
