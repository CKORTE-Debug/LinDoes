# Migration profile reference

Status: proposed reference for M1.5, M4.6 and M4.7; not integrated into LinDoes.

The parser accepts a bounded version-1 preferences document and the planner returns data for a review screen. No installer, account creation, package installation, command execution, disk selection or boot operation exists here.

Build with .NET 10:

```sh
dotnet build MigrationProfile.Reference.csproj --disable-build-servers -m:1 -p:UseSharedCompilation=false
dotnet bin/Debug/net10.0/MigrationProfile.Reference.dll
dotnet bin/Debug/net10.0/MigrationProfile.Reference.dll --inspect example.json
```

Validation on 2026-12-09: zero build warnings/errors; all 19 reference checks passed; the example produced a review-only plan. The app and hardware identifiers in the fixture are synthetic. No compatibility is implied.

The environment's locales, keyboards, time zones and app map in Program.cs are illustrative trusted configuration. Production must map interchange preferences to actual available Linux locale/input choices. It must not accept those capability lists or app-to-package mappings from the imported file.

The public MigrationProfile record is a data type, not a validation boundary. Production callers must pass ProfileReader-validated data into ProfilePlanner. RequiresUserReview is a presentation flag, not proof of authorization. A future executor must validate the operation itself and bind actual approval to the exact reviewed plan.

The reference budgets are 1 MiB, 512 selected games and 256 app/hardware selections. Review these with the product schema; they are not previously accepted requirements. The reader rejects unknown versions/properties rather than silently applying a future producer's choices. The production version policy can add explicit compatible migrations later.

When integrating, reuse existing Core importance enums and normalized identifiers. Keep the new profile separate from the raw diagnostic HardwareInventory contract and preserve its compatibility until a deliberate transition. Add Windows export-preview and Linux import-preview tests before any first-boot executor consumes the profile.
