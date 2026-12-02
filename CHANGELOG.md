# Changelog
## [1.5.0] - 02.12.2026

### Added

 - The shortcut now works in the Game view during Play mode: hover a UI element in the running game and press it to list everything under the cursor. Each element is tested with its own canvas camera, so Screen Space - Overlay and Screen Space - Camera canvases both match what the Game view shows. Requires the legacy Input Manager (Active Input Handling set to "Input Manager (Old)" or "Both").
 - Hovering an element in the selector list during Play mode highlights it directly in the Game view
 - Eye button on every list row: selects the element, switches the Scene view to 2D and frames it

### Changed

 - Highlight colors are cached instead of being read from EditorPrefs and parsed from JSON on every repaint

### Fixed

 - Elements in Play mode no longer appear twice in the list when they come from a scene that is not in Build Settings (e.g. loaded through Addressables) or from nested canvases
 - Hidden objects are no longer listed

## [1.4.0] - 17.06.2026

### Added

 - Auto-focus the search field when the window opens with found elements, so you can filter immediately. Can be toggled off via the new "Focus Search On Open" setting (default on).

## [1.3.0] - 16.06.2026

### Fixed

 - Detection now works in a prefab stage after a domain reload (the candidate list is rebuilt at detection time instead of only on editor events)
 - Click offset on scaled displays is resolved - macOS Retina and Windows display scaling, e.g. 125% (the mouse position is converted with `HandleUtility.GUIPointToScreenPixelCoordinate` to match the camera's pixel space)
 - The right-click "UI Highlight" context menu now searches where the right-click was initiated instead of where the menu item was clicked

### Changed

 - Moved all types into the `UIElementHighlighterTool.Editor` namespace and added an Editor assembly definition (faster, isolated compiles and no global-namespace collisions)
 - Cached GUI styles, button textures and the shortcut binding to remove per-frame/per-event allocations
 - Window event subscriptions moved to `OnEnable`/`OnDisable` to prevent duplicate handlers
 - Removed dead code (unused using directive, no-op attribute, commented-out UI)

## [1.2.1] - 15.06.2026

### Fixed

 - Ignored layers no longer get wiped when changing other settings (EditorPrefs key mismatch)
 - Fixed texture leak in the settings window
 - Fixed hierarchy ordering for parents with more than 9 children

## [1.2.0] - 23.10.2025

### Added
 - Separators per scenes

### Fixed
 - Fixed listing items form canvas from which PrefabStage was opened.


## [1.1.0] - 24.06.2025

### Added

- Search bar for filtering objects by name/components

## [1.0.0] - 09.04.2025

### Changed

-   Refactored code and got it ready to release!

## [0.3.4] - 04.04.2025

### Fixed

-   Fixed logo in settings window

## [0.3.3] - 04.04.2025

### Added

-   Welcome Screen on first run (install)

## [0.3.2] - 04.04.2025

### Changed

-   Changed folder structure of project

## [0.3.1] - 04.04.2025

### Fixed

-   Fixed logo in settings window

## [0.3.0] - 04.04.2025

### Added

-   "Unity 6 context menu option when right clicking in Scene window"
-   "Ability to set shortcut which will run extension's logic on mouse position (default is set to "H" key). Shortcut can be combination of CTRL/SHIFT/ALT + Keybind/Mousebind"

## [0.2.3] - 25.04.2024

### Added

-   "Ability to set if you want to close the selector window upon selecting an element from it"

## [0.2.2] - 05.04.2024

### Updated

-   "Show only active elements" now hides children of disabled objects too

## [0.2.1] - 05.04.2024

### Added

Settings Window

-   "Select Component" option in settings, let's you filter items with this component (default to RectTransform)

### Fixed

-   Error when the extension tried to create GUIStyle outside OnGUI method

## [0.2.0] - 09.03.2024

### Added

Settings Window

-   Added option to enable/disable the extension in settings menu

Selection Window

-   Added information about element if its active or inactive
-   Added option to filter only active elements

### Changed

-   Changed checking of when should extension run the element detection script. (Was on Right Click DOWN, now its on Right Click UP + no dragging)

### Fixed

-   Fixed error when unity wanted to create .meta file but couldn't
-   Fixed error when user deleted an element from hierarchy that was shown in selection window

## [0.1.1] - 04.03.2024

### Fixed

-   Fixed issue when the extension couldn't list found elements after closing prefab view.
