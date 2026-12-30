# Extended Formation Editor

Edit surface formations during campaign deployment or battle in
_Sea Power: Naval Combat in the Missile Age_. Generate a formation, drag ships into position
or type exact bearings and ranges.

See the [changelog](CHANGELOG.md) for release notes and unreleased changes.

## Features

- See assigned stations, ship names and the leader's heading on a north-up plot that scales to fit.
- Generate Line Ahead, Line Abreast, Echelon, Vic, Circle or Arc formations.
- Drag stations freely or snap them to bearing and range increments.
- Enter precise bearings and ranges for individual ships.

During battle, you can also:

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

- **During battle:** Right-click a formation in **Formation Manager** and choose **Edit Formation**,
  or right-click a ship and choose **Formation → Edit Formation**. The editor targets the formation
  you right-clicked, regardless of map selection. Only **Apply** issues orders.
- **During campaign deployment:** Click **Formation** beside a task force or select one and click
  **Formation** in the bottom bar. [Completed changes save automatically](#campaign-deployment),
  including when you select a pattern. There is no **Apply** or **Revert** button.

The editor opens on **Stations**. Both tabs share the same preview. You can drag stations
on either tab, and switching tabs never changes the layout.

### Generate a formation

During battle, choose the bearing reference first. Campaign formations always use the leader's bow.
Open **Generate** and click a pattern to place editable followers in station-list order.
The leader, locked ships and vacant stations are skipped.

| Pattern          | How to arrange the ships                                                                                                                    |
| ---------------- | ------------------------------------------------------------------------------------------------------------------------------------------- |
| **Line Ahead**   | Put the leader first or last and set the distance between ships.                                                                            |
| **Line Abreast** | Put the leader in the centre or at either end. With a central leader, choose which side gets the first follower.                            |
| **Echelon**      | Choose port or starboard. Set the angle aft from abreast, from 0° (abreast) to 90° (astern).                                                |
| **Vic**          | Alternate followers between two wings. Choose leader first or last, the first side and an angle from 0° to less than 90°.                   |
| **Circle**       | Space followers evenly around the leader. Choose the radius, starting bearing and direction.                                                |
| **Arc**          | Choose the radius, centre bearing, direction and total width (greater than 0° and less than 360°). One follower sits on the centre bearing. |

Spacing is measured along each line or wing. Bearings use the selected reference: 000° is
straight ahead in **Relative to bow** or north in **True / grid north**. Snapping only affects
dragging. Each pattern remembers its last valid settings until you exit the game.

Changing a setting or clicking the same pattern again regenerates the layout. Make individual
adjustments **after** setting up the pattern. For example, choose **Circle**, set a 5 NM radius,
then drag one escort farther out. Invalid settings leave the last valid preview visible.

During battle, **Apply** uses your adjusted positions without regenerating. Invalid settings
block **Apply** on both tabs. Correct the settings or use **Revert** to discard all pending edits.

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
- **Select:** Click a dot to highlight the station. On **Stations**, this also focuses its
  bearing field. Clicking a station's numeric field highlights it on the plot. A dashed cyan
  spoke and ring cross at its preview position. The two-line label shows the bearing in the
  selected reference and the range in NM, even with snapping off. The plot and station
  list show two decimal places below 1 NM and one decimal place at larger ranges.
  Click empty plot space to clear the selection.
- **Drag:** Release a marker to update both fields. Movement stops at the outer ring or 200 NM,
  whichever is closer. Dropping on the exact centre cancels the move.
- **Snap:** Choose 5°, 10°, 15°, 30°, 45° or 90° and 0.5, 1, 2, 5 or 10 NM. Snapping follows
  the selected bearing reference and affects only dragging. The grid shows up to 10 rings and
  24 spokes. Fine steps still snap between visible guides. A dashed outer circle marks a
  partial interval, such as a 5 NM plot with 2 NM snapping. The plot expands if needed to fit
  at least two range steps. Zooming in automatically selects a smaller step when needed,
  down to 0.5 NM on a 1 NM plot. Zooming out keeps that step. Disable snapping to reach
  the 0.5, 0.2 and 0.1 NM plots when all stations fit. Settings last until game exit and
  start at 30° and 1 NM, with snapping off.
- **Type:** Enter a bearing from −360° to 360° and a positive range up to 200 NM. Negative
  bearings count counterclockwise: `-30` is `330°`, or 30° to port in bow-relative mode and
  30° west of north in grid mode. The station list and plot show port bearings as negative
  angles in bow-relative mode. For example, entering `270` displays `-090` after you leave
  the field. Grid bearings and leader headings still use compass degrees.

Valid edits move markers immediately. Incomplete or invalid input leaves the last valid preview
visible. On either tab, press **Enter** to leave a numeric field without issuing orders.
**Tab** and **Shift+Tab** cycle between editable numeric fields. If there's only one, as in
**Line Ahead** and **Line Abreast**, either shortcut leaves it. The plot expands if needed
when you leave a field.

### Choose a reference and apply changes during battle

**Relative to bow** rotates stations with the leader. **True / grid north** keeps their grid
bearings fixed as the leader turns. Both modes follow the leader's position. To rename the
formation, edit the name beside the bearing reference. Renaming alone leaves waypoints intact.

> **Apply replaces waypoints for edited ships. Changing the bearing reference replaces waypoints
> for all followers**, including those whose coordinates you didn't edit. A reference change
> preserves unedited stations' grid positions at the moment you apply it.

Only **Apply** issues orders. **Revert** discards all pending edits and reloads current assignments;
it cannot undo orders already issued. Both actions refit the plot.

## Campaign deployment

The leader is locked and bearings are relative to its bow. Only the newest formation window
is editable. Reopen a task force's formation to edit it again or to refresh the planned
heading after moving the leader or a waypoint.

New campaign windows inherit the last editable window's **Snap** setting and bearing and
range steps until game exit. Already open windows and the live editor keep their own settings.

**Completed changes save automatically.** Press Enter or leave a numeric field, drop a
marker, select a pattern or change a generator option. There is no Apply or Revert button.
Closing the window does not undo submitted changes. Sea Power handles deployment updates,
which can reset individual follower placements in the group.

## Limitations

- The editor supports surface formations, not aircraft formations or the standalone mission editor.
- The leader and unsupported stations are locked. During battle, ships on independent orders
  lock until they return to formation. If an edited ship locks, its draft is retained, but you must wait for it
  to unlock or **Revert** before applying. Locked followers or vacant stations block mode changes.
- Snapping does not enforce minimum separation. Sea Power still handles navigation, collision
  avoidance and station keeping. The game may round bearings and ranges when saving.

## Compatibility

Tested with Sea Power `0.9.3-261216b` (Steam build `27444012`, 3D globe), R.A.T.S. Keel
`0.9.1` and `0.10.0`, and BepInEx `5.4.23.2`. The legacy flat-map version has not been verified.

## Roadmap

| Version    | Status   | Focus                                                       |
| ---------- | -------- | ----------------------------------------------------------- |
| **v1.0.0** | Released | Initial Steam Workshop release for live surface formations. |
| **v1.1.0** | Released | Plot zoom, snapping-aware grid and live station highlights. |
| **v1.2.0** | Released | Six configurable formation patterns with live previews.     |
| **v1.3.0** | Released | Edit surface formations on the campaign deployment screen.  |
| **v1.4.0** | Planned  | Configurable defaults for some of the options.              |
| Later      | Planned  | Support the standalone mission editor.                      |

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
