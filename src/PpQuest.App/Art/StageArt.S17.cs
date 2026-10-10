using PpQuest.App.Engine;
using PpQuest.Core.Rehire;
using static PpQuest.Core.Pixel.Palette;

namespace PpQuest.App.Art;

/// <summary>ステージ 17 (ミニマム構成)。数字は構成案の模型 (RehirePlans) で出した値。</summary>
public static partial class StageArt
{
    private static IReadOnlyList<Plan> Plans(ArtContext x) => RehirePlans.All(Rw(x));

    private static void RhTiers(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var ps = Plans(x);
        int[] colors = [Pink, Sky, Green];
        for (var i = 0; i < ps.Count; i++)
        {
            var bx = 10 + i * 124;
            var on = t > i * 0.5;
            c.Window(bx, 22, 116, 96, Black, on ? colors[i] : Slate);
            c.Text(ps[i].Name, bx + 6, 26, on ? colors[i] : Slate, FontSize.Small);
            if (!on) continue;
            c.Text($"画面 {ps[i].Screens.Count}", bx + 6, 42, White, FontSize.Small);
            c.Text($"フロー {ps[i].Flows.Count} 本", bx + 6, 54, White, FontSize.Small);
            c.Text($"Forms {ps[i].Forms.Count}", bx + 6, 66, White, FontSize.Small);
            var h = (int)Math.Min(30, ps[i].ManualHoursPerYear / 3);
            c.Text("手作業 (年)", bx + 6, 80, Silver, FontSize.Small);
            c.Fill(bx + 6, 104 - Math.Max(2, h / 2), 60, Math.Max(2, h / 2), Orange);
            c.Text($"約 {ps[i].ManualHoursPerYear:0} 時間", bx + 6, 106, Orange, FontSize.Small);
        }
        c.Text("作るほど見積が上がる ← → 減らすほど手作業が増える", 30, 126, Yellow, FontSize.Small);
    }

    private static void RhKeep(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        string[] keep = ["写し (部署向け申請情報)", "行の固有の権限", "書き込みはフロー"];
        c.Text("どの案でも同じ", 10, 20, Green, FontSize.Small);
        for (var i = 0; i < keep.Length; i++)
        {
            Block(c, 10, 34 + i * 24, 170, 20, keep[i], Green);
            c.Sprite("lock", 186, 38 + i * 24, 1);
        }
        c.Window(214, 30, 162, 72, Black, Red);
        c.Text("手作業に入れない", 220, 34, Red, FontSize.Small);
        c.Sprite("person", 226, 52, 1);
        c.Sprite("key", 248, 56, 1);
        if (t > 0.8) Cross(c, 240, 52, 16);
        c.Text("人が手で権限を付ける", 220, 76, White, FontSize.Small);
        c.Text("→ 付け忘れ = 漏れ", 220, 88, Orange, FontSize.Small);
        var leaks = RehireSecurity.CheckAll(Rw(x), SecurityDesign.FormsBased).Sum(r => r.Leaks.Count);
        c.Label($"標準・ミニマムの模型でも漏れ {leaks}", 10, 116, Black, leaks == 0 ? Green : Red);
    }

    private static void RhForms(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.AppWindow(10, 22, 150, 110, "Forms: 再雇用の申請", Forest);
        string[] qs = ["社員番号 * (数値)", "規程パターン * ○A ○B ○C", "希望職種 *", "希望勤務地 *", "希望勤務日数 *"];
        for (var i = 0; i < qs.Length; i++) c.Text(qs[i], 16, 40 + i * 16, Navy, FontSize.Small);
        var p = Loop(t, 2.5) / 2.5;
        c.Arrow(162, 70, 200, 70, Yellow);
        Packet(c, 162, 70, 200, 70, p, Yellow);
        Gear(c, 204, 58, t);
        c.Text("照合", 202, 82, Sky, FontSize.Small);
        c.Arrow(232, 70, 262, 70, Green);
        c.Sprite("db", 266, 60, 1);
        c.Text("再雇用申請", 286, 66, Green, FontSize.Small);
        c.Text("(働き方支援だけ)", 286, 78, Silver, FontSize.Small);
        Block(c, 200, 102, 176, 18, "部署・本人の回答は承認のメール", Lavender, White);
    }

    private static void RhSelected(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.AppWindow(10, 22, 236, 112, "Microsoft Lists: 再雇用申請");
        string[] rows = ["#37 松本 茂  A  受付", "#38 井上 隆  D  受付", "#39 木村 実  C  受付", "#40 林 光男  E  受付"];
        for (var i = 0; i < rows.Length; i++)
        {
            var sel = i == 1;
            if (sel) c.Fill(12, 40 + i * 14, 232, 13, Sky);
            c.Text(rows[i], 16, 41 + i * 14, sel ? White : Navy, FontSize.Small);
        }
        var k = Loop(t, 4);
        Block(c, 16, 104, 60, 14, "自動化 ▼", Silver, Black);
        if (k > 1)
        {
            c.Fill(16, 118, 120, 12, White);
            c.Rect(16, 118, 120, 12, Slate);
            c.Text("部署へ提示と回答", 20, 119, Navy, FontSize.Small);
        }
        if (k > 2)
        {
            c.Window(256, 40, 120, 60, Black, Yellow);
            c.Text("募集ID: 9", 262, 46, Yellow, FontSize.Small);
            c.Text("実行した人は", 262, 62, White, FontSize.Small);
            c.Text("働き方支援？ → 確認", 262, 74, Green, FontSize.Small);
        }
        c.Text("既定の環境のフローだけ", 256, 116, Silver, FontSize.Small);
    }

    private static void RhManual(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var min = Plans(x)[2];
        c.Text($"ミニマムの手作業 (年 {min.Volume()} 件の申請・目安)", 10, 18, Yellow, FontSize.Small);
        var max = Math.Max(1, min.Manual.Max(m => m.HoursPerYear));
        for (var i = 0; i < min.Manual.Count; i++)
        {
            var m = min.Manual[i];
            var y = 32 + i * 14;
            var p = Ease(P(t, i * 0.2, 0.5));
            c.Text(PixelCanvas.Ellipsis(m.Name, 140, FontSize.Small), 10, y, White, FontSize.Small);
            c.Fill(156, y + 2, (int)(150 * m.HoursPerYear / max * p), 7, Orange);
            c.Text($"{m.HoursPerYear:0.0}h", 312, y, Orange, FontSize.Small);
        }
        c.Label($"合計 約 {min.ManualHoursPerYear:0} 時間 / 年 (推奨は約 {x.P("rh.full.hours")} 時間)", 10, 132, Black, Yellow);
    }

    private static void RhSteps(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var ups = RehirePlans.Upgrade;
        int[] colors = [Green, Sky, Pink];
        for (var i = 0; i < ups.Count; i++)
        {
            var on = t > i * 0.6;
            var bx = 10 + i * 124;
            var h = 30 + i * 22;
            c.Fill(bx, 110 - h, 116, h, on ? colors[i] : Slate);
            c.Rect(bx, 110 - h, 116, h, Black);
            c.Text(ups[i].Step, bx + 4, 114 - h, Black, FontSize.Small);
            if (on && i < ups.Count - 1) c.Arrow(bx + 116, 100, bx + 124, 100, Yellow);
        }
        c.Fill(10, 112, 364, 10, Peach);
        c.TextCenter("リストの形と権限は共通 (作り直しにならない)", 192, 112, Black, FontSize.Small);
        for (var i = 0; i < 4; i++) c.Sprite("star", 30 + i * 100, 134 + (int)(Math.Sin(t * 3 + i) * 2), 1);
        c.TextCenter("再雇用支援編 クリア！", 192, 125, Yellow, FontSize.Small);
    }
}

internal static class PlanArtExtensions
{
    /// <summary>手作業の年の回数の元にした年の申請数。</summary>
    public static int Volume(this Plan p) => (int)Math.Round(p.Manual.FirstOrDefault(m => m.Name.StartsWith("マッチング", StringComparison.Ordinal))?.PerYear ?? 80);
}
