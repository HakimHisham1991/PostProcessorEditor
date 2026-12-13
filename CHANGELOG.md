# Changelog

## [1.3.2] - 2026-12-14

### Changed
- The Program & Toolpath sequence pages display and edit blocks and commands one per line. The post still stores each event as a single line.

## [1.3.1] - 2026-12-14

### Fixed
- Configure Rotary Axis preserves the `Other` plane and shows each custom 4th- or 5th-axis I/J/K normal in its own section. Saving updates the axis declarations in the project and event handler without rounding the components.

## [1.3.0] - 2026-12-14

### Added
- Program & Toolpath follows the Post Builder hierarchy. Program and Tool Path categories show their own events; changes stay within the selected sequence group.
- Added Word Summary, a filtered Custom Command editor, a linked-post mapping view, and a Macro source editor.

### Changed
- Moved the G-Code, M-Code, and Word Sequencing pages to Program & Toolpath. Full event and procedure editors remain under Source.
- New posts include Post Builder sequence group markers. Older ungrouped posts remain editable without rewriting their structure.

## [1.2.2] - 2026-12-14

### Changed
- The navigation shows Machine Tool with the active post's machine type, followed by Program & Tool Path and NC Data Definition.

## [1.2.1] - 2026-12-14

### Changed
- Renamed Information to Post Properties and matched the Post Builder layout: description, machine type, kinematics, output unit, controller and family, history, and Default / Restore. Existing raw metadata and file-link editors remain under Advanced properties.

## [1.2.0] - 2026-12-13

### Added
- Machine Tool pages use a 50:50 splitter with a persistent Display Machine diagram. The image is chosen from the Post Builder `mach_tool` set by kinematic type and axis leaders.

## [1.1.9] - 2026-12-13

### Changed
- Configure Rotary Axis shows Head and Table as read-only. Axis mount type is fixed when the post is created.

## [1.1.8] - 2026-12-13

### Changed
- Configure Rotary Axis matches the Post Builder dialog: both axes, feed and pivot, limit handling, linearization, and Default / Restore / OK / Cancel.

## [1.1.7] - 2026-12-13

### Changed
- Machine Tool kinematics follow the Post Builder layout: General Parameters, Fourth Axis, and Fifth Axis, with Configure, Default, and Restore.

## [1.1.6] - 2026-12-13

### Fixed
- Editing a kinematic value keeps the original indent and spacing on that `.tcl` and `.pui` line. Only the quoted value text changes.

## [1.1.5] - 2026-12-13

### Fixed
- Kinematic and simulation sync only updates the first live quoted declaration in the `.tcl`. Later overrides, commented examples, and unrelated `mom_sys_*` lines are left alone.

## [1.1.4] - 2026-12-13

### Fixed
- Saving kinematic, simulation, and literal MOM system values updates the matching quoted `set` lines in the `.tcl` event handler. Custom unquoted assignments and expression-based sets stay unchanged.

## [1.1.3] - 2026-12-13

### Added
- File, Close File clears the open project from memory. That includes the `.pui`, `.def`, `.tcl`, `.cdl`, and dialog layout. Unsaved edits are offered for saving first.

## [1.1.2] - 2026-12-13

### Fixed
- Saving the program sequence keeps each event in its group. Group markers such as operation start and operation end stay where Post Builder expects them.

## [1.1.1] - 2026-12-13

### Changed
- About shows the app name, the assembly version, and the MIT license.

## [1.1.0] - 2026-12-13

### Changed
- The executable icon is the CNC icon from `src/ICON/PostProcessorEditor.ico`, including the small size Explorer uses in details view.
- Each save copies the post into the next folder beside it (`Name_backup001`, `Name_backup002`, and so on). The `.pui`, `.def`, `.tcl`, and `.cdl` files keep their names.

## [1.0.0] - 2026-12-13

### Added
- Portable offline editor for NX-style post projects, including the definition, event handler, dialog layout, and user-event files.
- Editors for information, listing, kinematics, simulation, formats, addresses, blocks, word sequence, G and M codes, code numbers, word values, program sequence, cycles, events, procedures, and source text.
- New mill, lathe, and wire EDM posts, new-from-template, save, save as, backups, validation, a MOM variable browser, and recent projects.

[1.3.2]: https://github.com/compare/v1.3.1...v1.3.2
[1.3.1]: https://github.com/compare/v1.3.0...v1.3.1
[1.3.0]: https://github.com/compare/v1.2.2...v1.3.0
[1.2.2]: https://github.com/compare/v1.2.1...v1.2.2
[1.2.1]: https://github.com/compare/v1.2.0...v1.2.1
[1.2.0]: https://github.com/compare/v1.1.9...v1.2.0
[1.1.9]: https://github.com/compare/v1.1.8...v1.1.9
[1.1.8]: https://github.com/compare/v1.1.7...v1.1.8
[1.1.7]: https://github.com/compare/v1.1.6...v1.1.7
[1.1.6]: https://github.com/compare/v1.1.5...v1.1.6
[1.1.5]: https://github.com/compare/v1.1.4...v1.1.5
[1.1.4]: https://github.com/compare/v1.1.3...v1.1.4
[1.1.3]: https://github.com/compare/v1.1.2...v1.1.3
[1.1.2]: https://github.com/compare/v1.1.1...v1.1.2
[1.1.1]: https://github.com/compare/v1.1.0...v1.1.1
[1.1.0]: https://github.com/compare/v1.0.0...v1.1.0
[1.0.0]: https://github.com/compare/v0.0.0...v1.0.0
