# Controller cursor (pre-release)
 
Use the Slendytubbies > Pre-release menu in Unity to enable or disable the
SL_PRERELEASE scripting symbol for Windows and PS3. Restart the build after
changing the symbol so Unity recompiles. Normal builds should leave it disabled.

Press Select five times quickly to toggle the cursor. Move it with the right
stick or D-pad. L2 and R2 click. Controller button and axis mappings should be
verified on the target hardware. Unity's Input Manager is populated when the
pre-release mode is enabled.

For a PS3 pre-release export, select PS3, enable the mode, restart Unity, set
SL_PRERELEASE_OUTPUT to an absolute output path and run PreReleaseExport.PS3
in batch mode. Disable the mode after exporting. The build requires the
appropriate Unity PS3 development environment.
