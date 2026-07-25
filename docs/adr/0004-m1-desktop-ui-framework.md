# ADR 0004: M1 desktop UI framework

Status: Accepted

Date: 2026-07-25

## Context

M1 needs a Windows-first graphical report for the existing read-only migration data. The application already targets .NET 10, and Core is deliberately independent of any frontend. A possible later Linux client therefore does not justify imposing a cross-platform UI stack on the Windows M1 client.

This decision covers the production desktop framework, not implementation of the UI. The first report's UX and dependency contract are defined in [`docs/design/m1-report-ui.md`](../design/m1-report-ui.md).

## Decision drivers

The comparison is specific to M1: Windows-first delivery; .NET 10 and support trajectory; maturity; accessibility; DPI/scaling; theming; list virtualization; MVVM and testability; supported Windows versions; deployment and packaging; CI feasibility; runtime/deployment footprint; and likely maintenance cost. Read-only behavior, honest uncertainty, and reuse of Core report/ranking models are hard requirements.

## Options considered

Primary framework documentation was reviewed on 2026-07-25. “Footprint” and “maintenance cost” below are relative engineering assessments, not vendor benchmarks.

| Driver | WPF on .NET 10 | WinUI 3 / Windows App SDK | Avalonia |
|---|---|---|---|
| Windows-first delivery | Direct fit: Windows-only desktop framework included in the .NET desktop stack. | Direct fit and the most current Windows design system. | Capable on Windows, but cross-platform capability is not an M1 requirement. |
| .NET 10 / trajectory | Microsoft documents WPF for the `netdesktop-10.0` view; it follows the .NET servicing lifecycle. Mature rather than rapidly evolving. | Actively developed separately from .NET through Windows App SDK release channels. This adds another SDK/runtime lifecycle to track. | Current documentation supports .NET 8 and higher, so .NET 10 is within its stated range; framework and .NET lifecycles remain separate. |
| Maturity | Long-established desktop framework with stable controls, tooling, and operational knowledge. | Production framework, but younger desktop stack with more moving deployment/runtime parts. | Mature third-party framework with an active ecosystem, but less Windows-specific operational history than WPF. |
| Accessibility | Built on Windows UI Automation, with automation peers/properties and keyboard/focus facilities. The team must still test Narrator and keyboard behavior. | Strong Windows accessibility guidance and UI Automation integration; standard controls align well with modern Windows accessibility behavior. | Provides automation APIs and peers, but the Windows screen-reader path adds a non-Microsoft abstraction layer and requires extra validation for this report's status-heavy UI. |
| DPI/scaling | Device-independent units and established per-monitor DPI support. Mixed-DPI behavior still needs Windows testing. | Responsive/XAML layout and modern Windows scaling are first-class. | Logical-pixel layout and scaling support are cross-platform; Windows mixed-DPI behavior still needs platform testing. |
| Theming | Built-in system themes and resource dictionaries; adequate for a restrained report UI, though modern Windows styling is not automatic. | Best native Fluent appearance, light/dark resources, and modern controls. | Fluent theme and styling system are available, but add an application framework/theme dependency without an M1 need. |
| Virtualization | `ListView`/`ListBox` virtualization is mature when used with a virtualizing panel; careless grouping, custom panels, or eager containers can disable it. | `ListView`/`GridView` use virtualization/recycling patterns suitable for the games list. | Virtualizing controls are available; implementation choices and item templates still determine realized cost. |
| MVVM/testability | Data binding, commands, templates, and dependency injection support a thin view layer. Plain view models can be tested without starting WPF. No extra MVVM toolkit is required by this ADR. | Supports the same separation, but generated bindings and framework threading/lifecycle can increase test setup choices. | Strong binding/MVVM model and headless testing options; cross-platform test facilities are attractive but unnecessary to select the M1 framework. |
| Windows-version support | Runs wherever the selected .NET 10 Windows desktop runtime is supported; exact product minimum must be pinned when packaging is implemented. | Windows App SDK documents its own supported Windows baselines and framework package requirements; those must be reconciled with .NET 10 and packaging. | Windows is supported, with exact OS/runtime constraints owned jointly by Avalonia and .NET; that is another compatibility surface to qualify. |
| Deployment/packaging | Standard .NET framework-dependent or self-contained publishing; an unpackaged executable is possible. Installer/updater work remains explicitly outside this issue. | Supports packaged and unpackaged models, but Windows App SDK runtime initialization/deployment choices add complexity. | Standard .NET deployment plus Avalonia assemblies/native rendering assets. Packaging remains the application's responsibility. |
| CI | Existing Windows `.NET 10` CI can restore, build, and test non-visual logic. UI automation will require a later Windows desktop test plan. | Build is feasible on Windows CI, but Windows App SDK workload/package and UI-host setup enlarge the CI surface. | Can build in .NET CI and offers headless testing, but adds packages and another rendering/framework surface to CI. |
| Footprint | Lowest incremental framework burden for this Windows-only .NET application; self-contained .NET publishing can still be large. | Additional Windows App SDK dependencies/runtime or bundled framework components. | Additional managed framework and native rendering dependencies. |
| Maintenance cost | Lowest expected M1 cost because it matches the existing runtime and Windows-only delivery without a second platform promise. | Higher expected M1 cost from Windows App SDK release/deployment tracking in exchange for a more modern native UI. | Higher expected M1 cost from third-party framework updates and cross-platform abstractions that M1 does not need. |

## Decision

**Use WPF on .NET 10 for the M1 production desktop UI.** The concrete application type will be an SDK-style Windows desktop project targeting `net10.0-windows` with WPF enabled. The exact Windows target-platform minimum, deployment mode, package identity, installer, and updater are deliberately deferred to scoped implementation/deployment issues.

WPF wins for this milestone because it is the smallest, lowest-risk addition to the existing .NET 10 Windows application: it is mature, supports the required accessibility and scaling primitives, has proven virtualized list controls, permits testable MVVM separation, and does not make a future Linux UI part of M1. The report needs clear and trustworthy information architecture more than it needs the newest Windows visual control set.

WinUI 3 is not selected because its modern Fluent experience does not outweigh the additional Windows App SDK deployment, servicing, and CI surface for a read-only report. Avalonia is not selected because its primary differentiator—one UI implementation across platforms—is expressly not required, while Core already preserves the option for a different future frontend.

## Architectural constraints

- The WPF project will reference reusable report composition/presentation and Core contracts; Core will not reference WPF.
- Views contain no scanner, provider, compatibility, ranking, or highlight algorithm.
- View models consume typed Core/application results. They do not parse the CLI JSON or invoke the CLI as a data API.
- Windows scanners/providers remain below Core-facing orchestration; UI code never directly manipulates disks, EFI, BitLocker, Steam data, or hardware providers.
- Framework-native controls should be preferred. Custom controls require an accessibility and virtualization reason, not visual novelty.
- No MVVM framework or additional dependency is selected by this ADR. Add one only if a concrete UI implementation demonstrates a current need.

## Consequences

Positive:

- M1 gets a stable Windows-native desktop path aligned with the existing .NET 10 solution.
- Plain view models and existing Core models remain independently unit-testable.
- Standard WPF automation, focus, scaling, theming, and virtualization facilities can satisfy the first report.
- The decision does not couple future Linux clients to WPF or require shared view code.

Negative:

- The UI is Windows-only and will need deliberate styling to feel current.
- WPF's flexibility makes it possible to accidentally break virtualization or accessibility; implementation review and Windows checks remain necessary.
- Deployment architecture and supported Windows-version policy still need explicit decisions before distribution.
- A future Linux frontend will use the shared Core/report contracts rather than reuse WPF views.

## Validation required during implementation

- Build and test the WPF project on the repository's Windows CI with .NET 10.
- Exercise the report at 100%, 150%, 200%, and mixed-monitor scaling.
- Verify keyboard-only operation, visible focus, logical tab order, Narrator names/roles/state announcements, high contrast, and light/dark themes.
- Confirm the games collection remains virtualized with a representative large library and that item containers are recycled.
- Validate the eventual publish/package choice on every declared Windows version. None is claimed supported by this research decision alone.

## Primary references

- Microsoft, [WPF overview for .NET desktop 10](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/overview/?view=netdesktop-10.0)
- Microsoft, [UI Automation overview](https://learn.microsoft.com/en-us/dotnet/framework/ui-automation/ui-automation-overview)
- Microsoft, [Optimize performance: controls](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/advanced/optimizing-performance-controls)
- Microsoft, [High DPI Desktop Application Development on Windows](https://learn.microsoft.com/en-us/windows/win32/hidpi/high-dpi-desktop-application-development-on-windows)
- Microsoft, [.NET application publishing overview](https://learn.microsoft.com/en-us/dotnet/core/deploying/)
- Microsoft, [.NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)
- Microsoft, [Windows App SDK overview](https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/)
- Microsoft, [Windows App SDK release channels](https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/release-channels)
- Microsoft, [Windows app accessibility overview](https://learn.microsoft.com/en-us/windows/apps/design/accessibility/accessibility-overview)
- Microsoft, [ListView and GridView](https://learn.microsoft.com/en-us/windows/apps/develop/ui/controls/listview-and-gridview)
- Microsoft, [Package and deploy Windows apps](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/)
- Avalonia, [Supported platforms](https://docs.avaloniaui.net/docs/supported-platforms)
- Avalonia, [The MVVM pattern](https://docs.avaloniaui.net/docs/fundamentals/the-mvvm-pattern)
- Avalonia, [Accessibility](https://docs.avaloniaui.net/docs/app-development/accessibility)
- Avalonia, [Themes](https://docs.avaloniaui.net/docs/styling/themes)
- Avalonia API, [Automation peers](https://docs.avaloniaui.net/api/avalonia/automation/peers)

## Out of scope

This ADR does not add a GUI project or spike, implement views/navigation, select an installer/updater, add export/PDF/HTML, add networking or authentication, collect activity/playtime, persist preferences, request elevation, change Windows or disk state, or create a Linux frontend.
