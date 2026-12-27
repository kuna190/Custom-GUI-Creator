# Custom GUI Creator · English user guide

[Downloads](https://github.com/kuna190/Custom-GUI-Creator/releases/tag/v1.3.0) · [Home](../README.md) · [Building from source](build.md)

## 1. Choose what to install

The editor requires 64-bit Windows 10 or 11, .NET Framework 4.8 and the Windows media components. Run the EXE from a normal folder. The editor includes all ten Fabric JARs and exports the matching one when needed. You only need FFmpeg to run the developer tests.

Click the **Java 1.21.10** menu at the top of the editor. Choose the exact game version shown in your launcher before exporting. This one choice applies to every layout in your project. The editor sets the ZIP metadata and JAR name automatically.

| Minecraft Java versions | Runtime for the game |
| --- | --- |
| 1.20.1 and 1.20.4 | Java 17 or later |
| 1.20.6, 1.21, 1.21.1, 1.21.4, 1.21.5, 1.21.8, 1.21.10 and 1.21.11 | Java 21 or later |

Use **Fabric Loader** for features that require a mod. The integration tests use Loader 0.19.3. Fabric API is optional. [Download a matching JAR](../README.md#downloads) or extract one using **Installation → Save mod JAR**. For example, exporting an animated 27-slot chest for **Java 1.21.4** produces `CustomGUI-chest_3-1.21.4.zip` and `Custom-GUI-Creator-1.3.0-Fabric-1.21.4.jar`. Switch versions and export again to make another pair with the same edits.

| Desired effect | Resource pack ZIP | Client mod JAR |
| --- | --- | --- |
| Still image on a screen with a separate background texture | Required | Optional |
| Shared texture sheets in 1.20.1, including inventory, furnace and trading | Required | Required |
| Animated GIF or video loop | Required | Required for playback |
| Any specific chest size, including a still image | Required | Required |
| Leave the original 2 × 2 crafting area visible inside a customized inventory | Required | Required |

Without the mod, a regular animated screen shows its first frame. Chest layouts, shared sheets in 1.20.1 and the preserved crafting region use a separate drawing path. They need the mod even for still backgrounds.

## 2. Install a pack in the correct instance

1. Close the game. With Prism Launcher, right-click the instance you play and open its Minecraft folder. Look for `mods` and `resourcepacks` beside `options.txt`. With another launcher, open the game directory for the profile you actually use.
2. Place the exported ZIP in `resourcepacks` and leave it zipped. For a first test on 1.21.10, use `Custom-GUI-Chest-27-1.21.10.zip` from the release. On any other supported version, export the built-in lake with just **Chest · 27 slots** checked.
3. Put the JAR whose filename ends with your exact game version into `mods` when needed. Move any older Kadr or duplicate Custom GUI Creator JAR outside that folder. One matching JAR plays all your packs in that instance.
4. Launch the Fabric profile. Open **Options → Resource Packs**, enable your ZIP and move it above packs changing the same screens. Disable older experiments if you want their changes to disappear. Click **Done**.
5. For the sample, open a single chest in Survival. The lake should move behind the slots. Compare it with a double chest and a crafting table, which should retain their previous appearance.

The Windows EXE is an editing tool. Keep it outside the game folders. The **Source code** archives on GitHub are for developers.

## 3. Work with independent screens

All layouts begin unchecked. Minecraft 1.20.1 has 33 available layouts. All other supported versions have 34. The editor displays a draft for the current layout, including an animated example if you have not selected a file.

| Editor control | Action |
| --- | --- |
| **Java** version menu | Choose the Minecraft release for the entire project. |
| **Layouts** | Open the layout list in a narrow window. |
| **Search layouts…** | Search names, groups or internal IDs such as `chest_3` and `crafting_table`. |
| **Add to ZIP** / **In ZIP** | Include or exclude the current layout. The checkbox beside its name does the same thing. |
| **Selected only** | Show only the layouts included in the export. |
| **Uncheck all** | Clear the selection while retaining each draft. |
| **Add media** | Choose a local image, GIF or video. You can also drag a file into the editor. |
| **Reset** | Reset editing controls on the current layout. Other layouts keep their settings. |
| **Export ZIP** | Save one pack containing the checked layouts. |

**Example with three screens.** Check **Chest · 27 slots** and load a GIF. Check **Furnace** and load a JPG. Click **Crafting table** to preview it and leave its checkbox empty. The counter should read **2 / 34** or **2 / 33** on Minecraft 1.20.1. Switch between the chest and furnace to check their independent settings, then export. Crafting remains controlled by the game and your other packs.

### Keep crafting unchanged

There are three independent controls.

- **Crafting table** is the 3 × 3 workstation. Leave it unchecked to preserve it.
- **Inventory → 2 × 2 grid → Keep original** keeps the in-game 2 × 2 area from the underlying pack while changing the rest of the player inventory. The grey rectangle in the editor is an approximation. Select **Custom** to use the editor’s slots instead.
- **Recipe book** controls the background behind the list of recipes. Leave it unchecked to preserve the original panel.

## 4. Crop and style the background

| Control | Effect |
| --- | --- |
| **Fill** | Fill the screen while keeping the aspect ratio. Excess edges are cropped. |
| **Fit** | Fit the whole image. Empty margins can appear. |
| **Stretch** | Stretch to the exact layout dimensions. |
| **Zoom** | Zoom from 20% to 400%. The mouse wheel also adjusts zoom. |
| **Center** | Center the image. You can drag the preview to reposition it or double-click to center it. |
| **Sharp pixels** | Use nearest-neighbor scaling for pixel art. |
| **Slots** and **Slot opacity** | Choose an outline color and adjust slot shading. |
| **Darken background** | Darken the image without changing the original file. |
| **Light label backgrounds** | Toggle the pale strips under labels on layouts that have them. |
| **Player** | Toggle the player silhouette in the editor preview. The game draws the actual player. |

Text, items, progress indicators and buttons come from Minecraft. The preview approximates their positions. Check label contrast in your game language, especially after hiding the label strips.

## 5. Trim a loop or freeze a frame

PNG, JPG, animated GIF and MP4 with H.264 are good starting points. Support for MOV, M4V, AVI, MKV, WMV and WebM depends on installed Windows codecs. The pack contains no audio.

1. Click **Trim** or press **Ctrl+T**. The purple slider covers the full file, including material beyond the first twelve seconds.
2. Scrub to the desired start and click **Set start**. Move to the end and click **Set end**. Alternatively drag the green handles or the middle of the selected range. Numeric fields accept seconds with either a comma or a decimal point.
3. Select up to **12 seconds of source footage**. For example, enter `15` and `21.5` for a 6.5-second section. Click **Apply trim** to preview the new loop or **Cancel** to keep the previous selection. The original file stays unchanged.
4. Adjust **Speed** from 0.25× to 4×. Six seconds at 2× gives a three-second loop. Six seconds at 0.5× gives a twelve-second loop.
5. To make a still image, scrub the playback bar to a frame and check **Single frame**.

![Trim panel with a purple playhead and a green selection between the two markers](trim.png)

Start with **2×** quality and **15 FPS**. The editor offers 1× to 4× resolution and 5, 10, 15, 20 or 30 FPS. The pixel dimensions refer to the layout itself. The memory estimate is for decoded texture pages, so it may be much larger than the ZIP. If the editor reduces the actual FPS, shorten the loop or reduce the resolution. Several animated screens can add to the total graphics memory used in a play session.

## 6. Save and reopen a project

Use **Save project** to save a `.kadr` file. Use **Open project** to return to it. In a narrow window the labels may shorten to **Save** and **Open**.

Version 1.3 saves your chosen Minecraft version. Older 1.2 projects open at 1.21.10. Use a new filename if you want to keep a copy for the older editor.

The project records paths, selections, playback positions and settings for both checked and unchecked layouts. Keep the original media at those paths. If you move a file, restore it before opening the corresponding screen. For sharing, send the exported ZIP and the appropriate mod link. Project files contain local paths and do not bundle the source media.

## Supported layouts

The Crafter is unavailable in 1.20.1. If you switch to 1.20.1, its checkbox is disabled and the ZIP skips that layout. Switch back to restore its selection and edits. The **Uncheck all** button clears your selection across versions.

| Group | Layouts | Count |
| --- | --- | ---: |
| Player | Survival inventory | 1 |
| Chest | 9, 18, 27, 36, 45 and 54 slots | 6 |
| Other storage | Shulker box, hopper, dispenser/dropper, crafter | 4 |
| Workstations | Crafting table, furnace, blast furnace, smoker, anvil, brewing stand, smithing table, enchanting table, grindstone, stonecutter, cartography table, loom | 12 |
| Other containers | Beacon, merchant, mount inventory | 3 |
| Creative | Items, search, player inventory | 3 |
| Additional | Recipe book, book, advancement frame, game mode switcher, demo window | 5 |
| **Total** | | **34** |

Screens using the same Minecraft layout share its background. This includes barrels, Ender Chests and server menus using 9 × 3 slots, as well as dispensers and droppers. The editor does not distinguish containers by title or world position. The HUD, main menu and arbitrary modded screens are outside these templates. The editor changes appearance only. It adds no crafting recipes, clickable server actions or inventory slots.

## Keyboard shortcuts

| Where | Keys | Action |
| --- | --- | --- |
| Editor | Ctrl+O / Ctrl+S | Open media / export ZIP |
| Editor | Space / Ctrl+T | Play or pause / open trim panel |
| Editor | F1 | Installation help and separate JAR export |
| Trim panel | I / O | Mark the start / end |
| Trim panel | Left / Right | Move 0.1 seconds |
| Trim panel | Shift + Left / Right | Move one second |
| Trim panel | Enter / Escape | Apply / cancel |

## Troubleshooting

| Symptom | What to check |
| --- | --- |
| The game reports an incompatible pack or mod | Check the top-bar version against your launcher. Export again and replace the old ZIP and JAR in the same instance. |
| Export button is disabled | Check at least one layout. Selecting a name only opens its editor. |
| ZIP is missing from Minecraft | Check the instance’s `resourcepacks` folder. Open the ZIP and look for `pack.mcmeta` at its root. |
| A chest is unchanged or animation is frozen | Check the exact game version, Fabric profile, single mod JAR and pack order. Verify **Single frame** is off and the selected chest size matches. |
| An unchecked screen still has an old background | Disable earlier packs. Unchecked layouts are omitted from the new ZIP, so lower packs can still supply them. |
| Duplicate mod ID `kadr_inventory` | Remove the older JAR from the instance and relaunch with a single copy. |
| The editor reports a different mod in the export directory | Export into a new empty folder. The editor protects an existing JAR with different contents. |
| Video cannot be opened | Try H.264 MP4 or GIF. On Windows N, check that the Media Feature Pack is installed. |
| Playback is choppy or memory usage is high | Reduce quality to 1× or 2×, shorten the clip and try 10–15 FPS. |

If a problem persists, open a [GitHub issue](https://github.com/kuna190/Custom-GUI-Creator/issues) with the layout, game and loader versions, media format, steps and expected result. Remove personal paths and account details from screenshots or logs.
