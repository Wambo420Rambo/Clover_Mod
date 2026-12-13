using System.IO.Compression;
using System.Text.Json;
using CloverMod.Bridge;
using Laniakea;
using StbImageSharp;

namespace CloverMod.Menu.Art;

/// <summary>
/// The game's own pictures, exported by the plugin into BepInEx/cache/CloverMod/art and announced over the bridge
/// (<see cref="BridgeContract.Art.Folder"/>, <see cref="BridgeContract.Art.Index"/>). Nothing here is drawn by hand.
/// <para>For pixel-perfect drawing a picture is resampled once with nearest neighbour to the exact size it is shown
/// at and kept in a "scaled" subfolder; drawn 1:1 the menu's linear sampler then changes nothing.</para>
/// The last folder is remembered, so the art (and the game font) is there before the game connects.
/// </summary>
public static class GameArt
{
    private static readonly string RememberFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CloverMod", "art-folder.txt");

    private static readonly Dictionary<string, string> Index = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, (int W, int H)> NativeSize = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, string?> ScaledPaths = new(StringComparer.Ordinal);
    private static string? lastIndexJson;
    private static string? lastFolder;

    /// <summary>The folder the pictures are in, or null before the first export.</summary>
    public static string? Folder { get; private set; }

    /// <summary>Raised when new pictures arrived (the font may now exist).</summary>
    public static event Action? Updated;

    /// <summary>Called once at start: uses the folder from the last session, or the one next to the menu.</summary>
    public static void Start(string? fixedFolder = null)
    {
        if (fixedFolder != null)
        {
            if (Directory.Exists(fixedFolder))
            {
                Folder = Path.GetFullPath(fixedFolder);
                ScanFolder();
            }

            return;
        }

        string? folder = null;
        try
        {
            if (File.Exists(RememberFile))
            {
                folder = File.ReadAllText(RememberFile).Trim();
            }
        }
        catch
        {
            // Nothing remembered.
        }

        if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
        {
            // BepInEx\CloverMod.Menu\..\cache\CloverMod\art
            folder = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "cache", "CloverMod", "art"));
        }

        if (Directory.Exists(folder))
        {
            UseFolder(folder);
            ScanFolder();
        }
    }

    /// <summary>The game font, if it was exported.</summary>
    public static string? FontPath
    {
        get
        {
            if (Folder == null)
            {
                return null;
            }

            string path = Path.Combine(Folder, "PerfectDOSVGA437.ttf");
            return File.Exists(path) ? path : null;
        }
    }

    /// <summary>Every frame: picks up a new folder or index from the bridge.</summary>
    public static void Tick()
    {
        if (!Live.Connected)
        {
            return;
        }

        string folder = Live.Text(BridgeContract.Art.Folder);
        string json = Live.Text(BridgeContract.Art.Index);
        if (folder == lastFolder && json == lastIndexJson)
        {
            return;
        }

        lastFolder = folder;
        lastIndexJson = json;
        if (!string.IsNullOrEmpty(folder) && Directory.Exists(folder))
        {
            UseFolder(folder);
        }

        if (!string.IsNullOrEmpty(json))
        {
            try
            {
                Dictionary<string, string>? map = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
                if (map != null)
                {
                    foreach ((string key, string file) in map)
                    {
                        if (!Index.TryGetValue(key, out string? old) || old != file)
                        {
                            Index[key] = file;
                            Forget(key);
                        }
                    }
                }
            }
            catch (JsonException)
            {
                // A broken index: keep what we have.
            }
        }

        Updated?.Invoke();
    }

    public static bool Has(string key) => PathOf(key) != null;

    /// <summary>The exported file of <paramref name="key"/>, or null.</summary>
    public static string? PathOf(string key)
    {
        if (Folder == null || !Index.TryGetValue(key, out string? file))
        {
            return null;
        }

        string path = Path.Combine(Folder, file);
        return File.Exists(path) ? path : null;
    }

    /// <summary>The picture's own size in pixels (after trimming its empty border, see <see cref="Load"/>).</summary>
    public static bool TryNativeSize(string key, out int width, out int height)
    {
        width = height = 0;
        if (!NativeSize.TryGetValue(key, out (int W, int H) size))
        {
            Picture? picture = Load(key);
            size = picture == null ? (0, 0) : (picture.Width, picture.Height);
            NativeSize[key] = size;
        }

        (width, height) = size;
        return width > 0;
    }

    /// <summary>The picture as a texture at its own (trimmed) size.</summary>
    public static bool TryNative(string key, out nint texture, out System.Numerics.Vector2 size)
    {
        texture = 0;
        size = default;
        return TryNativeSize(key, out int width, out int height) && TrySized(key, width, height, out texture, out size);
    }

    /// <summary>
    /// The picture at exactly <paramref name="width"/> x <paramref name="height"/>: nearest neighbour when it grows
    /// (pixel art stays crisp), the average of the covered pixels when it shrinks (the big logo stays smooth).
    /// </summary>
    public static bool TrySized(string key, int width, int height, out nint texture, out System.Numerics.Vector2 size)
    {
        texture = 0;
        size = default;
        if (width <= 0 || height <= 0 || width > 4096 || height > 4096 || PathOf(key) == null)
        {
            return false;
        }

        string id = $"{key}@{width}x{height}";
        if (!ScaledPaths.TryGetValue(id, out string? scaled))
        {
            scaled = MakeScaled(key, width, height);
            ScaledPaths[id] = scaled;
        }

        return scaled != null && Pictures.TryGet(scaled, out texture, out size);
    }

    /// <summary>A trimmed picture in memory.</summary>
    private sealed record Picture(byte[] Data, int Width, int Height);

    private static readonly Dictionary<string, Picture?> Loaded = new(StringComparer.Ordinal);

    /// <summary>
    /// Reads the exported file and cuts it to what is drawn: the coin is a sheet of two coins (the first is the
    /// gold one), every other picture loses its empty (transparent) border. Frames and tiles stay whole.
    /// </summary>
    private static Picture? Load(string key)
    {
        if (Loaded.TryGetValue(key, out Picture? cached))
        {
            return cached;
        }

        Picture? picture = null;
        string? path = PathOf(key);
        if (path != null)
        {
            try
            {
                ImageResult image = ImageResult.FromMemory(File.ReadAllBytes(path), ColorComponents.RedGreenBlueAlpha);
                (int x, int y, int w, int h) = (0, 0, image.Width, image.Height);
                if (key == BridgeContract.Art.Coin && image.Width >= image.Height * 2)
                {
                    w = image.Height;
                }
                else if (key is not (BridgeContract.Art.CrtBorder or BridgeContract.Art.Scanlines or BridgeContract.Art.Button))
                {
                    (x, y, w, h) = Bounds(image);
                }

                byte[] data = new byte[w * h * 4];
                for (int row = 0; row < h; row++)
                {
                    Buffer.BlockCopy(image.Data, ((y + row) * image.Width + x) * 4, data, row * w * 4, w * 4);
                }

                picture = new Picture(data, w, h);
            }
            catch
            {
                picture = null;
            }
        }

        Loaded[key] = picture;
        return picture;
    }

    /// <summary>The smallest box around the pixels that are not fully transparent.</summary>
    private static (int X, int Y, int W, int H) Bounds(ImageResult image)
    {
        int minX = image.Width, minY = image.Height, maxX = -1, maxY = -1;
        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                if (image.Data[(y * image.Width + x) * 4 + 3] > 8)
                {
                    minX = Math.Min(minX, x);
                    maxX = Math.Max(maxX, x);
                    minY = Math.Min(minY, y);
                    maxY = Math.Max(maxY, y);
                }
            }
        }

        return maxX < 0 ? (0, 0, image.Width, image.Height) : (minX, minY, maxX - minX + 1, maxY - minY + 1);
    }

    private static void UseFolder(string folder)
    {
        if (string.Equals(folder, Folder, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        Folder = folder;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(RememberFile)!);
            File.WriteAllText(RememberFile, folder);
        }
        catch
        {
            // Only a convenience for the next start.
        }
    }

    /// <summary>Without the bridge: the files of the last export, named after their keys.</summary>
    private static void ScanFolder()
    {
        if (Folder == null)
        {
            return;
        }

        foreach (string path in Directory.EnumerateFiles(Folder, "*.png"))
        {
            string key = Path.GetFileNameWithoutExtension(path);
            Index.TryAdd(key, Path.GetFileName(path));
        }
    }

    private static void Forget(string key)
    {
        NativeSize.Remove(key);
        Loaded.Remove(key);
        string? path = PathOf(key);
        if (path != null)
        {
            Pictures.Forget(path);
        }

        foreach (string id in ScaledPaths.Keys.Where(id => id.StartsWith(key + "@", StringComparison.Ordinal)).ToList())
        {
            Pictures.Forget(ScaledPaths[id]);
            ScaledPaths.Remove(id);
        }
    }

    /// <summary>Where the resized copies go: the menu's own cache, never the game folder.</summary>
    private static readonly string ScaledFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CloverMod", "scaled");

    private static string? MakeScaled(string key, int width, int height)
    {
        string? source = PathOf(key);
        Picture? picture = Load(key);
        if (source == null || picture == null)
        {
            return null;
        }

        try
        {
            Directory.CreateDirectory(ScaledFolder);
            string target = Path.Combine(ScaledFolder, $"{Path.GetFileNameWithoutExtension(source)}_{width}x{height}.png");
            if (File.Exists(target) && File.GetLastWriteTimeUtc(target) >= File.GetLastWriteTimeUtc(source))
            {
                return target;
            }

            File.WriteAllBytes(target, Png.Encode(Resize(picture, width, height), width, height));
            return target;
        }
        catch
        {
            return null;
        }
    }

    private static byte[] Resize(Picture picture, int width, int height)
    {
        byte[] pixels = new byte[width * height * 4];
        bool shrink = width < picture.Width || height < picture.Height;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int target = (y * width + x) * 4;
                if (!shrink)
                {
                    int sx = Math.Min(picture.Width - 1, (int)((x + 0.5f) * picture.Width / width));
                    int sy = Math.Min(picture.Height - 1, (int)((y + 0.5f) * picture.Height / height));
                    Buffer.BlockCopy(picture.Data, (sy * picture.Width + sx) * 4, pixels, target, 4);
                    continue;
                }

                // Average of the covered source pixels, weighted by alpha so edges keep their colour.
                int x0 = x * picture.Width / width, x1 = Math.Max(x0 + 1, (x + 1) * picture.Width / width);
                int y0 = y * picture.Height / height, y1 = Math.Max(y0 + 1, (y + 1) * picture.Height / height);
                double r = 0, g = 0, b = 0, a = 0;
                int count = 0;
                for (int sy = y0; sy < y1 && sy < picture.Height; sy++)
                {
                    for (int sx = x0; sx < x1 && sx < picture.Width; sx++)
                    {
                        int i = (sy * picture.Width + sx) * 4;
                        double alpha = picture.Data[i + 3];
                        r += picture.Data[i] * alpha;
                        g += picture.Data[i + 1] * alpha;
                        b += picture.Data[i + 2] * alpha;
                        a += alpha;
                        count++;
                    }
                }

                if (a > 0)
                {
                    pixels[target] = (byte)Math.Round(r / a);
                    pixels[target + 1] = (byte)Math.Round(g / a);
                    pixels[target + 2] = (byte)Math.Round(b / a);
                    pixels[target + 3] = (byte)Math.Round(a / Math.Max(1, count));
                }
            }
        }

        return pixels;
    }
}

/// <summary>A minimal RGBA PNG writer (zlib from the framework, CRC here).</summary>
internal static class Png
{
    private static readonly uint[] Table = MakeTable();

    public static byte[] Encode(byte[] rgba, int width, int height)
    {
        using MemoryStream raw = new();
        for (int y = 0; y < height; y++)
        {
            raw.WriteByte(0); // filter: none
            raw.Write(rgba, y * width * 4, width * 4);
        }

        using MemoryStream compressed = new();
        using (ZLibStream zlib = new(compressed, CompressionLevel.Optimal, leaveOpen: true))
        {
            raw.Position = 0;
            raw.CopyTo(zlib);
        }

        using MemoryStream png = new();
        png.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        byte[] header = new byte[13];
        WriteInt(header, 0, width);
        WriteInt(header, 4, height);
        header[8] = 8; // bit depth
        header[9] = 6; // RGBA
        Chunk(png, "IHDR", header);
        Chunk(png, "IDAT", compressed.ToArray());
        Chunk(png, "IEND", []);
        return png.ToArray();
    }

    private static void Chunk(Stream stream, string type, byte[] data)
    {
        byte[] length = new byte[4];
        WriteInt(length, 0, data.Length);
        stream.Write(length);
        byte[] typeBytes = System.Text.Encoding.ASCII.GetBytes(type);
        stream.Write(typeBytes);
        stream.Write(data);
        uint crc = 0xFFFFFFFFu;
        crc = Update(crc, typeBytes);
        crc = Update(crc, data);
        byte[] crcBytes = new byte[4];
        WriteInt(crcBytes, 0, (int)(crc ^ 0xFFFFFFFFu));
        stream.Write(crcBytes);
    }

    private static uint Update(uint crc, byte[] data)
    {
        foreach (byte b in data)
        {
            crc = Table[(crc ^ b) & 0xFF] ^ (crc >> 8);
        }

        return crc;
    }

    private static void WriteInt(byte[] buffer, int offset, int value)
    {
        buffer[offset] = (byte)(value >> 24);
        buffer[offset + 1] = (byte)(value >> 16);
        buffer[offset + 2] = (byte)(value >> 8);
        buffer[offset + 3] = (byte)value;
    }

    private static uint[] MakeTable()
    {
        uint[] table = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            uint c = n;
            for (int k = 0; k < 8; k++)
            {
                c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            }

            table[n] = c;
        }

        return table;
    }
}
