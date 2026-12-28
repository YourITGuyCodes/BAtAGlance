using System.Drawing.Imaging;
using BAtAGlance;

// Usage: dotnet run --project tools/AssetGen [repoRoot]
string root = Path.GetFullPath(args.Length > 0 ? args[0] : ".");
Directory.CreateDirectory(Path.Combine(root, "assets"));
Directory.CreateDirectory(Path.Combine(root, "docs"));

WriteIco(Path.Combine(root, "assets", "app.ico"), BtState.Connected, [16, 20, 24, 32, 40, 48, 64, 128, 256]);
WriteStatesStrip(Path.Combine(root, "docs", "icons.png"));
WritePopup(Path.Combine(root, "docs", "popup.png"), new BtSnapshot(BtState.Connected,
    ["Wireless Headphones", "Keyboard", "Mouse"]));
Console.WriteLine("Assets written to " + root);

static void WriteIco(string path, BtState state, int[] sizes)
{
    // ICO with PNG-compressed entries (supported since Windows Vista).
    var pngs = sizes.Select(s =>
    {
        using var bmp = IconFactory.RenderBitmap(state, s);
        using var ms = new MemoryStream();
        bmp.Save(ms, ImageFormat.Png);
        return ms.ToArray();
    }).ToArray();

    using var w = new BinaryWriter(File.Create(path));
    w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
    int offset = 6 + 16 * sizes.Length;
    for (int i = 0; i < sizes.Length; i++)
    {
        byte dim = (byte)(sizes[i] >= 256 ? 0 : sizes[i]);
        w.Write(dim); w.Write(dim); w.Write((byte)0); w.Write((byte)0);
        w.Write((short)1); w.Write((short)32);
        w.Write(pngs[i].Length); w.Write(offset);
        offset += pngs[i].Length;
    }
    foreach (var png in pngs) w.Write(png);
}

static void WriteStatesStrip(string path)
{
    const int s = 64, gap = 24;
    BtState[] states = [BtState.Connected, BtState.OnNoDevices, BtState.Off];
    using var bmp = new Bitmap(states.Length * s + (states.Length - 1) * gap, s);
    using var g = Graphics.FromImage(bmp);
    g.Clear(Color.Transparent);
    for (int i = 0; i < states.Length; i++)
        IconFactory.Draw(g, new RectangleF(i * (s + gap), 0, s, s), states[i]);
    bmp.Save(path, ImageFormat.Png);
}

static void WritePopup(string path, BtSnapshot snap)
{
    using var popup = new DevicePopup(snap);
    popup.CreateControl();
    using var bmp = new Bitmap(popup.Width, popup.Height);
    popup.DrawToBitmap(bmp, new Rectangle(Point.Empty, popup.Size));
    bmp.Save(path, ImageFormat.Png);
}
