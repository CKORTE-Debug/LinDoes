# Windows Apps on LinDoes

Status: accepted direction (owner, 2026-12-04). Not part of the base image.

## Principle

Windows Apps is an **option LinDoes offers**, never installed automatically or by default. Games run on the Linux side (Steam/Proton); Windows Apps targets Office and productivity software.

## Routes, chosen per app by the migration assistant

| Route | Used for | MVP? |
| --- | --- | --- |
| Native Linux app | A good alternative exists (app alternatives catalog) | Yes |
| Proton (Steam) | Games | Yes |
| Bottles / Wine | Simpler and older Windows apps | Yes |
| Office on the web | Free fallback, no Windows needed | Yes |
| Windows VM add-on | Office, Adobe, anything Wine cannot run | After MVP, own stage |
| Work Cloud PC shortcut | Company-provided Windows 365 | After MVP, with the VM stage |

Wine is not relied on for current Office: CrossOver dropped Office 2016 / Microsoft 365 support in January 2026, and WineHQ rates Office 2021 / Microsoft 365 as not working.

## Windows VM add-on (post-MVP)

- Offered from the setup wizard or Discover; installed only when the user chooses it.
- Checks hardware first (RAM, free disk, virtualization enabled) and only offers itself when the PC can run it.
- Apps appear as normal windows on the Linux desktop (WinApps/WinBoat approach); the VM itself stays hidden.
- Fresh Windows install downloaded from Microsoft. The user's existing Windows installation is **not** carried over; the installer warns about this.
- No graphics acceleration expectations: productivity only.

## Licensing (what LinDoes tells the user)

LinDoes never ships Windows and never bypasses activation.

- **Unactivated:** Windows runs without a key but shows a watermark and locks personalization. Microsoft's terms still require a licence; LinDoes says so plainly.
- **Retail licence:** transferable; works in the VM.
- **OEM licence:** tied to the original PC's motherboard; activation in a VM may fail.
- **Personal Microsoft account:** helps only with a digital retail licence.
- **Work:** Microsoft 365 E3/E5 / Windows Enterprise rights are per-user upgrade rights that expect a qualifying Windows device; a LinDoes PC is not one. The company decides (VDA licence, or managed device rules). Office itself is licensed by the work account as usual.

Setup asks **personal or work**:

- Personal → local VM with the user's own licence.
- Work → "Does your company provide a Cloud PC?" Yes: add a shortcut (browser by default). No: suggest asking IT about a Cloud PC or VDA licence before using a local VM.
