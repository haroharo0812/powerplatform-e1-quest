using PpQuest.App.Engine;
using PpQuest.Core.Fx;
using PpQuest.Core.Kit;
using PpQuest.Core.Knowledge;
using PpQuest.Core.Sim;
using static PpQuest.Core.Pixel.Palette;

namespace PpQuest.App.Art;

/// <summary>ステージ 1〜3 (E1 の地図・リストの設計・アプリの骨組み)。</summary>
public static partial class StageArt
{
    private static int TierColor(Tier t) => t switch
    {
        Tier.Standard => Green,
        Tier.TeamsOnly => Yellow,
        Tier.Unverified => Orange,
        _ => Red,
    };

    private static string TierLabel(Tier t) => t switch
    {
        Tier.Standard => "E1 可",
        Tier.TeamsOnly => "Teams 内",
        Tier.Unverified => "要確認",
        Tier.Premium => "有償",
        _ => "なし",
    };

    /*================================================================ ステージ 1 */

    private static void E1Bag(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.Sprite("box", 14, 36, 4);
        c.Text("Office 365 E1", 10, 24, Yellow, FontSize.Small);
        var plans = E1Facts.E1Plans;
        for (var i = 0; i < plans.Count; i++)
        {
            if (t < i * 0.2) break;
            var col = i / 6;
            var row = i % 6;
            var hot = plans[i].Plan.StartsWith("POWER", StringComparison.Ordinal) || plans[i].Plan.StartsWith("FLOW", StringComparison.Ordinal) || plans[i].Plan.StartsWith("SHAREPOINT", StringComparison.Ordinal);
            c.Label(PixelCanvas.Ellipsis(plans[i].Name, 138, FontSize.Small), 92 + col * 146, 26 + row * 16, Black, hot ? Yellow : plans[i].InNoTeams ? Silver : Slate);
        }
        c.Text("サービスプラン (Microsoft のライセンス一覧 CSV より)", 10, 124, Silver, FontSize.Small);
        Tag(c, "一次情報", 330, 124, true);
    }

    private static void E1Std(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Text("標準コネクタ (E1 で使える)", 10, 18, Green, FontSize.Small);
        var std = E1Facts.Components.Where(k => k.Tier == Tier.Standard && k.Category == "コネクタ").ToList();
        for (var i = 0; i < std.Count; i++)
        {
            if (t < i * 0.15) break;
            var col = i % 3;
            var row = i / 3;
            Block(c, 10 + col * 124, 32 + row * 22, 118, 18, Short(std[i].Name, 18), Green);
        }
        c.Text("各コネクタの Learn ページの「Class」欄で確認", 10, 128, Silver, FontSize.Small);
    }

    private static void E1Ng(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Text("E1 では使えない (別のライセンスが要る)", 10, 18, Red, FontSize.Small);
        var ng = E1Facts.Components.Where(k => k.Tier is Tier.Premium or Tier.NotIncluded).ToList();
        for (var i = 0; i < ng.Count && i < 10; i++)
        {
            if (t < i * 0.2) break;
            var y = 32 + i * 10;
            Cross(c, 10, y + 1, 6, Red);
            c.Text(PixelCanvas.Ellipsis(ng[i].Name, 150, FontSize.Small), 22, y, White, FontSize.Small);
            c.Text(PixelCanvas.Ellipsis(ng[i].Note, 196, FontSize.Small), 180, y, Silver, FontSize.Small);
        }
    }

    private static void E1Teams(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.Window(8, 22, 176, 80, Black, Lavender);
        c.Text("Teams の中", 14, 26, Lavender, FontSize.Small);
        c.Sprite("db", 20, 44, 2);
        c.Text("Dataverse for Teams", 50, 46, White, FontSize.Small);
        Check(c, 50, 62);
        c.Text("アプリが動く", 62, 60, Green, FontSize.Small);
        c.Window(200, 22, 176, 80, Black, Slate);
        c.Text("Teams の外 (ブラウザー)", 206, 26, Silver, FontSize.Small);
        c.Sprite("pc", 212, 44, 2);
        if (t > 1) { Cross(c, 260, 60, 8, Red); c.Text("別のライセンス", 274, 60, Red, FontSize.Small); }
        c.Text("E1 (no Teams): TEAMS1 が無い → 今回は SharePoint リスト", 8, 112, Yellow, FontSize.Small);
        c.Text("出典: Power Apps licensing FAQs / ライセンスの CSV", 8, 126, Slate, FontSize.Small);
    }

    private static void E1Limits(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        (string Label, int Value, int Color)[] bars =
        [
            ("Office 365 (公式・1 人)", E1Facts.PprOfficialPerUser, Sky),
            ("移行期間 (1 フロー)", E1Facts.PprTransitionPerFlow, Lavender),
            ("Premium (公式・1 人)", 40000, Slate),
        ];
        for (var i = 0; i < bars.Length; i++)
        {
            var y = 30 + i * 24;
            var grow = Ease(P(t, i * 0.4, 1));
            c.Text(bars[i].Label, 10, y, White, FontSize.Small);
            c.Fill(150, y + 1, (int)(200 * grow * bars[i].Value / 40000.0) + 1, 10, bars[i].Color);
            c.Text($"{bars[i].Value:N0}", 150 + (int)(200 * grow * bars[i].Value / 40000.0) + 4, y, White, FontSize.Small);
        }
        c.Text($"Low (Microsoft 365 プラン): Apply to each・ページング {E1Facts.ApplyToEachLow:N0} 件", 10, 104, Yellow, FontSize.Small);
        c.Text("24 時間あたりの Power Platform 要求 (Learn 2026-09-08 版)", 10, 120, Silver, FontSize.Small);
    }

    private static void E1Check(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Text("社内依頼ポータルの部品", 10, 18, Yellow, FontSize.Small);
        var parts = E1Facts.SolutionParts.Select(E1Facts.Get).ToList();
        for (var i = 0; i < parts.Count; i++)
        {
            if (t < i * 0.25) break;
            var col = i / 5;
            var row = i % 5;
            var y = 32 + row * 16;
            var bx = 10 + col * 186;
            c.Text(PixelCanvas.Ellipsis(parts[i].Name, 130, FontSize.Small), bx, y, White, FontSize.Small);
            c.Label(TierLabel(parts[i].Tier), bx + 136, y, Black, TierColor(parts[i].Tier));
        }
        if (t > parts.Count * 0.25) c.LabelCenter($"判定: {x.P("parts.ok")} → E1 で動く", 192, 118, Black, Green, FontSize.Normal);
    }

    /*================================================================ ステージ 2 */

    private static void SpLists(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var lists = x.Data.Lists.ToList();
        var max = Math.Log10(lists.Max(l => l.Count) + 10);
        for (var i = 0; i < lists.Count; i++)
        {
            var y = 24 + i * 18;
            var grow = Ease(P(t, i * 0.25, 0.8));
            c.Sprite("db", 10, y, 1);
            c.Text(lists[i].Name, 28, y + 1, White, FontSize.Small);
            var w = (int)(170 * grow * Math.Log10(lists[i].Count + 10) / max);
            c.Fill(110, y + 3, w + 1, 8, i == 2 ? Orange : Green);
            c.Text($"{lists[i].Count:N0} 件", 286, y + 1, White, FontSize.Small);
        }
    }

    private static void SpCols(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Text("依頼 リストの列 → Power Apps の型", 10, 18, Yellow, FontSize.Small);
        var cols = x.Data.Requests.Columns;
        for (var i = 0; i < cols.Count; i++)
        {
            if (t < i * 0.12) break;
            var col = i / 7;
            var row = i % 7;
            var bx = 10 + col * 186;
            var y = 32 + row * 14;
            var cx = cols[i];
            c.Text(Short(cx.Name, 6), bx, y, White, FontSize.Small);
            c.Text(PixelCanvas.Ellipsis(cx.TypeName, 74, FontSize.Small), bx + 62, y, Silver, FontSize.Small);
            c.Label(cx.Kind.ToString(), bx + 140, y, Black, cx.Kind == FxKind.Complex ? Orange : Green);
        }
        c.Text("Complex (複合型) は .Value / .Id / .Email などで中身を取る", 10, 132, Orange, FontSize.Small);
    }

    private static void SpLookup(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        Block(c, 20, 30, 100, 20, "部署マスタ", Green);
        Block(c, 150, 64, 100, 20, "依頼", Orange);
        Block(c, 280, 98, 90, 20, "作業記録", Sky);
        Block(c, 20, 98, 100, 20, "権限", Yellow);
        if (t > 0.5) { c.Arrow(150, 70, 122, 46, White); c.Text("部署 (参照)", 112, 52, White, FontSize.Small); }
        if (t > 1.2) { c.Arrow(280, 104, 252, 80, White); c.Text("対象依頼 (参照)", 250, 86, White, FontSize.Small); }
        if (t > 1.8) { c.Arrow(70, 98, 70, 52, White); c.Text("部署 (参照)", 74, 74, White, FontSize.Small); }
        c.Text("参照・ユーザー列は 1 回の問い合わせで 12 個までが目安", 10, 128, Silver, FontSize.Small);
    }

    private static void SpIndex(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Text("インデックスを付けた列", 10, 18, Yellow, FontSize.Small);
        var idx = x.Data.Lists.SelectMany(l => l.Columns.Where(k => k.Indexed).Select(k => (l.Name, k.Name))).ToList();
        for (var i = 0; i < idx.Count; i++)
        {
            if (t < i * 0.3) break;
            c.Label($"{idx[i].Item1}.{idx[i].Item2}", 10 + (i % 3) * 124, 32 + i / 3 * 16, Black, Green);
        }
        var fill = Math.Min(1.0, t / 3);
        c.Fill(10, 80, 364, 14, Slate);
        c.Fill(10, 80, (int)(364 * fill), 14, fill >= 1 ? Red : Orange);
        c.Fill(10 + (int)(364 * 5000 / 6000.0), 76, 2, 22, Yellow);
        c.Text("5,000 (ビューのしきい値)", 10 + (int)(364 * 5000 / 6000.0) - 100, 98, Yellow, FontSize.Small);
        c.Text($"依頼 {x.P("req.count")} 件: インデックスの列で絞ったビューにする", 10, 114, White, FontSize.Small);
    }

    private static void SpLimitsArt(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        (string, string, int)[] rows =
        [
            ("1 リストの件数", $"{E1Facts.ItemsPerList:N0}", Green),
            ("ビューのしきい値", $"{E1Facts.ListViewThreshold:N0}", Orange),
            ("添付ファイル 1 つ", $"{E1Facts.AttachmentMb} MB", Sky),
            ("固有の権限 (サポート)", $"{E1Facts.UniquePermsSupported:N0}", Lavender),
            ("固有の権限 (推奨)", $"{E1Facts.UniquePermsRecommended:N0}", Yellow),
            ("参照・ユーザー列の結合", $"{E1Facts.LookupThreshold}", Pink),
        ];
        for (var i = 0; i < rows.Length; i++)
        {
            if (t < i * 0.3) break;
            var y = 24 + i * 17;
            c.Text(rows[i].Item1, 20, y, White, FontSize.Small);
            c.Label(rows[i].Item2, 200, y, Black, rows[i].Item3);
        }
        c.Text("出典: SharePoint limits / 大きなリストの管理", 10, 128, Slate, FontSize.Small);
    }

    /*================================================================ ステージ 3 */

    private static void CodeBox(PixelCanvas c, string[] lines, int x0, int y0, int w, double t, int hot = -1)
    {
        c.Window(x0, y0, w, lines.Length * 11 + 8, Black, Silver);
        for (var i = 0; i < lines.Length; i++)
        {
            if (t < i * 0.25) break;
            var s = lines[i];
            var col = s.StartsWith("//", StringComparison.Ordinal) ? Slate : i == hot ? Yellow : White;
            c.Text(PixelCanvas.Ellipsis(s, w - 10, FontSize.Small), x0 + 5, y0 + 4 + i * 11, col, FontSize.Small);
        }
    }

    private static void ApFormulas(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Text("App.Formulas (名前付き数式)", 10, 16, Yellow, FontSize.Small);
        var lines = AppDesign.AppFormulas.Split('\n').Select(l => l.TrimEnd()).Where(l => l.Length > 0).Take(10).ToArray();
        CodeBox(c, lines, 6, 28, 372, t, 6);
    }

    private static void ApUdf(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        CodeBox(c, ["StatusColor(s: Text): Color = Switch(s, \"受付\", …);", "DueLabel(d: Date): Text = If(d < Today(), \"期限切れ\", …);"], 6, 20, 372, t);
        string[] states = ["受付", "対応中", "承認待ち", "完了", "差戻し"];
        for (var i = 0; i < states.Length; i++)
        {
            if (t < 0.8 + i * 0.2) break;
            Block(c, 10 + i * 74, 62, 68, 16, states[i], AppMock.StatusColor(states[i]), White);
        }
        if (t > 2)
        {
            c.Text("DueLabel(期限):", 10, 92, White, FontSize.Small);
            c.Label("期限切れ", 100, 92, White, Red);
            c.Label("3 日後", 160, 92, Black, Yellow);
            c.Label("12 日後", 210, 92, Black, Green);
        }
        c.Text("同じ式を何十か所に書かない。直すのは 1 か所", 10, 116, Silver, FontSize.Small);
    }

    private static void ApStart(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        Block(c, 120, 22, 144, 18, "App.StartScreen", Pink);
        c.Text("If(IsAdmin, scrAdmin, scrHome)", 112, 44, Yellow, FontSize.Small);
        var k = Loop(t, 4);
        c.Arrow(170, 56, 80, 82, k < 2 ? Yellow : Slate);
        c.Arrow(214, 56, 300, 82, k >= 2 ? Yellow : Slate);
        Block(c, 20, 84, 120, 18, "scrAdmin (管理者)", k < 2 ? Orange : Slate);
        Block(c, 244, 84, 120, 18, "scrHome (ほか)", k >= 2 ? Sky : Slate);
        c.Text("OnStart は他と同時に動く → 変数の準備を頼りすぎない", 10, 116, White, FontSize.Small);
        c.Text("OnStart での Navigate は廃止扱い (Learn: App object)", 10, 128, Silver, FontSize.Small);
    }

    private static void ApScreens(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var screens = AppDesign.Controls.GroupBy(k => k.Screen).Where(g => g.Key != "App").ToList();
        for (var i = 0; i < screens.Count; i++)
        {
            if (t < i * 0.4) break;
            var bx = 8 + i * 94;
            c.Window(bx, 22, 88, 80, Black, Pink);
            c.Text(screens[i].Key, bx + 4, 26, Pink, FontSize.Small);
            var ctls = screens[i].Select(k => k.Control).Distinct().Take(6).ToList();
            for (var j = 0; j < ctls.Count; j++) c.Text(Short(ctls[j], 12), bx + 4, 38 + j * 10, White, FontSize.Small);
        }
        c.Text($"キットの式 {x.P("formulas.count")} 本 / 確認を通った {x.P("formulas.ok")} 本", 10, 112, Green, FontSize.Small);
        Tag(c, "シミュレーター", 300, 126, true);
    }

    private static void ApRowLimit(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.Text("委任されない式で手元に来る件数", 10, 18, Yellow, FontSize.Small);
        var total = x.Data.Requests.Count;
        (string, int, int)[] bars = [("既定", 500, Orange), ("最大", 2000, Yellow), ("リスト全体", total, Green)];
        for (var i = 0; i < bars.Length; i++)
        {
            var y = 36 + i * 24;
            var grow = Ease(P(t, i * 0.5, 1));
            c.Text(bars[i].Item1, 10, y, White, FontSize.Small);
            c.Fill(80, y + 1, (int)(270 * grow * bars[i].Item2 / total) + 1, 12, bars[i].Item3);
            c.Text($"{bars[i].Item2:N0}", 84 + (int)(270 * grow * bars[i].Item2 / total), y, White, FontSize.Small);
        }
        c.Text("設定 → 全般 → データ行の制限 (1〜2,000)", 10, 116, Silver, FontSize.Small);
    }
}
