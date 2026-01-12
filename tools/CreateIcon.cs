// Run this once to generate icon: dotnet run --project CreateIcon.csproj
using System.Drawing;
using System.Drawing.Drawing2D;

class Program
{
    static void Main()
    {
        // Create 256x256 icon image
        using var bmp = new Bitmap(256, 256);
        using var g = Graphics.FromImage(bmp);

        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);

        // Background - rounded rectangle (book shape)
        var bookRect = new Rectangle(30, 20, 196, 216);
        using var bookBrush = new LinearGradientBrush(bookRect,
            Color.FromArgb(70, 130, 180),  // Steel blue
            Color.FromArgb(30, 80, 130),   // Darker blue
            45f);

        using var path = CreateRoundedRectangle(bookRect, 20);
        g.FillPath(bookBrush, path);

        // Book spine
        g.FillRectangle(new SolidBrush(Color.FromArgb(20, 60, 100)), 30, 20, 25, 216);

        // Lines representing text/prompts
        using var linePen = new Pen(Color.FromArgb(200, 255, 255, 255), 8);
        g.DrawLine(linePen, 75, 60, 200, 60);
        g.DrawLine(linePen, 75, 90, 180, 90);
        g.DrawLine(linePen, 75, 120, 190, 120);

        // Star/sparkle for AI
        DrawStar(g, 160, 175, 35, Color.FromArgb(255, 215, 0));

        // Save as multiple sizes in ICO format
        SaveAsIco(bmp, @"D:\src\promptBook\app.ico");

        Console.WriteLine("Icon created: app.ico");
    }

    static GraphicsPath CreateRoundedRectangle(Rectangle rect, int radius)
    {
        var path = new GraphicsPath();
        path.AddArc(rect.X, rect.Y, radius * 2, radius * 2, 180, 90);
        path.AddArc(rect.Right - radius * 2, rect.Y, radius * 2, radius * 2, 270, 90);
        path.AddArc(rect.Right - radius * 2, rect.Bottom - radius * 2, radius * 2, radius * 2, 0, 90);
        path.AddArc(rect.X, rect.Bottom - radius * 2, radius * 2, radius * 2, 90, 90);
        path.CloseFigure();
        return path;
    }

    static void DrawStar(Graphics g, int cx, int cy, int size, Color color)
    {
        var points = new PointF[10];
        for (int i = 0; i < 10; i++)
        {
            double angle = Math.PI / 2 + i * Math.PI / 5;
            double r = (i % 2 == 0) ? size : size * 0.4;
            points[i] = new PointF(
                cx + (float)(r * Math.Cos(angle)),
                cy - (float)(r * Math.Sin(angle))
            );
        }
        using var brush = new SolidBrush(color);
        g.FillPolygon(brush, points);
    }

    static void SaveAsIco(Bitmap bmp, string path)
    {
        var sizes = new[] { 16, 32, 48, 256 };
        using var fs = new FileStream(path, FileMode.Create);
        using var bw = new BinaryWriter(fs);

        // ICO header
        bw.Write((short)0);      // Reserved
        bw.Write((short)1);      // Type: ICO
        bw.Write((short)sizes.Length);  // Number of images

        var imageData = new List<byte[]>();
        int offset = 6 + sizes.Length * 16;

        // Directory entries
        foreach (var size in sizes)
        {
            using var resized = new Bitmap(bmp, size, size);
            using var ms = new MemoryStream();
            resized.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
            var data = ms.ToArray();
            imageData.Add(data);

            bw.Write((byte)(size == 256 ? 0 : size));  // Width
            bw.Write((byte)(size == 256 ? 0 : size));  // Height
            bw.Write((byte)0);    // Color palette
            bw.Write((byte)0);    // Reserved
            bw.Write((short)1);   // Color planes
            bw.Write((short)32);  // Bits per pixel
            bw.Write(data.Length);  // Size
            bw.Write(offset);     // Offset
            offset += data.Length;
        }

        // Image data
        foreach (var data in imageData)
        {
            bw.Write(data);
        }
    }
}
