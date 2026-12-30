# Extended Formation Editor architecture

The editor replaces the **Edit Formation** command for supported surface formations in a
running battle. It owns the editing session and previews. Sea Power owns the formation,
station assignments, navigation and saved game. **Apply is the only path from an editor
draft to a live order.**

This guide describes the live and campaign editors during v1.3.0 development on
Sea Power build `27444012` (3D globe). See the [README](../README.md) for compatibility
and build instructions.

## Source layout

Directories under `src/` match namespaces under `ExtendedFormationEditor`.
[Plugin](../src/Plugin.cs) is the entry point.

- [Core](../src/Core/) contains game-independent geometry. `Core.Editing` holds drafts and
  previews, `Core.Generators` builds layouts and `Core.Plot` handles plot calculations.
- [UI](../src/UI/) composes the editor panels and manages field navigation. `UI.Stations`,
  `UI.Generators` and `UI.Plot` contain the controls for each part of the editor.
- [Live](../src/Live/) owns the live session, validation and station orders. `Live.Patches`
  contains the menu and camera hooks. `Live.UI` hosts the window, header and footer.
- [Campaign](../src/Campaign/) reads the temporary deployment group. `Campaign.Patches`
  hooks the dedicated formation view and `Campaign.UI` hosts the deployment editor.

Shared controls look up brushes and templates through a Noesis `FrameworkElement` supplied
by the host. Rows and markers use `Core.Editing.EditableStation` without accessing live ships.
`Core.Editing.FormationSession` owns local editing state and layout assignment.
`LiveFormationSession` loads live stations and validates them around each generation request.

## Campaign deployment editor

### Sea Power integration points

The campaign editor adds one Harmony patch and reads one private field. The other
entries below are native APIs or data conventions, not additional patches.

| Sea Power dependency | What to verify after a game update | Mod code |
| --- | --- | --- |
| `LinearCampaignMapViewModel.OpenStandardTaskForceFormationCommand` and `OpenTaskForceFormationCommand` | Both still use `BuildTaskForceFormationEditor`. The standard row passes a force; the footer uses the selected force. The mission command builds a deployment snapshot. | [View hook](../src/Campaign/Patches/CampaignFormationView.cs) |
| `LinearCampaignTaskForceFormationView` | The constructor postfix registers `Loaded`. The view still has a `StackPanel` as its original content and inherits the formation model. | [CampaignEditor](../src/Campaign/CampaignEditor.cs) |
| `LinearCampaignTaskForceFormationViewModel` | `Heading` supplies the initial value and subsequent turns. `GroupOfUnits.Units` and `FormationStations` agree on order, first ship and `Unit.LinearCampaignTag` identities. | [CampaignStations](../src/Campaign/CampaignStations.cs) |
| `LinearCampaignView.Instance.DataContext` and `LinearCampaignMapViewModel._taskForceFormationWindow` | The map still tracks the model subscribed to `FormationEdited`. The private field is read, never written. | [CampaignFormationSession](../src/Campaign/CampaignFormationSession.cs) |
| `Unit.SOP._variants` and `Unit.VariantAndName` | Vessel keys are `Variant{VariantId}` for positive IDs and `Default` otherwise. Campaign `ShortName` contains the type abbreviation, not the ship name. | [CampaignStations](../src/Campaign/CampaignStations.cs) |
| `Utils.StationOffset` and `Utils.StationPosition` | The heading-aware overloads convert between geographic positions and starboard/ahead NM, not plot pixels or Unity units. | [Read](../src/Campaign/CampaignStations.cs) / [write](../src/Campaign/CampaignFormationSave.cs) |
| `LinearCampaignTaskForceFormationViewModel.NotifyFormationEdited()` | The map's `TaskForceFormationWindow_FormationEdited` handler still saves the tracked group and rebuilds the deployment preview. | [CampaignFormationSave](../src/Campaign/CampaignFormationSave.cs) |

### Window and labels

Sea Power selects the target and owns the window. `CampaignEditor` swaps only its inner
content for [CampaignEditorContent](../src/Campaign/UI/CampaignEditorContent.cs). It restores
the original on unload, context change, model disposal or plugin shutdown only if it still
owns the content. Unsupported models, inconsistent roster identities and construction
failures leave native editing available.

The station list uses `VariantAndName.UnitName`. The plot uses `VariantInfo.ShortName`,
falling back to the full station name. The class line uses `VariantInfo.ClassName`, then
`Unit.SOP.ClassName`, and is omitted if neither is available. These labels are never used
for ownership or saving.

`CampaignStations` checks station order against the group's units and uses the first unit
as leader. As in the game's save handler, `Utils.StationOffset` subtracts planned heading
and gives starboard/ahead offsets in NM. `Polar.FromNauticalMiles` scales these once into
world units. Both reference frames are bow-relative. The native heading subscription turns
the north-up plot's markers without resampling or rotating the stored offsets again.
Moving the leader or its waypoint on the deployment map does not always update the open
model. Reopen the editor to refresh the heading. The editor keeps a fixed 960 × 420
content area inside the native scroll viewer rather than replacing the window template.

### Ownership and automatic saving

`CampaignFormationSession` reads `_taskForceFormationWindow` via Harmony reflection because
Sea Power moves its save subscription to the newest model, regardless of keyboard focus.
Only that model can start editing. A missing field leaves the editor read-only. While
active, the editor checks map, mission, model, unit order and campaign IDs each frame and
around generation. Losing ownership permanently locks that window, cancels drags and
unbinds generation. Closing a newer window never reactivates an older one.

`CampaignEditor` retains only the last editable plot's `StationSnapping` preferences after
close. Each new plot receives a copy so zoom adjustments in older windows cannot change
another plot's range step. The live editor owns separate preferences.

Each window has separate drafts, plot and controls. The leader stays locked. Shared
`FormationPanel` provides numeric fields and all six generators. The campaign root handles
routed Tab events; live keyboard polling and camera patches stay in Live. Field focus loss,
generator completion and successful marker drops freeze the valid bow-relative targets in
`BowLayoutEdits`. Changes are measured against the last submitted offsets, not formatted
text. Enter uses focus loss rather than a second submission path. Wait until a later frame
and mouse release before submitting so a Close click can unload the view and cancel the
batch. Retiring a window cancels pending work before focus and capture are released.

Before submission, check the selected standard force's ordered ship IDs or, for a mission
formation, the deployed leader and ordered formation members. Fail closed if they cannot
be verified. `CampaignFormationSave` takes changed bow targets projected directly in NM and calls
`Utils.StationPosition` at one planned heading. Stage every position before changing any
follower. Set the temporary group's type to `Loose` without changing spacing: assigning
`SelectedFormationType` instead would also notify the map. Call `NotifyFormationEdited`
once. The map merges ship IDs, may clear individual follower deployment overrides, saves
and rebuilds the preview. Neither campaign files nor live orders are touched directly.

The native notification returns void. A normal return advances the local baseline, not a
verified disk acknowledgement. On an exception, lock the session and do not retry. The
standalone tests cover draft and batch semantics, not native callbacks or persistence.

## Component map

### Campaign editor

```mermaid
flowchart TD
    Plugin --> CampaignFormationView
    CampaignFormationView -->|Loaded| CampaignEditor
    CampaignEditor --> CampaignEditorContent
    CampaignEditorContent --> FormationPanel
    CampaignEditorContent --> FormationPlot
    CampaignEditorContent -->|Completed edit| CampaignFormationSession
    CampaignEditor -->|Check ownership and submit pending changes| CampaignFormationSession
    CampaignFormationSession --> CampaignStations
    CampaignFormationSession --> FormationSession
    CampaignFormationSession --> BowLayoutEdits
    BowLayoutEdits -->|Write callback| CampaignFormationSave
    CampaignFormationSave -->|NotifyFormationEdited| LinearCampaignTaskForceFormationViewModel
```

### Live editor

```mermaid
flowchart TD
    Plugin --> FormationMenus
    Plugin --> EditorZoomInput
    EditorZoomInput -->|Keyboard focus| FormationEditor
    FormationMenus -->|Right-clicked formation| FormationEditor
    FormationEditor --> LiveFormationSession
    LiveFormationSession --> FormationSession
    LiveFormationSession --> FormationSnapshot
    LiveFormationSession --> FormationNameDraft
    FormationHeader --> FormationNameDraft
    FormationEditor --> EditorWindow
    EditorWindow --> FormationPanel
    EditorWindow --> FormationHeader
    FormationPanel --> StationPanel
    FormationPanel --> GeneratorPanel
    GeneratorPanel --> FormationSelector
    EditorWindow --> FormationFooter
    FormationPanel --> EditorFieldNavigation
    EditorWindow --> FormationPlot
    FormationPlot --> PlotGrid
    StationPanel --> StationRow
    FormationPlot --> StationDrag
    StationDrag --> MarkerDrag
    FormationPlot -->|Drop| EditableStation
    GeneratorPanel --> FormationSession
    GeneratorPanel -->|Generation callback| LiveFormationSession
    LiveFormationSession --> LiveStation
    FormationSession --> EditableStation
    LiveStation --> EditableStation
    StationRow --> EditableStation
    StationOrderService --> LiveStation
    EditableStation --> CoordinateDraft
    EditableStation --> StationPreview
    StationPreview --> CoordinateDraft
    StationPreview -->|Display only| FormationPlot
    FormationEditor -->|Apply| StationOrderService
    StationOrderService -->|Validated orders| UnitFormation
```

- [Plugin](../src/Plugin.cs) is the BepInEx entry point. `Awake` creates the editor and installs
  the Harmony patches. `Update` forwards Unity frames, including while paused. `OnDestroy`
  clears the static callbacks before removing this plugin's patches. If unpatching fails,
  menu hooks leave native commands alone and shutdown still closes the editor.
- [FormationEditor](../src/Live/FormationEditor.cs) coordinates one window, its menu target,
  live polling and Apply. Snapping preferences survive closing the window.
- [LiveFormationSession](../src/Live/LiveFormationSession.cs) owns the snapshot, name draft and
  leader-first live station bindings. A reference preview retains the name draft while
  rebuilding the station coordinates. Apply and Revert reload a fresh session.
- [FormationSession](../src/Core/Editing/FormationSession.cs) keeps the same editable stations
  in display order, the selected bearing reference and the heading sampled by the host.
  It reports pending station edits even when an edited follower becomes locked.
- [EditorWindow](../src/Live/UI/EditorWindow.cs) hosts `FormationPlot` and `FormationPanel`.
  [PlotGrid](../src/UI/Plot/PlotGrid.cs) draws the rings, spokes and range labels and calculates
  the radius available to the plot. The plot positions the markers and handles interaction.
- The live window supplies the [header](../src/Live/UI/FormationHeader.cs) and
  [footer](../src/Live/UI/FormationFooter.cs) as Noesis elements. The header displays the
  name, bearing reference and navigation readout. The footer displays warnings and status
  and offers Revert and Apply. The generator reports validation messages through a callback.
- [FormationPanel](../src/UI/FormationPanel.cs) places the native Noesis Stations and Generate
  tabs between the supplied elements.
  `StationPanel` manages the ordered list, selection and fixed headings, with the locked
  leader first. `StationRow` builds the controls for one `EditableStation`, forwards edits
  and reports focus changes to the panel. Headings and rows use the same column layout.
- [GeneratorPanel](../src/UI/Generators/GeneratorPanel.cs) mounts parameter rows directly below
  the selector. Each `IPatternPanel` owns its button caption, fixed diagram and parameter
  controls. Switching tabs never generates a layout. Selecting a plot marker focuses its
  bearing field only while Stations is visible.
- [LiveStation](../src/Live/LiveStation.cs) captures the original station, ship and position.
  It supplies display labels and eligibility to one
  [EditableStation](../src/Core/Editing/EditableStation.cs), which owns the draft and preview.
  Locking a station keeps that same draft in the session so Apply cannot silently skip it.
- [Core](../src/Core/) contains the geometry, snapping and draft logic. The plugin and the
  [test project](../tests/ExtendedFormationEditor.Tests.csproj) compile these sources directly.
  This keeps the runtime package to one DLL and allows tests without game assemblies.

## Opening the editor

[FormationMenus](../src/Live/Patches/FormationMenus.cs) installs two Harmony postfixes. They run after the
native menus are built, before Noesis binds the returned items.

| Sea Power entry point | Where the command lives | Target |
| --- | --- | --- |
| `SeaPower.UnitFormation.GetContextMenuItems` | Top-level `EditFormation` item | The formation instance |
| `SeapowerUI.ViewModels.ObjectBaseViewModel.GetContextMenuItems` | `EditFormation` inside `Formation` | The clicked vessel's formation |

`ContextMenuItem` exposes a translated label rather than a localisation key. The postfixes
resolve the expected labels with `LanguageResourceHandler.getText` and replace only the
matching leaf item's `Command`. The native label, ordering and enabled state remain intact.
Unsupported targets and unrecognised menu structures retain the original command.

A right-click need not change map selection. The command captures the target and, for the ship
menu, checks that the vessel is still commandable and belongs to that formation when clicked.
`FormationEditor.OpenWindow` checks the host and formation again. It brings an existing window
forward rather than creating a second session. Pending edits block switching formations.

[EditorWindow](../src/Live/UI/EditorWindow.cs) uses `SeapowerUI.Window`, the `WindowLayoutNoScroll`
template and `WindowHostCommands.OpenWindowCommand` on `MainGameView.Instance`. The mod does not
patch the shared window host or replace `FormationView`, which is also used in mission authoring.

Each `EditorWindow` forwards live commands through its own events. On closure or host unload,
the editor disconnects those events before releasing mouse capture and keyboard ownership.
Late events from that window cannot operate on its replacement. An unexpected update failure
also requests a native close. Sea Power raises `OnClosed` synchronously in `CloseWindowNow`,
so the editor detaches first and never requests a second close from `OnClosed`.

## Live state and input

[FormationSnapshot](../src/Live/FormationSnapshot.cs) captures the formation, leader station, leader
vessel and stored bearing reference. The snapshot is not a copy of the simulation. The leader's
`Heading.Value` and `UnitFormation.MaxFormationSpeed.Value` remain live. A speed of
`float.MaxValue` means no limit has been calculated yet; the header shows a dash.

The editor polls live state every 200 ms using `Time.unscaledTime`. A leader or reference
change, destroyed flagship or disbanded formation invalidates the snapshot. The editor
cancels dragging, ends text input and disables editing and Apply. Both tabs remain available
for inspection. Revert discards pending changes and reloads live assignments; closing also
discards the draft. A command failure uses the same recovery path because some orders may
already have been issued.

For a current snapshot, each `LiveStation` checks
membership, occupant and original `StationPosition`, as well as command eligibility. The leader,
disabled stations, independent ships, rotation overrides and height-controlled formations are
not editable. Locking a row cancels active interaction but preserves its pending edits.

[EditorFieldNavigation](../src/UI/EditorFieldNavigation.cs) sets `InputHandler.typingActive` and
`typingElement` while editing text. It only clears those flags if the field still owns them.
The live window registers its editable name separately, outside both numeric navigation cycles.
Noesis delivers Enter to the focused text box while typing. The handler moves focus out of
that field, leaving numeric formatting and plot expansion to the usual focus-loss handlers.
`MainGameView` consumes Tab before child controls receive it, so `FormationEditor` polls Unity
keyboard input and forwards Tab and Shift+Tab to `EditorFieldNavigation`. Both directions
wrap within the visible tab, skipping disabled fields and the current field. If no other
numeric field is enabled, or the name has focus, Tab leaves the field. Registered text boxes use the
selector's cyan tint at full brush opacity instead of the native selection opacity multiplier.

Before moving focus, the live editor temporarily claims the physical Tab, Return or keypad
Enter press through `InputHandler.ToolClaimsKey`. Handling the Noesis event alone is not
enough: Sea Power polls Unity after the field can already have released typing ownership.
[EditorKeyClaims](../src/Live/EditorKeyClaims.cs) forwards existing claims and restores the
prior callback after release or window teardown only if its own callback is still installed.

`StationPanel` tracks selection separately from which bearing field is being edited.
Only releasing a station field clears selection on focus loss. Moving between generator
fields leaves the selected marker and guides visible. The leader and locked followers do
not participate in hit testing, so overlapping editable markers remain accessible.
The session updates previews and heading-dependent fields independently of the rows,
leaving the focused bearing text and pending renames alone.

`FormationPlot` handles Noesis `PreviewMouseWheel` on the plot canvas only, including at the
zoom limits. It ignores zoom requests during mouse capture so drag offsets remain valid.
Sea Power's `MouseControlState` normally disables camera interaction over Noesis UI. Handling
an event does not suppress Unity's raw wheel input. The plot calls `FormationEditor.CanZoomWithWheel`
on each eligible wheel event. The live editor reserves the wheel for the camera in optical view
and over world displays, which bypass the UI guard. The zoom buttons still work.

On build `27444012`, `CameraBase.handleFOVZoomOverride` reads `KeypadMinus` directly,
bypassing `InputHandler.typingActive`. The [EditorZoomInput](../src/Live/Patches/EditorZoomInput.cs)
transpiler filters just that `Input.GetKey(KeyCode)` call while an editor text field has
keyboard focus. Noesis still receives the sign. Regular minus, keypad plus, wheel input,
FOV damping and reset handling are unchanged. If the expected key read is absent at startup,
the plugin logs a warning and leaves the camera method unchanged. The editor remains usable.

[PlotScale](../src/Core/Plot/PlotScale.cs) uses the same 0.1, 0.2, 0.5, 1, 2, 5… NM sequence for
fitting and manual steps. Automatic fitting and expansion for off-plot edits keep stations
within 80% of the radius, independent of the visible ring count. Apply and Revert refit the
reloaded assignments. Manual zoom allows the farthest preview, including locked stations,
on the boundary within float storage tolerance. Both paths reserve at least two enabled
range steps without adding station clearance to that minimum. Preference changes expand
the plot only when necessary and refresh both the grid and zoom controls. For manual zoom-in,
`StationSnapping.PlanZoomIn` checks station visibility first and proposes a smaller range step
only if necessary. The button and wheel share this calculation. Only an actual zoom updates
the preference and dropdown; automatic fitting and zoom-out preserve the selection.

[PlotGridLayout](../src/Core/Plot/PlotGridLayout.cs) chooses visible multiples of the snap steps
without changing drag precision. The plot always draws its boundary, even for a partial final
interval. `FormationPlot` passes the selected bearing reference, not the stored one. In
bow-relative mode each heading update repositions the spokes even with snapping disabled.
The labels stay fixed to grid north.

## From input to preview

The plot shows **assigned offsets from the leader**, not the ships' current world positions.
Both editing paths converge on [CoordinateDraft](../src/Core/Editing/CoordinateDraft.cs):

- **Numeric input:** [StationRow](../src/UI/Stations/StationRow.cs) forwards text to `EditableStation`.
  [StationPreview](../src/Core/Editing/StationPreview.cs) uses `TryGetTarget` to resolve the proposed
  position. Incomplete text leaves the last valid preview visible but still blocks Apply.
- **Dragging:** [StationDrag](../src/UI/Plot/StationDrag.cs) captures the pointer on the plot canvas.
  [MarkerDrag](../src/Core/Plot/MarkerDrag.cs) tracks displacement from the press, preserving the
  grab offset. The marker follows the pointer after five pixels of movement. Returning to
  the exact press point restores the draft preview and cancels a drop there without resetting
  the drag threshold. Preview and drop
  both use [PlotProjection](../src/Core/Plot/PlotProjection.cs) to convert the destination into
  the selected frame before optional snapping. A preview never changes the draft. On release,
  `FormationPlot` resolves the final pointer position using the current scale, heading and
  snapping settings, even if no redraw occurred. A valid drop updates `EditableStation`
  directly. Losing capture discards the temporary move.

`StationHighlight` reuses the selected marker's projected position for the dashed guides.
The two-line readout uses the selected-frame coordinates before conversion to floats, not
screen pixels. `StationMarker` temporarily displays the drag target instead of the last valid
`StationPreview` coordinates during capture. Overlapping grid labels return when the selection
moves or clears. None of these display values are used to issue orders. Bow-relative port
bearings use a negative sign in the readout and station list. The field accepts full-circle
input and converts it on focus loss, retaining the precise target. Grid bearings and leader
headings stay unsigned.

`EditableStation` refreshes its preview before notifying the numeric row and plot of manual
edits. Live bearing text changes refresh the row without signalling a manual edit.

### Generated positions

`GeneratorPanel` reads the reference and follower availability from the shared editing session.
The live editor binds `LiveFormationSession.TryGenerateLayout` as the generation callback, so
requests still pass through live validation. Reloading disconnects both bindings before
clearing parameter fields, which can move focus synchronously. Closing only disconnects
the bindings so the generator does not move focus into a closing window.

`GeneratorPanel` subscribes to changes only after the selected panel has populated its fields.
Selecting a pattern (including reselecting it) or changing a parameter requests a complete
new layout. `GeneratorFields` reuses station number parsing. Each panel calls a typed Core
generator.
Only successfully accepted parameter values may be remembered across windows, never controls
or pending coordinates.

With no editable followers, Generate disables the selector and parameters and shows a notice
on the tab. This does not create a validation error or prevent a rename. Live polling restores
controls when a follower unlocks without regenerating or clearing existing errors. The same
rule applies if the last follower locks between a poll and a generation request.

`LiveFormationSession.TryGenerateLayout` refreshes eligibility and passes the number of eligible
followers to the calculation. The returned
[GeneratedLayout](../src/Core/Generators/GeneratedLayout.cs) contains ordered targets or an
error. The live session revalidates the same ships and stations. `FormationSession.TrySetLayout`
checks the ordered participants against the editable stations, then `CoordinateDraft.TrySetTargets`
checks the count and every position before changing any draft. The session refreshes all
affected previews before notifying rows and finally the plot.
Manual changes edit those same drafts; they require no generator state or special order path.

[CircleGenerator](../src/Core/Generators/CircleGenerator.cs) places the first eligible follower
at the start bearing in the selected reference. Each following bearing is offset from the start
by its zero-based index times one turn divided by the eligible count, clockwise or
counterclockwise. The leader stays at the centre. Neither heading nor snapping enters this
calculation. `CirclePanel` remembers only the last accepted direction, radius and start bearing.

[ArcGenerator](../src/Core/Generators/ArcGenerator.cs) uses a centre bearing and total width.
A lone follower sits at the centre bearing. Otherwise the endpoints are included, giving one
fewer interval than followers. Reversing direction reverses station order only. A width of
0° or 360° would put both endpoints at the same bearing and is rejected.

[LinearLayout](../src/Core/Generators/LinearLayout.cs) measures spacing along each wing from
its leader, with the first eligible follower nearest. Line Ahead places followers astern or
ahead according to leader position. Line Abreast extends away from an end leader or alternates
sides around a centred leader. The selected first side gets the extra follower for odd counts.
Only the longer wing determines whether spacing would exceed the 200 NM range limit.

Echelon measures inclination aft from the front line, not from astern. The bearing is
`270° − angle` to port or `90° + angle` to starboard, in the selected reference. At 0° the
ships are abreast; at 90° they are directly astern. Angle never changes spacing.

[VicGenerator](../src/Core/Generators/VicGenerator.cs) uses the same front line and alternates
wings like centred Line Abreast. Leader last reflects both wings forward without swapping
sides. A zero angle places followers abreast; 90° would overlap the two wings and is rejected.

Like station fields, numeric parameters update the preview while typing and call
`FormationPlot.ExpandAfterEdit` on focus loss. A pattern click or dropdown change completes
an edit immediately. None of these actions shrinks the plot or resets manual zoom.

Invalid input retains the last valid previews. The shared Apply command rejects a generator
error on either tab, even for a pending rename. Successful Apply and Revert clear selection
and errors without switching tabs. Apply never regenerates a layout.

### Precision and display
`CoordinateDraft.TrySetTarget` accepts both coordinates together at full precision. Invalid
input leaves the draft unchanged. Editing one field later preserves the other coordinate's
precision, even when the displayed text is rounded.
Noesis can raise `TextChanged` synchronously when the editor fills in the fields, so `StationRow`
guards those writes. Neither path writes the native `StationViewModel.X` or `.Z` properties:
each setter can independently commit a live station change.

### Coordinates and bearing references

[Polar](../src/Core/Polar.cs) converts horizontal station vectors using 27.559496 Unity units
per nautical mile. Bearings increase clockwise. `UnitFormation.RotateStationsAroundLeader`
identifies how Sea Power interprets stored coordinates:

| Stored reference | X | Z | Grid bearing |
| --- | --- | --- | --- |
| Grid north (`false`) | East | North | Stored bearing |
| Relative to bow (`true`) | Starboard | Ahead | Stored bearing plus leader heading |

The plot stays north-up. Screen Y increases downwards, so north projects to negative Y.
For example, with the leader heading 090°, a station directly ahead appears to the right.
Dragging to the right in that frame produces a bow-relative bearing of 000°, not 090°.
The selected reference can differ from the stored reference until Apply.

## Applying changes

1. `FormationEditor.Apply` checks the [name draft](../src/Core/Editing/FormationNameDraft.cs) for a
   blank or conflicting rename. A rename alone does not require any station orders.
2. [StationOrderService.TryApply](../src/Live/StationOrderService.cs) rechecks the menu target,
   command eligibility, leader and original storage frame. It samples heading once for the
   batch, revalidates affected stations and resolves their drafts again. It never uses the cached
   preview as an order. All orders must pass validation before the first is issued.
3. For ordinary edits, only changed follower targets receive orders. For a reference change,
   unedited stations keep their grid positions at the sampled heading. Locked followers or
   vacant stations block the change. The service sets `RotateStationsAroundLeader` and reissues
   every follower's order because each existing navigation task retains its original mode.
4. `UnitFormation.ChangeStationPosition` replaces the ship's waypoints with a moving relative
   target. The service preserves the vertical component and passes `setStationHeight: false`.
   Calls are sequential: validation prevents a bad draft from starting the batch, but a runtime
   failure cannot roll back orders Sea Power has already accepted.
5. After successful station processing, the editor writes any changed `UnitFormation.Name` and
   reloads the assignments. **Revert** only reloads live state; it cannot undo issued orders.

Sea Power handles collision avoidance, station keeping and persistence, including rounding on
save. The mission editor uses a different geographic position writer. Do not route mission
edits through this live order service or patch shared navigation methods for editor behaviour.

## When Sea Power changes

Check the two menu signatures and item structure, Noesis window resources, input routing,
station eligibility, coordinate conventions and waypoint behaviour against the new build.
The [standalone tests](../tests/) cover domain logic, not the native UI or navigation. Verify
both menu paths and the effect of Apply in a live mission before claiming compatibility.

For campaign compatibility, check the [integration points](#sea-power-integration-points)
against the new build. Use a disposable campaign to verify both commands where available,
ship names and classes, and a non-north heading. Open two forces and confirm only the newest
window can edit. Check one notification per changed layout and none on invalid input or
closing an unfinished field. Reload the campaign and start the mission to verify positions;
a successful callback alone does not establish persistence.
