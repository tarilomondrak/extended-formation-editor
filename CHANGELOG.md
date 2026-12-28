# Changelog

## Unreleased

- **Added:** Use Generate to arrange editable followers in Line Ahead, Line Abreast, Echelon, Vic, Circle or Arc formations, then adjust individual stations before applying.
- **Fixed:** Typing a minus sign with the numeric keypad in an editor field no longer zooms the camera out.
- **Changed:** Selected text now uses the same cyan highlight as the formation buttons.
- **Changed:** Generate controls are disabled when no followers are editable. You can still rename the formation.
- **Fixed:** An invalid generated bearing now reports a bearing error instead of a range error.
- **Fixed:** The editor now warns when the formation or leader changes and pauses editing until you reload with Revert or close the window.
- **Fixed:** Locked markers no longer block clicks on editable ships underneath them.
- **Fixed:** Moving between Generate fields no longer clears the selected ship’s plot guides.
- **Fixed:** Dragging back to the exact starting point now shows the original station position before release, even with snapping enabled.

## 1.1.0 - 2026-12-27

- **Added:** Zoom with the mouse wheel or − and + buttons. Reset Zoom fits the formation without discarding edits.
- **Added:** Select a station to see cyan guides and a live bearing and range readout.
- **Changed:** In Relative to bow, bearing lines turn with the leader and port bearings appear as negative angles.
- **Changed:** The grid follows snap settings, with dashed lines on dense grids and longer lines for the four main directions.
- **Fixed:** Range snapping keeps at least two targets available by expanding the plot or reducing the step as you zoom in.

## 1.0.1 - 2026-12-25

- **Changed:** Updated the internal plugin ID to match the GitHub repository.

## 1.0.0 - 2026-12-25

- **Added:** View assigned stations, ship names and leader heading on a north-up formation plot.
- **Added:** Drag stations into position or type exact bearings and ranges.
- **Added:** Snap to bearing and range increments while dragging.
- **Added:** Choose whether stations rotate with the leader or keep their grid bearings.
- **Added:** Preview multiple station edits and apply or discard them together.
- **Added:** Rename formations and view their maximum speed.
