# Custom GUI Creator

Give one Minecraft screen a moving background and leave the rest of the game alone. The Windows editor turns a photo, animated GIF or video clip into a resource pack for **Minecraft Java Edition 1.21.10**. A small client-side Fabric mod plays the animation.

**[Download the Windows editor](https://github.com/kuna190/Custom-GUI-Creator/releases/download/v1.2.0/Custom-GUI-Creator.exe)** · [All release files](https://github.com/kuna190/Custom-GUI-Creator/releases/tag/v1.2.0) · [User guide](docs/guide.md) · [Build and test](docs/build.md)

![Custom GUI Creator with only the 27-slot chest selected, a moonlit landscape behind its slots and animation controls on the right](docs/chest.png)

The editor uses Polish labels. The English instructions below quote the buttons as they appear on screen.

## Try it with one chest

1. Run `Custom-GUI-Creator.exe` on Windows 10 or 11 x64. Open **Lista GUI** if the sidebar is hidden.
2. Check **Skrzynia · 27 pól**. The counter should read **1 / 34**. Clicking a name opens its editor. The checkbox controls whether it goes into the ZIP.
3. Keep the built-in moonlit lake or select **Dodaj plik** to load your own media. For a movie, click **Przytnij** to select up to 12 seconds anywhere in the file.
4. Click **Eksportuj ZIP** and pick an empty output folder. Copy the resulting ZIP into `resourcepacks`. If the editor creates a JAR next to it, copy that JAR into `mods` with the game closed.
5. Start your Fabric 1.21.10 instance. Enable the ZIP in **Options → Resource Packs** and move it above other GUI packs. Open a single chest, a double chest and a crafting table. Only the single chest layout should change.

A barrel, Ender Chest or server menu that uses the same 9 × 3 layout shares that background. Each of the six chest sizes has its own setting.

## Downloads

| File | Purpose |
| --- | --- |
| [Custom-GUI-Creator.exe](https://github.com/kuna190/Custom-GUI-Creator/releases/download/v1.2.0/Custom-GUI-Creator.exe) | Portable editor. It includes a copy of the Fabric mod and the demo artwork. |
| [Custom-GUI-Creator-1.2.0-Fabric-1.21.10.jar](https://github.com/kuna190/Custom-GUI-Creator/releases/download/v1.2.0/Custom-GUI-Creator-1.2.0-Fabric-1.21.10.jar) | Install once in the client’s `mods` folder. Needed for animation, chest size selection and the original 2 × 2 crafting area. |
| [Custom-GUI-Chest-27.zip](https://github.com/kuna190/Custom-GUI-Creator/releases/download/v1.2.0/Custom-GUI-Chest-27.zip) | Ready-to-use animated 27-slot chest. Install this ZIP with the JAR to try it without the editor. |
| [SHA256SUMS.txt](https://github.com/kuna190/Custom-GUI-Creator/releases/download/v1.2.0/SHA256SUMS.txt) | SHA-256 checksums for the three files above. |

**Upgrading from Kadr** — Move the old Kadr JAR out of `mods` first. The new mod retains the ID `kadr_inventory` for compatibility. Keep only one copy. Existing version 1.2 `.kadr` projects still use their original local media paths.

## What you can edit

- **34 layouts** including the inventory, six chest sizes, crafting table, workstations, trading and Creative tabs.
- **Independent settings** for source media, trim, speed, FPS, crop, zoom, brightness, slot tint and resolution.
- **One ZIP** containing only the selected layouts. Unchecking a layout keeps its settings for later.
- **Saved projects** that reopen your selection and settings. The files refer to local paths, so keep the source media in place.

See the [complete layout list and controls](docs/guide.md), [troubleshooting](docs/guide.md#troubleshooting) and [developer instructions](docs/build.md). The editor works locally. The mod runs on the client and needs no server installation.

## License

The code is available under the [MIT License](LICENSE). Use media you have permission to share. This independent project is unaffiliated with Mojang or Microsoft.
