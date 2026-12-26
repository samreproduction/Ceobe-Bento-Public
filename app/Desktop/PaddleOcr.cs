using Windows.AI.MachineLearning;

namespace Tide;

// Optional offline PP-OCRv6 engine powered by Windows built-in WinML (ONNX Runtime).
// Zero extra DLLs or NuGet packages. Falls back silently to Windows OCR if models
// under vision/paddle/ (det.onnx, rec.onnx, keys.txt) are not present.
internal static class PaddleOcr
{
    static readonly object sync = new();
    static bool initialized;
    static LearningModel? detModel, recModel;
    static LearningModelSession? detSession, recSession;
    static string[]? keys;
    static string detIn = "x", detOut = "fetch_name_0", recIn = "x", recOut = "fetch_name_0";

    internal static bool Available
    {
        get
        {
            EnsureLoaded();
            return detSession != null && recSession != null && keys != null;
        }
    }

    static void EnsureLoaded()
    {
        if (initialized) return;
        lock (sync)
        {
            if (initialized) return;
            initialized = true;
            try
            {
                string dir = Path.Combine(Catalog.Base, "vision", "paddle");
                string detPath = Path.Combine(dir, "det.onnx");
                string recPath = Path.Combine(dir, "rec.onnx");
                string keyPath = Path.Combine(dir, "keys.txt");
                if (!File.Exists(detPath) || !File.Exists(recPath) || !File.Exists(keyPath)) return;

                var dict = File.ReadAllLines(keyPath, Encoding.UTF8);
                if (dict.Length < 100) return;

                var cpu = new LearningModelDevice(LearningModelDeviceKind.Cpu);
                var dm = LearningModel.LoadFromFilePath(detPath);
                var rm = LearningModel.LoadFromFilePath(recPath);
                detIn = dm.InputFeatures[0].Name;
                detOut = dm.OutputFeatures[0].Name;
                recIn = rm.InputFeatures[0].Name;
                recOut = rm.OutputFeatures[0].Name;

                var ds = new LearningModelSession(dm, cpu);
                var rs = new LearningModelSession(rm, cpu);

                detModel = dm;
                recModel = rm;
                detSession = ds;
                recSession = rs;
                keys = dict;
            }
            catch
            {
                detSession?.Dispose(); recSession?.Dispose();
                detModel?.Dispose(); recModel?.Dispose();
                detSession = recSession = null;
                detModel = recModel = null;
                keys = null;
            }
        }
    }

    static BitmapSource EnsureBgra32(BitmapSource src)
    {
        if (src.Format == PixelFormats.Bgra32) return src;
        var converted = new FormatConvertedBitmap(src, PixelFormats.Bgra32, null, 0);
        converted.Freeze();
        return converted;
    }

    internal static Box[]? Read(BitmapSource image)
    {
        EnsureLoaded();
        if (detSession == null || recSession == null || keys == null) return null;
        lock (sync)
        {
            var bgra = EnsureBgra32(image);
            int origW = bgra.PixelWidth, origH = bgra.PixelHeight;
            var regions = Detect(bgra, origW, origH);
            if (regions.Count == 0) return Array.Empty<Box>();

            var result = new List<Box>(regions.Count);
            var origPixels = new byte[origW * origH * 4];
            bgra.CopyPixels(origPixels, origW * 4, 0);

            foreach (var r in regions)
            {
                var (text, conf) = Recognize(origPixels, origW, origH, r);
                if (string.IsNullOrWhiteSpace(text) || conf < 0.42) continue;
                string normalized = ChineseText.ToSimplified(text.Trim());
                if (normalized.Length == 0) continue;
                result.Add(new Box(normalized, Math.Round(r.x, 1), Math.Round(r.y, 1), Math.Round(r.w, 1), Math.Round(r.h, 1)));
            }
            return result.OrderBy(b => Math.Round(b.y / 14.0)).ThenBy(b => b.x).ToArray();
        }
    }

    static List<(double x, double y, double w, double h)> Detect(BitmapSource bgra, int origW, int origH)
    {
        const double maxSide = 960.0;
        double scale = Math.Min(1.0, maxSide / Math.Max(origW, origH));
        int dw = Math.Max(32, ((int)Math.Round(origW * scale) / 32) * 32);
        int dh = Math.Max(32, ((int)Math.Round(origH * scale) / 32) * 32);

        BitmapSource resized = (dw == origW && dh == origH)
            ? bgra
            : EnsureBgra32(new TransformedBitmap(bgra, new ScaleTransform(dw / (double)origW, dh / (double)origH)));
        var buf = new byte[dw * dh * 4];
        resized.CopyPixels(buf, dw * 4, 0);

        int hw = dw * dh;
        var input = new float[3 * hw];
        // DBNet ImageNet normalization (BGR->RGB)
        for (int i = 0; i < hw; i++)
        {
            int at = i * 4;
            float b = buf[at] / 255f;
            float g = buf[at + 1] / 255f;
            float r = buf[at + 2] / 255f;
            input[i] = (r - 0.485f) / 0.229f;
            input[hw + i] = (g - 0.456f) / 0.224f;
            input[2 * hw + i] = (b - 0.406f) / 0.225f;
        }

        using var tensor = TensorFloat.CreateFromArray(new long[] { 1, 3, dh, dw }, input);
        var binding = new LearningModelBinding(detSession!);
        binding.Bind(detIn, tensor);
        var output = detSession!.Evaluate(binding, "");
        using var probTensor = (TensorFloat)output.Outputs[detOut];
        var prob = probTensor.GetAsVectorView();
        binding.Clear();

        var visited = new bool[hw];
        var q = new int[hw];
        var boxes = new List<(double x, double y, double w, double h)>();
        double sx = origW / (double)dw;
        double sy = origH / (double)dh;

        for (int y = 0; y < dh; y++)
        {
            int rowOff = y * dw;
            for (int x = 0; x < dw; x++)
            {
                int idx = rowOff + x;
                if (visited[idx] || prob[idx] < 0.30f) continue;

                int head = 0, tail = 0;
                q[tail++] = idx;
                visited[idx] = true;
                int minX = x, maxX = x, minY = y, maxY = y, area = 0;
                double sumProb = 0;

                while (head < tail)
                {
                    int cur = q[head++];
                    int cy = cur / dw, cx = cur - cy * dw;
                    area++;
                    sumProb += prob[cur];
                    if (cx < minX) minX = cx;
                    if (cx > maxX) maxX = cx;
                    if (cy < minY) minY = cy;
                    if (cy > maxY) maxY = cy;

                    if (cx > 0 && !visited[cur - 1] && prob[cur - 1] >= 0.30f) { visited[cur - 1] = true; q[tail++] = cur - 1; }
                    if (cx + 1 < dw && !visited[cur + 1] && prob[cur + 1] >= 0.30f) { visited[cur + 1] = true; q[tail++] = cur + 1; }
                    if (cy > 0 && !visited[cur - dw] && prob[cur - dw] >= 0.30f) { visited[cur - dw] = true; q[tail++] = cur - dw; }
                    if (cy + 1 < dh && !visited[cur + dw] && prob[cur + dw] >= 0.30f) { visited[cur + dw] = true; q[tail++] = cur + dw; }
                }

                int bw = maxX - minX + 1, bh = maxY - minY + 1;
                if (area < 10 || bw < 4 || bh < 4 || sumProb / area < 0.45) continue;

                // Unclip DBNet shrunken box back around full glyph height/width.
                double padX = Math.Max(4.0, bh * 0.55);
                double padY = Math.Max(2.0, bh * 0.45);
                double x0 = Math.Max(0, (minX - padX) * sx);
                double y0 = Math.Max(0, (minY - padY) * sy);
                double x1 = Math.Min(origW, (maxX + 1 + padX) * sx);
                double y1 = Math.Min(origH, (maxY + 1 + padY) * sy);
                if (x1 - x0 >= 8 && y1 - y0 >= 8)
                    boxes.Add((x0, y0, x1 - x0, y1 - y0));
            }
        }
        return boxes;
    }

    static (string text, double confidence) Recognize(byte[] origPixels, int origW, int origH, (double x, double y, double w, double h) r)
    {
        int rx = Math.Clamp((int)Math.Floor(r.x), 0, origW - 1);
        int ry = Math.Clamp((int)Math.Floor(r.y), 0, origH - 1);
        int rw = Math.Clamp((int)Math.Ceiling(r.w), 1, origW - rx);
        int rh = Math.Clamp((int)Math.Ceiling(r.h), 1, origH - ry);

        const int targetH = 48;
        int targetW = Math.Clamp((int)Math.Round(targetH * (rw / (double)rh)), 16, 640);
        int hw = targetH * targetW;
        var input = new float[3 * hw];

        // Bilinear sample cropped region -> [1, 3, 48, targetW], PaddleOCR norm [-1, 1] (BGR).
        for (int y = 0; y < targetH; y++)
        {
            double sy = ry + (y + 0.5) * rh / targetH - 0.5;
            int y0 = Math.Clamp((int)Math.Floor(sy), ry, ry + rh - 1);
            int y1 = Math.Min(ry + rh - 1, y0 + 1);
            float fy = (float)Math.Clamp(sy - y0, 0, 1);

            for (int x = 0; x < targetW; x++)
            {
                double sx = rx + (x + 0.5) * rw / targetW - 0.5;
                int x0 = Math.Clamp((int)Math.Floor(sx), rx, rx + rw - 1);
                int x1 = Math.Min(rx + rw - 1, x0 + 1);
                float fx = (float)Math.Clamp(sx - x0, 0, 1);

                int p00 = (y0 * origW + x0) * 4;
                int p01 = (y0 * origW + x1) * 4;
                int p10 = (y1 * origW + x0) * 4;
                int p11 = (y1 * origW + x1) * 4;

                int dst = y * targetW + x;
                for (int c = 0; c < 3; c++)
                {
                    float top = origPixels[p00 + c] * (1 - fx) + origPixels[p01 + c] * fx;
                    float bot = origPixels[p10 + c] * (1 - fx) + origPixels[p11 + c] * fx;
                    float val = top * (1 - fy) + bot * fy;
                    input[c * hw + dst] = (val / 255f - 0.5f) / 0.5f;
                }
            }
        }

        using var tensor = TensorFloat.CreateFromArray(new long[] { 1, 3, targetH, targetW }, input);
        var binding = new LearningModelBinding(recSession!);
        binding.Bind(recIn, tensor);
        var output = recSession!.Evaluate(binding, "");
        using var outTensor = (TensorFloat)output.Outputs[recOut];
        var shape = outTensor.Shape;
        var data = outTensor.GetAsVectorView();
        binding.Clear();

        if (shape.Count != 3) return ("", 0);
        int steps = (int)shape[1];
        int classes = (int)shape[2];
        var sb = new StringBuilder();
        int prev = -1, count = 0;
        double confSum = 0;

        for (int t = 0; t < steps; t++)
        {
            int off = t * classes;
            int bestIdx = 0;
            float bestVal = data[off];
            for (int c = 1; c < classes; c++)
            {
                float v = data[off + c];
                if (v > bestVal) { bestVal = v; bestIdx = c; }
            }
            if (bestIdx != 0 && bestIdx != prev)
            {
                int dictIdx = bestIdx - 1;
                if (dictIdx >= 0 && dictIdx < keys!.Length)
                    sb.Append(keys[dictIdx]);
                else if (dictIdx == keys!.Length)
                    sb.Append(' ');
                confSum += bestVal;
                count++;
            }
            prev = bestIdx;
        }
        return count == 0 ? ("", 0) : (sb.ToString(), confSum / count);
    }
}
