# Changelog

## Unreleased

- **Added:** Edit campaign formations with draggable stations, bow-relative coordinates and all six generators. Completed changes save automatically through Sea Power. Only the newest formation window is editable.
- **Added:** Zoom in to a 0.2 or 0.1 NM plot radius in both editors when snapping is off and all stations fit.
- **Changed:** The plot and station list show ranges below 1 NM to two decimal places in both editors.
- **Added:** New campaign formation windows remember the last snapping settings until game exit, independently of the live editor.
- **Fixed:** Campaign plot markers show ship names instead of type abbreviations such as DDG or FF. The station list now shows each ship’s class when available.
- **Fixed:** The campaign preview now uses the same divider between the plot and station list as the live editor.
- **Added:** Press Enter to finish editing a station coordinate or generator setting without issuing orders.
- **Fixed:** Tab and Shift+Tab now leave the only editable numeric field, so the plot can expand after changing Line Ahead or Line Abreast spacing.
- **Fixed:** Leaving an editor field with Tab or Enter no longer toggles the map or takes a screenshot.

## 1.2.0 - 2026-12-28

- **Added:** Use Generate to arrange editable followers in Line Ahead, Line Abreast, Echelon, Vic, Circle or Arc formations.
- **Changed:** Selected text now uses a clearer cyan highlight.
- **Fixed:** Typing a minus sign with the numeric keypad in an editor field no longer zooms the camera out.
- **Fixed:** The editor now warns when the formation or leader changes and pauses editing until you reload with Revert or close the window.
- **Fixed:** Locked markers no longer block clicks on editable ships underneath them.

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
