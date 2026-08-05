using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

// 블루투스 원형 아이콘 + 오른쪽 아래 렌치(설정/도구) 배지를 여러 해상도로 그려 .ico로 묶는다.

int[] sizes = { 16, 20, 24, 32, 40, 48, 64, 128, 256 };

var pngs = new List<(int Size, byte[] Png)>();
foreach (var s in sizes)
{
    using var bmp = DrawIcon(s);
    using var ms = new MemoryStream();
    bmp.Save(ms, ImageFormat.Png);
    pngs.Add((s, ms.ToArray()));
}

var outPath = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "BtTrayToggle", "app.ico");
outPath = Path.GetFullPath(outPath);
WriteIco(outPath, pngs);
Console.WriteLine($"Wrote {outPath}");

// 미리보기용 PNG도 남긴다 (여러 해상도, 작은 크기는 어두운 배경에 합성해서 눈으로 보기 쉽게)
foreach (var (size, png) in pngs)
{
    var previewPath = Path.Combine(AppContext.BaseDirectory, $"preview_{size}.png");
    if (size <= 64)
    {
        var canvas = 200;
        using var big = new Bitmap(canvas, canvas, PixelFormat.Format32bppArgb);
        using (var gg = Graphics.FromImage(big))
        {
            gg.Clear(Color.FromArgb(255, 45, 45, 48));
            using var icon = Image.FromStream(new MemoryStream(png));
            gg.InterpolationMode = InterpolationMode.NearestNeighbor;
            var scale = canvas / (float)size;
            gg.DrawImage(icon, 0, 0, size * scale, size * scale);
        }
        big.Save(previewPath, ImageFormat.Png);
    } else {
        File.WriteAllBytes(previewPath, png);
    }
    Console.WriteLine($"Wrote {previewPath}");
}

static Bitmap DrawIcon(int s)
{
    var bmp = new Bitmap(s, s, PixelFormat.Format32bppArgb);
    using var g = Graphics.FromImage(bmp);
    g.SmoothingMode = SmoothingMode.AntiAlias;
    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
    g.CompositingQuality = CompositingQuality.HighQuality;
    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
    g.Clear(Color.Transparent);

    var center = new PointF(s / 2f, s / 2f);
    var r = s * 0.47f;

    // 1) 배경 원 (블루투스 블루)
    using (var bgBrush = new SolidBrush(Color.FromArgb(0x0A, 0x84, 0xFF)))
    {
        g.FillEllipse(bgBrush, center.X - r, center.Y - r, r * 2, r * 2);
    }

    // 2) 블루투스 룬 글리프 — 실제 로고의 벡터 좌표(24x24 기준)를 그대로 이식.
    //    바깥 윤곽 하나 + 가운데 근처의 작은 삼각형 구멍 두 개(짝수-홀수 채우기로 뚫림)로 구성된다.
    float[,] outer01 =
    {
        { 17.71f, 7.71f }, { 12f, 2f }, { 11f, 2f }, { 11f, 9.59f },
        { 6.41f, 5f }, { 5f, 6.41f }, { 10.59f, 12f }, { 5f, 17.59f },
        { 6.41f, 19f }, { 11f, 14.41f }, { 11f, 22f }, { 12f, 22f },
        { 17.71f, 16.29f }, { 13.41f, 12f },
    };
    float[,] hole1 = { { 13f, 5.83f }, { 14.88f, 7.71f }, { 13f, 9.59f } };
    float[,] hole2 = { { 14.88f, 16.29f }, { 13f, 18.17f }, { 13f, 14.41f } };

    const float minX = 5f, maxX = 17.71f, minY = 2f, maxY = 22f;
    var srcW = maxX - minX;
    var srcH = maxY - minY;

    var glyphH = r * 1.62f;
    var glyphW = glyphH * (srcW / srcH);
    var gOffX = center.X - glyphW / 2f;
    var gOffY = center.Y - glyphH / 2f;

    PointF[] Map(float[,] src)
    {
        var outArr = new PointF[src.GetLength(0)];
        for (var i = 0; i < outArr.Length; i++)
        {
            var nx = (src[i, 0] - minX) / srcW;
            var ny = (src[i, 1] - minY) / srcH;
            outArr[i] = new PointF(gOffX + nx * glyphW, gOffY + ny * glyphH);
        }
        return outArr;
    }

    using var glyphPath = new GraphicsPath(FillMode.Alternate);
    glyphPath.AddPolygon(Map(outer01));
    glyphPath.AddPolygon(Map(hole1));
    glyphPath.AddPolygon(Map(hole2));

    using (var glyphBrush = new SolidBrush(Color.White))
        g.FillPath(glyphBrush, glyphPath);

    // 3) 오른쪽 아래 톱니바퀴 배지 — 원 배경 없이 실루엣만.
    var toolColor = Color.FromArgb(0xB0, 0xBE, 0xC5);
    var gearCenter = new PointF(center.X + r * 0.66f, center.Y + r * 0.66f);
    var outerR = r * 0.40f;

    using var toolBrush = new SolidBrush(toolColor);

    if (s >= 28)
    {
        const int teeth = 8;
        var rootR = outerR * 0.72f;
        var holeR = outerR * 0.34f;
        var pitch = 360f / teeth;
        var topHalf = pitch * 0.19f;
        var baseHalf = pitch * 0.30f;

        PointF OnCircle(float rad, float deg)
        {
            var t = deg * MathF.PI / 180f;
            return new PointF(gearCenter.X + rad * MathF.Cos(t), gearCenter.Y + rad * MathF.Sin(t));
        }

        using var gearPath = new GraphicsPath(FillMode.Alternate);
        var outline = new List<PointF>();
        for (var i = 0; i < teeth; i++)
        {
            var a = i * pitch;
            outline.Add(OnCircle(rootR, a - baseHalf));
            outline.Add(OnCircle(outerR, a - topHalf));
            outline.Add(OnCircle(outerR, a + topHalf));
            outline.Add(OnCircle(rootR, a + baseHalf));
        }
        gearPath.AddPolygon(outline.ToArray());
        gearPath.AddEllipse(gearCenter.X - holeR, gearCenter.Y - holeR, holeR * 2, holeR * 2);

        g.FillPath(toolBrush, gearPath);
    } else {
        // 아주 작은 크기: 디테일 없이 작은 원으로 단순화
        var dotR = r * 0.26f;
        g.FillEllipse(toolBrush, gearCenter.X - dotR, gearCenter.Y - dotR, dotR * 2, dotR * 2);
    }

    return bmp;
}

static float Distance(PointF a, PointF b)
{
    var dx = a.X - b.X;
    var dy = a.Y - b.Y;
    return MathF.Sqrt(dx * dx + dy * dy);
}

static void WriteIco(string path, List<(int Size, byte[] Png)> images)
{
    using var fs = new FileStream(path, FileMode.Create, FileAccess.Write);
    using var bw = new BinaryWriter(fs);

    bw.Write((ushort)0); // reserved
    bw.Write((ushort)1); // type = icon
    bw.Write((ushort)images.Count);

    var dataOffset = 6 + images.Count * 16;
    foreach (var (size, png) in images)
    {
        bw.Write((byte)(size >= 256 ? 0 : size));
        bw.Write((byte)(size >= 256 ? 0 : size));
        bw.Write((byte)0); // color count
        bw.Write((byte)0); // reserved
        bw.Write((ushort)1); // planes
        bw.Write((ushort)32); // bit count
        bw.Write((uint)png.Length);
        bw.Write((uint)dataOffset);
        dataOffset += png.Length;
    }

    foreach (var (_, png) in images)
    {
        bw.Write(png);
    }
}
