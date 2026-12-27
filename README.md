# Custom GUI Creator

Give one Minecraft screen a moving background and leave the rest of the game alone. The Windows editor turns photos, animated GIFs and video clips into resource packs for **10 versions of Minecraft Java Edition**. Choose your version in the top bar. The editor includes all ten Fabric mods and exports just the one you need.

**[Download the Windows editor](https://github.com/kuna190/Custom-GUI-Creator/releases/download/v1.3.0/Custom-GUI-Creator.exe)** · [All release files](https://github.com/kuna190/Custom-GUI-Creator/releases/tag/v1.3.0) · [User guide](docs/guide.md) · [Build and test](docs/build.md)

![Custom GUI Creator 1.3 with the Minecraft version selector, a moonlit lake in the 27-slot chest and the export controls](docs/chest.png)

## Try it with one chest

1. Run `Custom-GUI-Creator.exe` on 64-bit Windows 10 or 11. In the top bar, click **Java 1.21.10** and choose the exact version you play.
2. Open **Layouts** if the sidebar is hidden. Check **Chest · 27 slots**. Clicking a name opens its editor. The checkbox controls whether it goes into the ZIP.
3. Keep the built-in moonlit lake or select **Add media**. For a movie, click **Trim** to select up to 12 seconds anywhere in the file.
4. Click **Export ZIP** and pick an output folder. Copy the resulting ZIP into `resourcepacks`. If a JAR appears next to it, close Minecraft and put that JAR into the same instance’s `mods` folder.
5. Start the matching Fabric profile. Enable the ZIP in **Options → Resource Packs** and move it above other GUI packs. Open a single chest, a double chest and a crafting table. Only the single chest layout should change.

A barrel, Ender Chest or server menu that uses the same 9 × 3 layout shares that background. Each of the six chest sizes has its own setting.

## Downloads

Most players only need **[Custom-GUI-Creator.exe](https://github.com/kuna190/Custom-GUI-Creator/releases/download/v1.3.0/Custom-GUI-Creator.exe)**. The editor works offline. You can also use **Installation → Save mod JAR** to extract the mod for your selected version.

The table below gives direct downloads for players who already have a pack. **Install only one mod per instance.** Each JAR needs Fabric Loader 0.16.0 or later. Fabric API is optional.

| Minecraft Java | Java runtime | Pack format | Layouts | Client download |
| --- | ---: | ---: | ---: | --- |
| 1.21.11 | 21+ | 75 | 34 | [Fabric 1.21.11 JAR](https://github.com/kuna190/Custom-GUI-Creator/releases/download/v1.3.0/Custom-GUI-Creator-1.3.0-Fabric-1.21.11.jar) |
| 1.21.10 | 21+ | 69 | 34 | [Fabric 1.21.10 JAR](https://github.com/kuna190/Custom-GUI-Creator/releases/download/v1.3.0/Custom-GUI-Creator-1.3.0-Fabric-1.21.10.jar) |
| 1.21.8 | 21+ | 64 | 34 | [Fabric 1.21.8 JAR](https://github.com/kuna190/Custom-GUI-Creator/releases/download/v1.3.0/Custom-GUI-Creator-1.3.0-Fabric-1.21.8.jar) |
| 1.21.5 | 21+ | 55 | 34 | [Fabric 1.21.5 JAR](https://github.com/kuna190/Custom-GUI-Creator/releases/download/v1.3.0/Custom-GUI-Creator-1.3.0-Fabric-1.21.5.jar) |
| 1.21.4 | 21+ | 46 | 34 | [Fabric 1.21.4 JAR](https://github.com/kuna190/Custom-GUI-Creator/releases/download/v1.3.0/Custom-GUI-Creator-1.3.0-Fabric-1.21.4.jar) |
| 1.21.1 | 21+ | 34 | 34 | [Fabric 1.21.1 JAR](https://github.com/kuna190/Custom-GUI-Creator/releases/download/v1.3.0/Custom-GUI-Creator-1.3.0-Fabric-1.21.1.jar) |
| 1.21 | 21+ | 34 | 34 | [Fabric 1.21 JAR](https://github.com/kuna190/Custom-GUI-Creator/releases/download/v1.3.0/Custom-GUI-Creator-1.3.0-Fabric-1.21.jar) |
| 1.20.6 | 21+ | 32 | 34 | [Fabric 1.20.6 JAR](https://github.com/kuna190/Custom-GUI-Creator/releases/download/v1.3.0/Custom-GUI-Creator-1.3.0-Fabric-1.20.6.jar) |
| 1.20.4 | 17+ | 22 | 34 | [Fabric 1.20.4 JAR](https://github.com/kuna190/Custom-GUI-Creator/releases/download/v1.3.0/Custom-GUI-Creator-1.3.0-Fabric-1.20.4.jar) |
| 1.20.1 | 17+ | 15 | 33 | [Fabric 1.20.1 JAR](https://github.com/kuna190/Custom-GUI-Creator/releases/download/v1.3.0/Custom-GUI-Creator-1.3.0-Fabric-1.20.1.jar) |

**Minecraft 1.20.1** has no Crafter. The editor keeps its draft and skips it during export. This version also stores buttons and progress bars on several background sheets. The editor supplies the mod for those layouts even when the background is a still image.

**Sample for 1.21.10** · [Custom-GUI-Chest-27-1.21.10.zip](https://github.com/kuna190/Custom-GUI-Creator/releases/download/v1.3.0/Custom-GUI-Chest-27-1.21.10.zip) plays the moonlit lake in the 27-slot chest with the 1.21.10 JAR. For other versions, follow the five steps above. [SHA-256 checksums](https://github.com/kuna190/Custom-GUI-Creator/releases/download/v1.3.0/SHA256SUMS.txt) cover the editor, sample and all ten JARs.

**Upgrading from 1.2 or Kadr** · Move the old mod out of `mods` before installing the matching 1.3 JAR. All versions use the mod ID `kadr_inventory`. Projects from 1.2 open with 1.21.10 selected. Save a copy if you still need to open the original in 1.2.

## What you can edit

- **Up to 34 layouts** including the inventory, six chest sizes, crafting table, workstations, trading and Creative tabs.
- **Independent settings** for source media, trim, speed, FPS, crop, zoom, brightness, slot tint and resolution.
- **One ZIP** containing only the selected layouts. Unchecking a layout keeps its settings for later.
- **Saved projects** that reopen your Minecraft version, selection and settings. The files refer to local paths, so keep the source media in place.

See the [complete layout list and controls](docs/guide.md), [troubleshooting](docs/guide.md#troubleshooting) and [developer instructions](docs/build.md). The editor works locally. The mod runs on the client and needs no server installation.

## License

The code is available under the [MIT License](LICENSE). Use media you have permission to share. This independent project is unaffiliated with Mojang or Microsoft.
