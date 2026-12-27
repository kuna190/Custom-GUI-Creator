# Building Custom GUI Creator 1.3.0

[Home](../README.md) · [User guide](guide.md)

The Windows x64 editor uses C#, WPF and .NET Framework 4.8. The build compiles a separate Fabric mod against each supported Minecraft client and embeds the resulting ten JARs in the EXE. This repository does not distribute Minecraft binaries.

## Requirements

1. Install Git, a .NET SDK with Roslyn (8 or newer), .NET Framework 4.8 and JDK 21. The scripts use the .NET SDK under `C:\Program Files\dotnet\sdk` and framework assemblies under `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319`.
2. In Prism Launcher, create a Fabric instance for each version listed in [versions.txt](../src/versions.txt). Start each one once to populate the library cache and produce the `client-intermediary.jar` files. Use Loader 0.19.3 for the integration tests. Fabric API is unnecessary.
3. For the media tests, install FFmpeg with H.264 encoding support. The editor itself uses the Windows media components.

## Build from the repository root

```powershell
$root = (Get-Location).Path
& "$root\src\build.ps1"
Set-Location $root
```

Look for `build\Custom-GUI-Creator.exe` and the ten `Custom-GUI-Creator-1.3.0-Fabric-<version>.jar` files. Each mod includes exactly one renderer mixin and declares its target game and minimum Java runtime in `fabric.mod.json`. The two oldest versions compile for Java 17 and the rest compile for Java 21.

### Build a single mod or rebuild the editor

```powershell
$root = (Get-Location).Path
& "$root\src\build.ps1" -Game 1.21.4 -OnlyMod
Set-Location $root
```

Use `-OnlyMod` without `-Game` for every mod. Use `-SkipMod` for an editor-only rebuild with all ten current JARs already in `build`. After changing Java, the target table or the layout table, run a full build.

### Alternate paths

Pass `-Jdk` for a JDK 21 installation and `-Prism` for a different Prism data directory. Supply `-Clients` to look for version-specific compiled game dependencies before searching Prism instances. This example uses `D:\MC\clients\1.20.1\client-intermediary.jar` and the corresponding subfolders for the other versions.

```powershell
$root = (Get-Location).Path
& "$root\src\build.ps1" -Prism "D:\Prism" -Jdk "D:\Java\jdk-21" -Clients "D:\MC\clients"
Set-Location $root
```

## Run the tests

Use a fresh checkout or clean build directory. These tests write generated files into `check` and `build`. If you change a JAR, move the previous test output aside before rerunning. The exporter protects existing files with different contents.

```powershell
$root = (Get-Location).Path
$ffmpeg = (Get-Command ffmpeg.exe).Source
& "$root\src\tests\test.ps1" -FFmpeg $ffmpeg
& "$root\src\tests\exe.ps1" -FFmpeg $ffmpeg
& "$root\src\tests\fabric.ps1"
Set-Location $root
```

| Script | Checks |
| --- | --- |
| `test.ps1` | Renders WPF previews, generates sample media and packs, checks project migration, per-layout settings, cancellation and frame mapping, and compares each embedded JAR with the standalone build. |
| `exe.ps1` | Exercises controls in the compiled EXE, including all ten game versions, the Crafter restriction, switching back to a draft, importing media and trimming a movie past the first 12 seconds. |
| `fabric.ps1` | Loads each mixin in Fabric with its matching client and asks Minecraft to parse the exported ZIPs. Checks enabled layouts, chest slices, the original crafting area and still images. Also checks pack priority on 1.21.10. |

For a single integration test, pass `-Game 1.21.4` to `fabric.ps1`. The script accepts the same `-Jdk`, `-Prism` and `-Clients` options as the build. Use `-Java17` with the path to a Java 17 runtime to run the two oldest targets on that runtime. When supplying a standalone client cache for testing, place the original `client.jar` and a UTF-8 `classpath.txt` alongside each `client-intermediary.jar`. List the full paths of the matching Fabric Loader, intermediary mappings and game dependencies, one JAR per line. Without that file the script uses Prism metadata.

These checks do not render a live world. For a manual test, install the matching JAR and `check\targets\<version>\only-27.zip` in a test instance. Open a single chest, double chest, crafting table and player inventory. Only the 9 × 3 layout should animate. Repeat with `keep.zip` to check the original 2 × 2 area.

## Source map

| Path | Responsibility |
| --- | --- |
| `src/Studio.xaml`, `src/Studio.cs`, `src/Workspace.cs` | WPF editor, version picker, layout selection and independent drafts |
| `src/versions.txt`, `src/GameTarget.cs`, `src/Targets.ps1` | Game ID, pack format, Java runtime, renderer and optional shared texture sheets |
| `src/Media.cs`, `src/Video.cs`, `src/Trim.cs` | Image and video decoding, seeking and trimming |
| `src/Engine.cs`, `src/GuiLayout.cs`, `src/gui.txt` | Preview drawing, slot geometry, dimensions and frame budgets |
| `src/Pack.cs`, `src/Project.cs` | ZIP export, mod extraction and local project serialization |
| `src/mod` | Client playback, three renderer adapters and metadata templates |
| `src/tests` | Editor and client tests with PowerShell runners |

The shared layout table contains the ID, display name, group, texture path, visible dimensions and optional texture dimensions and UV offsets. The 1.20.1 build excludes the Crafter and maps trading to `villager2.png`. Layouts that share their sheet with game sprites use the client mod to preserve those sprites. Resource namespace `kadr` and mod ID `kadr_inventory` remain stable for existing packs.

Keep remapped game files, local projects and third-party media out of commits and releases.
