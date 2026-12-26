global using System;
global using System.IO;
global using System.Windows;
global using System.Windows.Controls;
global using System.Windows.Media;
global using System.Windows.Media.Imaging;
global using System.Collections.Generic;
global using System.Linq;
global using System.Text;
global using System.Text.Json;
global using System.Threading.Tasks;
global using System.Diagnostics;
global using System.Runtime.InteropServices;
global using System.Windows.Interop;
global using System.Windows.Input;
global using System.Windows.Threading;
using Windows.Media.Ocr;
using Windows.Graphics.Imaging;
using Windows.Globalization;
using System.Runtime.InteropServices.WindowsRuntime;

namespace Tide;
public record Box(string text, double x, double y, double w, double h);
public static class ChineseText
{
    const uint LcmapSimplifiedChinese = 0x02000000;
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern int LCMapStringEx(
        string lpLocaleName, uint dwMapFlags, string lpSrcStr, int cchSrc,
        char[] lpDestStr, int cchDest, IntPtr lpVersionInformation, IntPtr lpReserved, IntPtr sortHandle);

    static readonly Dictionary<string, string> TwOperatorAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Ash"] = "灰烬",
        ["Tachanka"] = "战车",
        ["Frost"] = "霜华",
        ["Blitz"] = "闪击",
        ["Ela"] = "艾拉",
        ["Doc"] = "医生",
        ["Iana"] = "双月",
        ["Fuze"] = "导火索",
    };

    public static string ToSimplified(string? text)
    {
        if (string.IsNullOrEmpty(text)) return text ?? "";
        string trimmed = text.Trim();
        if (TwOperatorAliases.TryGetValue(trimmed, out var alias)) return alias;
        string mapped = text;
        if (text.Any(c => c >= 0x3400 && c <= 0x9FFF))
        {
            var buffer = new char[text.Length * 2 + 16];
            int count = LCMapStringEx("zh-CN", LcmapSimplifiedChinese, text, text.Length, buffer, buffer.Length, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
            if (count > 0) mapped = new string(buffer, 0, count);
        }
        return mapped
            .Replace('「', '“').Replace('」', '”')
            .Replace('『', '‘').Replace('』', '’')
            .Replace('裏', '里').Replace('裡', '里')
            .Replace('臺', '台')
            .Replace('鴞', '鸮').Replace('蠍', '蝎')
            .Replace("洁西卡", "杰西卡");
    }
}
public static class LocalVision
{
    static readonly string[] UiHints = {
        "作战", "紧急作战", "普通作战", "不期而遇", "失与得", "诡意行商", "秘境行商",
        "安全的角落", "得偿所愿", "狭路相逢", "先行一步", "误入奇境", "命运所指",
        "险路恶敌", "险路尽头", "险路小径", "曲折密道", "应急助力", "羽瞰点",
        "未知的凶戾", "未知的诡秘", "凶戾的预感", "诡秘的预感", "居民据点",
        "收藏品", "编队", "招募", "干员", "确认", "取消", "返回", "购买", "商店",
        "源石锭", "希望", "生命", "指挥", "分队", "难度", "开始", "结算", "放弃",
        "等级", "精英", "精英化", "进阶", "信息", "资讯", "潜能", "模组", "技能", "信赖",
        "开始行动", "招募券", "确认招募", "放弃招募", "临时招募", "可招募", "可进阶",
        "招募指令", "已招募干员", "干员加入", "新干员", "获得干员", "不可出战", "确认出战",
        "持有", "确认购买", "余额不足", "数量不足", "确认投资", "确认提取", "确认出售", "确认刷新",
        "魂灵朝谒", "去伪存真", "兴致盎然", "思维边界", "迷雾重重", "指点迷津",
        "熔魂之始", "锻铁根须", "灰铸迷城", "或然歧域", "虚实疆界", "辉光天顶", "逍遥兰若", "无终安息", "诡谲断章",
        "洪陆楼", "山水阁", "云瓦亭", "汝吾门", "见字祠", "始末陵", "明灭顶", "来去处", "是非境", "今昔境"
    };
    static readonly Lazy<string[]> HintTerms = new(() =>
        Catalog.BlackNames.Concat(Catalog.BlackTypes)
            .Concat(Catalog.IceAreas).Concat(Catalog.IceNodes)
            .Concat(UiHints)
            .Where(t => t.Length >= 2 && t != "自动" && t != "未知")
            .Distinct()
            .ToArray());

    static OcrEngine? TryCreate(params string[] tags)
    {
        foreach (var tag in tags)
        {
            try
            {
                var engine = OcrEngine.TryCreateFromLanguage(new Language(tag));
                if (engine != null) return engine;
            }
            catch { }
        }
        return null;
    }

    static bool IsCjk(char c) => c >= 0x3400 && c <= 0x9FFF;

    static readonly Lazy<HashSet<string>> ActorNames = new(() =>
    {
        try { return BossGuide.Actors.Keys.ToHashSet(StringComparer.Ordinal); }
        catch { return new HashSet<string>(StringComparer.Ordinal); }
    });

    static (int Hits, int Cjk) Score(Box[] boxes)
    {
        int hits = 0, cjk = 0;
        var terms = HintTerms.Value;
        var actors = ActorNames.Value;
        HashSet<string>? stages = null;
        try { stages = Catalog.Stages.Select(s => s.name).Where(n => n.Length >= 2).ToHashSet(StringComparer.Ordinal); }
        catch { }
        foreach (var box in boxes)
        {
            string t = box.text;
            cjk += t.Count(IsCjk);
            string trimmed = t.Trim();
            if (terms.Any(term => t.Contains(term, StringComparison.Ordinal)) ||
                actors.Contains(trimmed) ||
                (stages != null && stages.Contains(trimmed)))
                hits++;
        }
        return (hits, cjk);
    }

    static async Task<Box[]> ReadWith(OcrEngine ocr, SoftwareBitmap data, double factor)
    {
        var lines = (await ocr.RecognizeAsync(data)).Lines;
        var list = new List<Box>();
        foreach (var line in lines)
        {
            var words = line.Words;
            var part = new List<OcrWord>();
            void Emit()
            {
                if (part.Count == 0) return;
                var x = part.Min(r => r.BoundingRect.Left); var y = part.Min(r => r.BoundingRect.Top);
                var r = part.Max(r => r.BoundingRect.Right); var b = part.Max(r => r.BoundingRect.Bottom);
                var text = ChineseText.ToSimplified(string.Concat(part.Select(k => k.Text)));
                list.Add(new Box(text, Math.Round(x / factor, 1), Math.Round(y / factor, 1), Math.Round((r - x) / factor, 1), Math.Round((b - y) / factor, 1)));
                part.Clear();
            }
            foreach (var word in words)
            {
                if (part.Count > 0 && word.BoundingRect.Left - part.Last().BoundingRect.Right > Math.Max(10, word.BoundingRect.Height * .95)) Emit();
                part.Add(word);
            }
            Emit();
        }
        return list.ToArray();
    }

    public static BitmapSource Load(string file)
    {
        using var input = File.OpenRead(file);
        var d = System.Windows.Media.Imaging.BitmapDecoder.Create(input, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnDemand);
        var first = d.Frames[0];
        if (first.PixelWidth < 10 || first.PixelHeight < 10 || (long) first.PixelWidth * first.PixelHeight > 34000000)
            throw new InvalidDataException("图片尺寸超出范围，请截取游戏窗口。");
        var pic = new FormatConvertedBitmap(first, PixelFormats.Bgra32, null, 0);
        int stride = (pic.PixelWidth * 4);
        var buf = new byte[pic.PixelHeight * stride];
        pic.CopyPixels(buf,stride,0);
        var result = BitmapSource.Create(pic.PixelWidth,pic.PixelHeight,96,96,PixelFormats.Bgra32,null,buf,stride);
        result.Freeze(); return result;
    }
    public static void Save(BitmapSource image,string path)
    {
        using var stream = File.Create(path);
        var enc = new PngBitmapEncoder(); enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(image)); enc.Save(stream);
    }
    public static async Task<Box[]> Read(BitmapSource image)
    {
        var engineMode = (Environment.GetEnvironmentVariable("CEOBE_OCR_ENGINE") ?? "auto").Trim().ToLowerInvariant();
        if (engineMode != "windows" && PaddleOcr.Available)
        {
            try
            {
                var paddleBoxes = PaddleOcr.Read(image);
                if (paddleBoxes != null && (paddleBoxes.Length > 0 || engineMode == "paddle"))
                    return paddleBoxes;
            }
            catch { }
        }
        var pref = (Environment.GetEnvironmentVariable("CEOBE_OCR_LANG") ?? "auto").Trim().ToLowerInvariant();
        OcrEngine? ocrCn = TryCreate("zh-CN", "zh-Hans-CN", "zh-Hans");
        OcrEngine? ocrTw = TryCreate("zh-Hant-TW", "zh-TW", "zh-Hant", "zh-Hant-HK");
        if (ocrCn == null && ocrTw == null)
            throw new Exception("Windows 未安装中文 OCR（简体或繁体），请先手动选关。");
        double factor = Math.Min(2,Math.Min(OcrEngine.MaxImageDimension/(double)Math.Max(image.PixelWidth,image.PixelHeight),2400.0/image.PixelWidth));
        BitmapSource src=image;
        if (Math.Abs(factor-1)>0.01) src=new TransformedBitmap(image,new ScaleTransform(factor,factor));
        if(src.Format!=PixelFormats.Bgra32) src=new FormatConvertedBitmap(src,PixelFormats.Bgra32,null,0);
        int w=src.PixelWidth,h=src.PixelHeight;
        var pixels=new byte[w*h*4]; src.CopyPixels(pixels,w*4,0);
        using var data=SoftwareBitmap.CreateCopyFromBuffer(pixels.AsBuffer(),BitmapPixelFormat.Bgra8,w,h,BitmapAlphaMode.Ignore);
        if (pref is "zh-hant-tw" or "zh-tw" or "zh-hant" or "tw" or "hant" && ocrTw != null)
            return await ReadWith(ocrTw, data, factor).ConfigureAwait(false);
        if (pref is "zh-cn" or "zh-hans-cn" or "zh-hans" or "cn" or "hans" && ocrCn != null)
            return await ReadWith(ocrCn, data, factor).ConfigureAwait(false);
        if (ocrCn == null)
            return await ReadWith(ocrTw!, data, factor).ConfigureAwait(false);
        var cnBoxes = await ReadWith(ocrCn, data, factor).ConfigureAwait(false);
        if (ocrTw == null) return cnBoxes;
        var twBoxes = await ReadWith(ocrTw, data, factor).ConfigureAwait(false);
        var cnScore = Score(cnBoxes);
        var twScore = Score(twBoxes);
        if (twScore.Hits > cnScore.Hits) return twBoxes;
        if (twScore.Hits == cnScore.Hits && twScore.Cjk >= cnScore.Cjk + 3 && twScore.Cjk > cnScore.Cjk * 1.15) return twBoxes;
        return cnBoxes;
    }
}

