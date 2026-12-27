# Extended Formation Editor

Plan and preview surface formations during a battle in _Sea Power: Naval Combat in the Missile Age_.
The mod opens from the game's **Edit Formation** command. Drag ships into position or type exact
bearings and ranges, then choose when to issue the orders.

See the [changelog](CHANGELOG.md) for release notes and unreleased changes.

## Features

- See assigned stations, ship names and the leader's heading on a north-up plot that scales to fit.
- Drag stations freely or snap them to bearing and range increments.
- Edit several stations before applying changes together.
- Choose whether stations rotate with the leader or keep their grid bearings.
- Rename the formation and see its maximum speed in knots.

## Installation

You need [R.A.T.S. Keel](https://steamcommunity.com/sharedfiles/filedetails/?id=3835527459)
for either installation method. With Sea Power closed, follow Keel's setup instructions, including
running `KeelSetup.exe` once. You don't need a separate Anchor Chain installation.

### Steam Workshop

1. Subscribe to [Extended Formation Editor](https://steamcommunity.com/sharedfiles/filedetails/?id=3862910546)
   and wait for Steam to finish downloading it. If switching from a manual installation, remove
   the local editor copy first.
2. Start Sea Power, open **Mods** and enable both **Keel** and **Extended Formation Editor**.
3. Apply the changes and restart Sea Power.

### Manual installation

1. Close Sea Power. Copy the `ExtendedFormationEditor` folder from the
   [build output](#building-from-source) into `Sea Power_Data/StreamingAssets/`.
   The DLL and `_info.ini` must sit directly inside `StreamingAssets/ExtendedFormationEditor/`.
2. Enable both mods in **Mods**, apply the changes and restart the game.

Keep only one copy. A DLL in `BepInEx/plugins` can load even when the mod is disabled in **Mods**.

To disable the editor, turn it off in **Mods**, apply and restart. To uninstall, close the game
and unsubscribe in the Workshop or remove only the manually installed `ExtendedFormationEditor`
folder. Leave Keel installed if other mods use it.

## Usage

Right-click a formation in **Formation Manager** and choose **Edit Formation**, or right-click
a ship and choose **Formation → Edit Formation**. The editor targets the formation you
right-clicked, regardless of map selection. There is no separate menu entry.

### Position ships

The plot shows **assigned stations**, not current ship positions. The arrow shows the leader's
heading. Red dots are editable, grey dots are locked, and cyan marks the selected station.
The outer labels show the plot radius in nautical miles (NM). The plot stays north-up.
In **Relative to bow**, the bearing lines turn with the leader even when snapping is off.
In **True / grid north**, they stay fixed to north. The four principal directions extend
past the outer circle. With 10 rings or 15° spokes, alternating dashed lines make the grid
easier to count.

- **Zoom:** Use **−** and **+** above the plot, or scroll up to zoom in and down to zoom out.
  **Reset Zoom** fits all stations without discarding pending edits. Automatic fitting leaves
  the outer fifth of the plot clear. You can manually zoom closer until a station reaches
  the outer ring. Zoom out first to drag a station beyond the current radius.
  In optical view, use the buttons; the camera retains the wheel.
- **Select:** Click a dot to focus its bearing field, or click a numeric field to highlight its
  station. A dashed cyan spoke and ring cross at its preview position. The two-line label
  shows the bearing in the selected reference and the range in NM, even with snapping off.
  Use **Tab** and **Shift+Tab** to move between editable coordinates. Click empty plot space
  to clear the selection.
- **Drag:** Release a marker to update both fields. Movement stops at the outer ring or 200 NM,
  whichever is closer. Dropping on the exact centre cancels the move.
- **Snap:** Choose 5°, 10°, 15°, 30°, 45° or 90° and 0.5, 1, 2, 5 or 10 NM. Snapping follows
  the selected bearing reference and affects only dragging. The grid shows up to 10 rings and
  24 spokes. Fine steps still snap between visible guides. A dashed outer circle marks a
  partial interval, such as a 5 NM plot with 2 NM snapping. The plot expands if needed to fit
  at least two range steps. Zooming in automatically selects a smaller step when needed,
  down to 0.5 NM on a 1 NM plot. Zooming out keeps that step. Disable snapping to reach
  the 0.5 NM plot. Settings last until game exit and start at 30° and 1 NM, with snapping off.
- **Type:** Enter a bearing from −360° to 360° and a positive range up to 200 NM. Negative
  bearings count counterclockwise: `-30` is `330°`, or 30° to port in bow-relative mode and
  30° west of north in grid mode. The station list and plot show port bearings as negative
  angles in bow-relative mode. For example, entering `270` displays `-090` after you leave
  the field. Grid bearings and leader headings still use compass degrees.

Valid edits move markers immediately. Incomplete or invalid input leaves the last valid preview
visible. If a marker moves off the plot, leave the field to expand the scale.

### Choose a reference and apply changes

**Relative to bow** rotates stations with the leader. **True / grid north** keeps their grid
bearings fixed as the leader turns. Both modes follow the leader's position. To rename the
formation, edit the name beside the bearing reference. Renaming alone leaves waypoints intact.

> **Apply replaces waypoints for edited ships. Changing the bearing reference replaces waypoints
> for all followers**, including those whose coordinates you didn't edit. A reference change
> preserves unedited stations' grid positions at the moment you apply it.

Only **Apply** issues orders. **Revert** discards all pending edits and reloads current assignments;
it cannot undo orders already issued. Both actions refit the plot.

## Limitations

- The editor supports live surface formations, not mission authoring or aircraft formations.
- The leader and unsupported stations are locked. Ships on independent orders lock until they
  return to formation. If an edited ship locks, its draft is retained, but you must wait for it
  to unlock or **Revert** before applying. Locked followers or vacant stations block mode changes.
- Snapping does not enforce minimum separation. Sea Power still handles navigation, collision
  avoidance and station keeping. The game may round bearings and ranges when saving.

## Compatibility

Tested with Sea Power `0.9.3-261216b` (Steam build `27444012`, 3D globe), R.A.T.S. Keel `0.9.1`
and BepInEx `5.4.23.2`. The legacy flat-map version has not been verified.

## Roadmap

| Version    | Status   | Focus                                                        |
| ---------- | -------- | ------------------------------------------------------------ |
| **v1.0.0** | Released | Initial Steam Workshop release for live surface formations.  |
| **v1.1.0** | Released | Plot zoom, snapping-aware grid and live station highlights.   |
| **v1.2.0** | Planned  | Generate line abreast, column, wedge, and screen formations.  |
| **v1.3.0** | Planned  | Integrate formation editing into the mission editor.          |

## Building from source

Open `ExtendedFormationEditor.slnx` to work with both projects. The plugin and NUnit
project compile the same domain code from `src/Core/` without a separate runtime DLL.

Use Windows PowerShell and the .NET 10 SDK from the repository root. Target `tests`
rather than the whole solution to run without game files. The first run restores
test dependencies from NuGet:

```powershell
dotnet test tests -c Release
```

To format the C# sources and tests using the SDK and `.editorconfig`, run:

```powershell
dotnet format whitespace ExtendedFormationEditor.slnx --no-restore
```

The packaging script checks formatting without changing files, runs the tests and builds
against the installed game's Mono assemblies and BepInEx 5:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\build.ps1
```

The script finds Sea Power through Steam. To use another installation, append
`-GamePath 'D:\SteamLibrary\steamapps\common\Sea Power'`. It prepares
`artifacts/<version>/ExtendedFormationEditor/` without installing anything.

See the [architecture guide](docs/architecture.md) for the editor's components, Sea Power
integration points and station order flow. [AGENTS.md](AGENTS.md) covers development conventions.

## Credits

Extended Formation Editor is an unofficial mod for _Sea Power_ by Triassic Games.
Thanks to the R.A.T.S. Keel, BepInEx and Harmony contributors for the modding tools.

## License

The editor's source code and documentation are available under the [MIT License](LICENSE).
This licence does not cover Sea Power, its assets or third-party dependencies.
