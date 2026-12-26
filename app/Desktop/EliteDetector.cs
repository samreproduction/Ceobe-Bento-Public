namespace Tide;

// Reads operator elite/promotion stage (E0 / E1 / E2) directly from the
// IS squad/formation card top-left badge in normalized 1280x720 coordinates.
// E2: solid filled double-chevron + bottom triangle (white >= 65 or cyan glow >= 28).
// E1: hollow thin outline (white >= 10).
// E0: empty dark badge (white < 10 and cyan < 28).
internal static class EliteDetector
{
    const int RefW = 1280, RefH = 720;

    internal static Dictionary<string, int> Detect(BitmapSource image, Box[] words, IEnumerable<string> candidates)
    {
        var result = new Dictionary<string, int>(StringComparer.Ordinal);
        var wanted = candidates.Where(BossGuide.Actors.ContainsKey).Distinct(StringComparer.Ordinal).ToHashSet(StringComparer.Ordinal);
        if (wanted.Count == 0 || image.PixelWidth < 600 || image.PixelHeight < 330) return result;
        try
        {
            double sx = RefW / (double)image.PixelWidth;
            double sy = RefH / (double)image.PixelHeight;
            BitmapSource norm = image.PixelWidth == RefW && image.PixelHeight == RefH
                ? image
                : new TransformedBitmap(image, new ScaleTransform(sx, sy));
            if (norm.Format != PixelFormats.Bgra32)
                norm = new FormatConvertedBitmap(norm, PixelFormats.Bgra32, null, 0);
            int w = norm.PixelWidth, h = norm.PixelHeight;
            var pixels = new byte[w * h * 4];
            norm.CopyPixels(pixels, w * 4, 0);

            foreach (var box in words)
            {
                string raw = ChineseText.ToSimplified(box.text).Trim().TrimStart('=', '一', '－', '·', '•', '、', ' ');
                if (raw.Length == 0 || !wanted.Contains(raw)) continue;
                string name = BossGuide.Canon(raw);
                if (result.ContainsKey(name)) continue;

                // Map OCR name box center in 1280x720 back to card top-left badge.
                double cx = (box.x + box.w * 0.5) * sx;
                double cy = (box.y + box.h * 0.5) * sy;

                // Standard IS squad screen column left-edges in 1280x720 are anchored ~145px left of card name center.
                int lx = (int)Math.Round(cx - 145);
                int ty = (int)Math.Round(cy - 109);
                int x0 = Math.Clamp(lx + 20, 0, w - 1);
                int x1 = Math.Clamp(lx + 68, 0, w);
                int y0 = Math.Clamp(ty + 4, 0, h - 1);
                int y1 = Math.Clamp(ty + 30, 0, h);
                if (x1 - x0 < 20 || y1 - y0 < 12) continue;

                int white = 0, cyan = 0;
                for (int y = y0; y < y1; y++)
                {
                    int row = y * w * 4;
                    for (int x = x0; x < x1; x++)
                    {
                        int at = row + x * 4;
                        int b = pixels[at], g = pixels[at + 1], r = pixels[at + 2];
                        int lum = (b + 2 * g + r) >> 2;
                        if (lum > 180) white++;
                        if (b - r > 30) cyan++;
                    }
                }
                int rank = (white >= 65 || cyan >= 28) ? 2 : (white >= 10 ? 1 : 0);
                int maxRank = BossGuide.Top(BossGuide.Actors[name]);
                result[name] = Math.Clamp(rank, 0, maxRank);
            }
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // Keep manual confirmation available on unexpected frame layouts.
        }
        return result;
    }
}
