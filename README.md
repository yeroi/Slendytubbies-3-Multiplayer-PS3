# Slendytubbies III Multiplayer

<!-- sl-downloads -->
## Download latest version · v1.0.0

**[PC · Windows x64 (ZIP)](https://github.com/yeroi/Slendytubbies-3-Multiplayer-PS3/releases/download/v1.0.0/Slendytubbies-3-Multiplayer-PS3-v1.0.0-Win64.zip)**  |  **[PS3 · Signed PKG](https://github.com/yeroi/Slendytubbies-3-Multiplayer-PS3/releases/download/v1.0.0/Slendytubbies-3-Multiplayer-PS3-v1.0.0-Unity-PS3-repack-20261227-223834_SIGNED.pkg)**

The signed link points to the latest repack of the same version. Earlier packages remain available in the release assets.

[All release files](https://github.com/yeroi/Slendytubbies-3-Multiplayer-PS3/releases/latest) · [Changelog](CHANGELOG.md)
<!-- /sl-downloads -->

Community project for PlayStation 3 and Windows x64. This is an experimental port, not an official release.

## Play

Extract the entire Windows ZIP before launching the game. On PS3, installing a package with the same title ID may replace an existing installation. Console startup and cross-platform play still need verification.

## Open in Unity

1. Download **Source code (zip)** from the release or clone the repository.
2. Extract it and open the directory containing **Assets** and **ProjectSettings** with Unity **5.4.0b3**. Let Unity rebuild its Library on the first launch.
3. In Build Settings, open the first enabled scene and switch to the Windows standalone target for local play. Preserve the scene order and the included .meta files.
4. PS3 builds require your own compatible platform module, SDK and local packaging configuration. Place your own DLCconfig.txt under Assets/PS3 Submission Package before exporting. Build output, temporary data and local credentials are excluded from the project.

### Local multiplayer

Press SELECT or F8 to open the LAN panel. Use the same edition and version on both devices on the same local network.

## Credits

Slendytubbies belongs to its respective owners. Controller prompts come from [Gamepad Prompt Asset Pack](https://github.com/AL2009man/Gamepad-Prompt-Asset-Pack) by Al. Lopez. The [MIT license](Assets/DS3-LICENSE.txt) applies to the icons only.
