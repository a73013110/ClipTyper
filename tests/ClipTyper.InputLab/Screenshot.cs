using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace ClipTyper.InputLab;

/// <summary>Prints a small JPEG of a window to the console as base64, for runs whose files cannot be downloaded.</summary>
internal static partial class Screenshot
{
    public static void Print(nint window, string label)
    {
        GetWindowRect(window, out var rect);
        var width = Math.Max(1, rect.Right - rect.Left);
        var height = Math.Max(1, Math.Min(rect.Bottom - rect.Top, 500));
        using var full = new Bitmap(width, height);
        using (var g = Graphics.FromImage(full))
        {
            g.CopyFromScreen(rect.Left, rect.Top, 0, 0, new Size(width, height));
        }

        var scale = Math.Min(1.0, 1100.0 / width);
        using var small = new Bitmap(full, new Size((int)(width * scale), (int)(height * scale)));
        using var stream = new MemoryStream();
        var encoder = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);
        using var parameters = new EncoderParameters(1);
        parameters.Param[0] = new EncoderParameter(Encoder.Quality, 70L);
        small.Save(stream, encoder, parameters);
        var data = Convert.ToBase64String(stream.ToArray());
        Console.WriteLine($"   SHOT-BEGIN {label}");
        for (var i = 0; i < data.Length; i += 4000)
        {
            Console.WriteLine("   SHOT " + data.Substring(i, Math.Min(4000, data.Length - i)));
        }

        Console.WriteLine("   SHOT-END");
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetWindowRect(nint window, out Rect rect);
}
