# I05 — Build traceable candidates and trustworthy release gates

## Outcome and contract

Connect each releasable image to its source, dependencies, signer and qualification evidence. Deliver this in staged changes. Apply [TASK-CONTRACT](../../TASK-CONTRACT.md), the complete assigned task and M4.8 requirements. Proposed registry, signing, channel and support policies must remain labelled proposed until accepted.

## Reviewed baseline and prerequisites

Reviewed main: `401e24e12bfc13cd709c231b0e0d8f931d0f7213`. The [reviewed successful run](https://github.com/CKORTE-Debug/LinDoes/actions/runs/48219589906) exercised local builds and VM update/rollback checks. Refresh the current workflow and outputs before implementation.

Read `.github/workflows/os-image.yml`, `image/build-base.sh`, image/package configuration, update tests, ADR 0006, roadmap and open signing/registry decisions. Prefer the integrated I01–I04 candidate. Obtain actual task-supplied publishing authorization and available credentials; do not assume either exists.

## Known facts and boundaries

The reviewed pipeline builds local images and retains logs. It does not establish published signed channels, target-side signature enforcement, SBOM delivery or candidate promotion. Its local OCI-archive switching tests do not prove registry upgrades. Moving Fedora tags and package repositories mean the same source can produce different artifacts.

Image signatures, Secure Boot and NVIDIA module signatures are separate trust paths. Do not treat success in one as evidence for another. This card does not authorize installer execution or Windows disk changes.

## Staged implementation sequence

1. **Provenance first:** emit a machine-readable manifest with source SHA, builder/image digests, architecture, Fedora/kernel/bootc/greenboot versions, exact RPM inventory, artifact checksums and relevant CI references. Generate an SBOM and validate required fields. This work can proceed without publication credentials.
2. **Trust contract:** propose the registry namespace, signer identity, verification policy and credential/key ownership. Explain rotation and revocation. Use actual supported tooling; never place private keys in source or logs.
3. **Candidate delivery:** when authorized, publish an immutable candidate and sign its digest. Configure verification on a disposable target; demonstrate rejection of unsigned and wrong-signer images. Retain the verified identity and artifacts.
4. **Registry lifecycle:** test upgrade, interrupted acquisition/staging, failed-update recovery and channel switching against the exact candidate. Coordinate update and recovery actors; prevent automatic reintroduction of a quarantined bad digest.
5. **Promotion gate:** aggregate package, session, recovery, hardware and end-to-end evidence into a release receipt. Promote the tested digest without rebuilding. Keep support scope, known limitations and release notes explicit.

## Proposed acceptance evidence

A candidate is traceable from source to downloaded artifact. Verification succeeds only for authorized identity/content. Failed gates prevent promotion. Previous supported-version upgrade and rollback have evidence. The same digest appears in test and promotion records. Missing credentials block only dependent publication steps, not unrelated provenance work.

Do not call this the complete public-release qualification if hardware, accessibility, migration, install, first boot or restore evidence is still missing. Preserve human review for boot-critical changes.

## Final receipt

Return stage completed, exact digests, manifest/SBOM locations, trust-policy status, negative verification results, lifecycle matrix, authorized publication actions and remaining release gates.
