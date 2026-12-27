# Building Custom GUI Creator 1.2.0

[Home](../README.md) · [User guide](guide.md)

This project builds on Windows x64. The desktop editor is written in C# with WPF and .NET Framework 4.8. The client mod uses Java 21 and Fabric intermediary names for Minecraft 1.21.10. The build reuses local Prism Launcher libraries. Minecraft binaries are not included in this repository.

## Prepare a development machine

1. Install Git, a .NET SDK with Roslyn (8 or newer), .NET Framework 4.8 and JDK 21. The scripts use the .NET SDK under `C:\Program Files\dotnet\sdk` and framework assemblies under `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319`.
2. In Prism Launcher, create or select a Minecraft Java 1.21.10 instance with Fabric Loader 0.19.3. Launch it once and close it. This creates the remapped client and caches the libraries needed to compile.
3. For the media tests, install FFmpeg with H.264 encoding support. Either put `ffmpeg.exe` on PATH or pass its location to the test scripts. The editor uses Windows media components at runtime.
4. Open PowerShell in the directory where you want the source checkout.

```powershell
git clone https://github.com/kuna190/Custom-GUI-Creator.git
Set-Location Custom-GUI-Creator
$root = (Get-Location).Path
& "$root\src\build.ps1"
Set-Location $root
```

The build produces `build\Custom-GUI-Creator.exe` and `build\Custom-GUI-Creator-1.2.0-Fabric-1.21.10.jar`. It compiles the Fabric mod first, generates the icon and embeds both files, the GUI definitions and the XAML in the executable.

## Specify a custom installation

If detection fails, identify the remapped client for the exact Minecraft version. Replace the JDK directory and instance name below with your own paths.

```powershell
$root = (Get-Location).Path
$prism = Join-Path $env:APPDATA 'PrismLauncher'
$jdk = 'C:\Program Files\Java\jdk-21'
$client = Join-Path $prism 'instances\MyInstance\minecraft\.fabric\remappedJars\minecraft-1.21.10-0.19.3\client-intermediary.jar'
Test-Path -LiteralPath $client
& "$root\src\build.ps1" -Prism $prism -Jdk $jdk -Client $client
Set-Location $root
```

Use `-OnlyMod` to build just the JAR. Use `-SkipMod` to rebuild only the EXE when the correct JAR already exists in `build`. After changes to Java or `src/gui.txt`, run the full build so the embedded JAR matches the editor.

## Run the tests

Start from the repository root after a full build. The scripts change the current directory internally, so the commands use absolute script paths. The test output stays in `check` and `build`.

```powershell
$root = (Get-Location).Path
$ffmpeg = (Get-Command ffmpeg.exe).Source
& "$root\src\tests\test.ps1" -FFmpeg $ffmpeg
& "$root\src\tests\exe.ps1" -FFmpeg $ffmpeg
& "$root\src\tests\fabric.ps1"
Set-Location $root
```

For custom paths, pass `-Jdk $jdk` to `test.ps1` and `-Jdk $jdk -Prism $prism -Client $client` to `fabric.ps1`. The Fabric check expects the 0.19.3 metadata and libraries cached by Prism Launcher.

| Script | Checks |
| --- | --- |
| `test.ps1` | Generates media samples, renders WPF previews, checks export selection, project round trips, cancellation, frame mapping and all 34 layouts. |
| `exe.ps1` | Exercises controls in the compiled EXE, including image, GIF and movie import, clip selection past 12 seconds and independent per-screen settings. |
| `fabric.ps1` | Loads the mixin in a separate test folder and checks resource selection, chest slices, the preserved crafting region and pack priority. |

The tests do not join a server or render a live world. For a manual smoke test, install the JAR and `check\Custom-GUI-Chest-27.zip` in a test instance. Open a single chest, double chest, crafting table and player inventory. Only the 9 × 3 layout should animate. Repeat with an inventory export using **Keep original** to check the original 2 × 2 area.

## Source map

| Path | Responsibility |
| --- | --- |
| `src/Studio.xaml`, `src/Studio.cs`, `src/Workspace.cs` | WPF editor, layout selection and independent drafts |
| `src/Media.cs`, `src/Video.cs`, `src/Trim.cs` | Image and video decoding, seeking and trimming |
| `src/Engine.cs`, `src/GuiLayout.cs`, `src/gui.txt` | Preview drawing, slot geometry, dimensions and frame budgets |
| `src/Pack.cs`, `src/Project.cs` | ZIP export, mod extraction and local project serialization |
| `src/mod` | Client-side Fabric mod and mixin |
| `src/tests` | C# and Java checks and their PowerShell runners |

The shared `gui.txt` table contains the layout ID, display name, group, texture path, visible dimensions and optional texture dimensions and UV offsets. IDs, the `kadr` resource namespace and the `kadr_inventory` mod ID are kept stable to support old packs. When changing a layout, check its actual draw call and slot positions for the target game version, then update the editor, client and tests together.

Do not commit build folders, remapped game files, local projects or third-party media. Publish only editor binaries built from the tagged source and example material you have the right to distribute.
