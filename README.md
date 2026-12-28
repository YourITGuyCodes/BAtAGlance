# BAtAGlance

See which Bluetooth devices are connected to your Windows PC with one click on the system tray, without opening Settings.

![The BAtAGlance popup listing three connected devices](docs/popup.png)

## What it does

The tray icon shows Bluetooth status at a glance:

![Green, red and gray tray icons](docs/icons.png)

| Icon | Meaning |
| --- | --- |
| Green | Bluetooth is on and at least one device is connected |
| Red | Bluetooth is on, but nothing is connected |
| Gray | Bluetooth is off |

- **Left-click** the icon to see the connected devices. Click anywhere else or press Esc to close the list.
- **Hover** over the icon to see the device names in a tooltip.
- **Right-click** the icon for **Start with Windows** and **Exit**.

The status updates every few seconds. That's all it does: it doesn't pair, connect or change any settings.

## Install

1. Go to the [latest release](https://github.com/YourITGuyCodes/BAtAGlance/releases/latest) and download `BAtAGlance-<version>-win-x64.exe`. Use the `win-arm64` file on ARM PCs such as Snapdragon laptops.
2. Put the file somewhere permanent, for example `C:\Users\<you>\Apps\BAtAGlance.exe`, and run it. You don't need an installer or .NET.
3. **"Windows protected your PC"?** The .exe isn't code-signed yet, so Windows SmartScreen warns about it. Click **More info**, then **Run anyway**. If you'd rather not, you can build it yourself from source (see below).
4. If the icon doesn't appear in the tray, it's probably in the overflow area (the `^` arrow). Drag it onto the taskbar, or turn it on under **Settings → Personalization → Taskbar → Other system tray icons**.
5. To have it start automatically, right-click the icon and select **Start with Windows**.

To uninstall, turn off **Start with Windows**, exit the app and delete the .exe. It doesn't store anything else.

**Requirements:** Windows 10 (version 2004 or later) or Windows 11, with a Bluetooth adapter.

## Known limitations

- It doesn't show battery levels.
- Devices that use their own USB receiver (many gaming mice and headsets) don't use Windows Bluetooth, so they won't appear.
- If a device has no name, it isn't listed.

## Build from source

You'll need the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```powershell
# Run it
dotnet run --project src

# Build the single self-contained .exe (output in publish/)
dotnet publish src -c Release -r win-x64 -o publish
```

### Regenerating the icon and images

The tray icons are drawn in code ([src/IconFactory.cs](src/IconFactory.cs)). If you change the drawing, regenerate `assets/app.ico` and the images in `docs/` with:

```powershell
dotnet run --project tools/AssetGen -- .
```

### Releasing

Push a version tag. GitHub Actions builds the x64 and ARM64 .exe files and creates the release:

```powershell
git tag v1.0.0
git push origin v1.0.0
```

## License

[MIT](LICENSE)

Bluetooth® is a registered trademark of Bluetooth SIG, Inc. BAtAGlance is an independent project and isn't affiliated with or endorsed by Bluetooth SIG.
