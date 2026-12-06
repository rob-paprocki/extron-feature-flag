# Feature Flag Manager

A small Windows app that turns the **Feature Flag Control** menu on or off for
each installed Extron app, so you don't have to copy DLLs by hand.

## Why it exists

The add-on is one file, `Extron.Features.Factory.dll`, dropped next to each app's
`Extron.Features.dll`. Doing that by hand has two traps:

- **The name.** The release assets ship as `Extron.Features.Factory-GCP.dll` (and
  `-Toolbelt`, `-GUIDesigner`). The app only loads a file named exactly
  `Extron.Features.Factory.dll`, so a downloaded asset dropped in as-is never loads.
- **Mark-of-the-Web.** A DLL downloaded through a browser is tagged as "from the
  internet." .NET refuses to load it, and the menu silently never appears.

This app carries the reviewed DLLs inside it and writes the bytes straight to disk,
so what lands is clean and correctly named every time. It deletes any existing file
first, which also strips a Mark-of-the-Web left by an earlier download — so a copy
that wouldn't load is repaired in one click.

It's also what you run after an Extron update, which wipes the whole install folder
and takes the add-on with it. Open the app, click Apply, done.

## Using it

1. Run `FeatureFlagManager.exe`. It asks for admin, because the app folders live
   under `Program Files`.
2. Tick an app to turn the menu on, untick to turn it off. Apps it can't find are
   greyed out.
3. Close the Extron app you're changing, then click **Apply**.

Each row shows its current state: `on`, `off`, `not installed on this PC`, or
`installed but BLOCKED by Windows` for a downloaded copy that needs repairing.

GUI Designer keeps the item under a top-level **Debug** menu that only shows up
after a license change — sign in or out once and look again.

## Notes

- GlobalScripter isn't covered here; it needs the native shim, not just the Factory
  drop-in.
- Unsigned, so the first run may show a SmartScreen prompt — **More info → Run anyway**.
- The DLLs are the same reviewed, pinned builds under `dist/`, embedded at build time.

## Building

```sh
dotnet build tools/FeatureFlagManager/FeatureFlagManager.csproj -c Release -o out
```

Targets `net472`, which is present on every current Windows 10 and 11 install, so
the EXE runs with nothing extra to install.
