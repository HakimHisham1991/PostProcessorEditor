Current version: 1.3.2

# PostProcessorEditor

Offline desktop editor for NX-style post processors. Open a `.pui` project and it loads the linked definition, event handler, dialog layout, and user-event files from the same folder. Kinematic and simulation values written in the project update the first live quoted `set` declaration in the event handler on save. Later overrides and commented examples stay untouched, matching Post Builder.

The program does not need a network connection and does not need .NET installed when you run the portable executable.

## Run

`release\PostProcessorEditor.exe`

You can also drop a `.pui` file on the window, pass a `.pui` path on the command line, or pick one from the recent list. File, Close File drops the open project from memory, including the definition, event handler, dialog layout, and user-event files. Settings are written to `PostProcessorEditor.settings.json` beside the executable.

## What you can edit

- Post Properties (description, machine details, controller, and history), listing switches, Machine Tool pages (General Parameters, Fourth Axis, Fifth Axis) with a persistent Display Machine diagram, and simulation variables
- In Configure Rotary Axis, select `Other` as the plane of rotation to edit that axis's I/J/K plane normal vector.
- Formats, addresses, block templates, and the master word sequence
- G-code and M-code maps, the `mom_sys_*` code numbers stored in the event handler, and MOM system word values
- Program & Toolpath groups for program and operation start/end, machine control, motion, canned cycles, and miscellaneous events; word summary, word sequencing, custom commands, linked-post mappings, and macro records
- Full program sequence, raw cycle events, event execution, and the event interface under Source
- Tcl procedures, CDL user events, and the `.pb` dialog layout
- The definition, event handler, and project files as text

New posts can be a 3-axis, 4-axis, or 5-axis mill, a lathe, or a 2-axis or 4-axis wire EDM post. New from template copies an existing project and retargets its file names. Each save copies the current post into the next folder beside it, named like `Mazak_3Axis_V2_backup001`. The `.pui`, `.def`, `.tcl`, and `.cdl` file names inside that folder stay the same.

## Build

```
dotnet build PostProcessorEditor.slnx
dotnet run --project src/PostProcessorEditor.Tests
dotnet publish src/PostProcessorEditor.App/PostProcessorEditor.App.csproj -p:PublishProfile=Portable
```
