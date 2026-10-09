using PpQuest.App.Engine;
using PpQuest.Core.Fx;
using PpQuest.Core.Kit;
using PpQuest.Core.Knowledge;
using static PpQuest.Core.Pixel.Palette;

namespace PpQuest.App.Art;

/// <summary>ステージ 4〜6 (1 画面に 4 つのリスト・委任の壁・デザイン)。</summary>
public static partial class StageArt
{
    /*================================================================ ステージ 4 */

    private static void MlLayout(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var part = ((int)(t / 1.2) % 4) switch { 0 => AppMock.Part.Gallery, 1 => AppMock.Part.Logs, 2 => AppMock.Part.Dept, _ => AppMock.Part.Role };
        AppMock.Draw(c, 8, 18, 250, 124, x.View("承認者"), x.Data, t, part);
        string[] labels = ["① 依頼", "② 作業記録", "③ 部署マスタ", "④ 権限"];
        for (var i = 0; i < 4; i++)
        {
            var hot = (int)(t / 1.2) % 4 == i;
            c.Label(labels[i], 270, 30 + i * 22, Black, hot ? Yellow : Silver);
        }
        c.Text("1 画面に 4 つのリスト", 270, 124, White, FontSize.Small);
    }

    private static void MlParent(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var r = x.Facts.Preset("child");
        c.Window(8, 22, 170, 92, Black, Orange);
        c.Text("galRequests (依頼)", 14, 26, Orange, FontSize.Small);
        var reqs = x.Data.Requests.Items.TakeLast(6).Reverse().ToList();
        for (var i = 0; i < reqs.Count; i++)
        {
            var sel = Convert.ToInt32(reqs[i]["ID"]) == 5980;
            if (sel) c.Fill(12, 39 + i * 12, 162, 11, Plum);
            c.Text($"#{reqs[i]["ID"]} {Short((string)reqs[i]["件名"]!, 10)}", 14, 39 + i * 12, sel ? Yellow : White, FontSize.Small);
        }
        c.Arrow(180, 66, 204, 66, Yellow);
        c.Window(206, 22, 170, 92, Black, Sky);
        c.Text("galLogs (作業記録)", 212, 26, Sky, FontSize.Small);
        if (r.Value is FxTable tb)
            for (var i = 0; i < tb.Rows.Count && i < 6; i++)
            {
                if (t < 0.6 + i * 0.3) break;
                c.Text($"{tb.Rows[i]["内容"]} {tb.Rows[i]["作業時間"]}h", 212, 39 + i * 12, White, FontSize.Small);
            }
        c.Text("Filter(作業記録, 対象依頼.Id = galRequests.Selected.ID)", 8, 120, Yellow, FontSize.Small);
        Tag(c, r.Report.Delegable ? "委任○" : "委任×", 334, 132, r.Report.Delegable);
    }

    private static void MlSwitch(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Text("VisibleRequests = Switch(CurrentRole, …)", 10, 18, Yellow, FontSize.Small);
        string[] roles = ["管理者", "承認者", "担当者", "一般"];
        for (var i = 0; i < roles.Length; i++)
        {
            if (t < i * 0.4) break;
            var v = x.View(roles[i]);
            var y = 34 + i * 24;
            c.Label(roles[i], 10, y, Black, Ui.PhaseColor(Core.Content.Phase.App));
            c.Text(Short(v.ItemsFormula.Replace("Filter(依頼, ", "").TrimEnd(')'), 34), 60, y, White, FontSize.Small);
            c.Text($"{(v.Items.Value as FxTable)?.Rows.Count ?? 0} 件", 60, y + 10, Silver, FontSize.Small);
            Tag(c, v.Items.Report.Delegable ? "委任○" : "委任×", 334, y, v.Items.Report.Delegable);
        }
    }

    private static void MlSearch(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.Window(10, 24, 200, 20, White, Slate);
        var typed = "VPN"[..Math.Min(3, (int)(t * 2) + 1)];
        c.Text("検索: " + typed, 16, 28, Black, FontSize.Small);
        var bad = x.Facts.Preset("search");
        var good = x.Facts.Preset("search", true);
        c.Text("Search(依頼, txtSearch.Text, \"件名\")", 10, 56, Red, FontSize.Small);
        c.Text($"→ {QueryLab.Describe(bad.Value)}", 22, 68, Silver, FontSize.Small);
        c.Text("Filter(依頼, StartsWith(件名, txtSearch.Text))", 10, 88, Green, FontSize.Small);
        c.Text($"→ {QueryLab.Describe(good.Value)}", 22, 100, Silver, FontSize.Small);
        Tag(c, "委任×", 334, 56, false);
        Tag(c, "委任○", 334, 88, true);
        c.Text("StartsWith は前方一致 (途中の文字では見つからない)", 10, 122, Yellow, FontSize.Small);
    }

    private static void MlKpi(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        Block(c, 20, 30, 120, 40, "", White);
        c.TextCenter("完了の件数", 80, 34, Navy, FontSize.Small);
        var cnt = x.Facts.Preset("count");
        c.TextCenter(QueryLab.Describe(cnt.Value), 80, 50, Red, FontSize.Normal);
        c.Text("CountRows(Filter(…))", 20, 76, Red, FontSize.Small);
        c.Text("先頭 500 件で数えた", 20, 88, Silver, FontSize.Small);
        if (t > 1.5)
        {
            c.Arrow(150, 50, 226, 50, Yellow);
            Block(c, 230, 30, 140, 40, "", White);
            c.TextCenter("フローに数えてもらう", 300, 34, Navy, FontSize.Small);
            c.TextCenter(x.P("done.count"), 300, 50, Green, FontSize.Normal);
            c.Text("完了件数の集計.Run(\"完了\")", 230, 76, Green, FontSize.Small);
        }
        Tag(c, "シミュレーター", 300, 126, true);
    }

    /*================================================================ ステージ 5 */

    private static void DgWhat(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.Window(10, 22, 170, 60, Black, Green);
        c.Text("委任される", 16, 26, Green, FontSize.Small);
        c.Sprite("db", 20, 44, 2);
        c.Arrow(54, 54, 120, 54, Green);
        c.Text("合う行だけ", 64, 42, White, FontSize.Small);
        c.Sprite("app", 126, 42, 2);
        c.Window(200, 22, 176, 60, Black, Red);
        c.Text("委任されない", 206, 26, Red, FontSize.Small);
        c.Sprite("db", 210, 44, 2);
        c.Arrow(244, 54, 310, 54, Red);
        c.Text("先頭 500 件", 252, 42, White, FontSize.Small);
        c.Sprite("app", 316, 42, 2);
        var k = Loop(t, 3) / 3;
        Packet(c, 54, 58, 120, 58, k, Green);
        Packet(c, 244, 58, 310, 58, k, Red);
        c.Text("委任されないと、501 件目より後ろは見えない", 10, 96, Yellow, FontSize.Small);
        c.Text("Power Apps は黄色の三角と青い波線で知らせる", 10, 110, White, FontSize.Small);
    }

    private static void DgTable(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        string[] heads = ["", "数値", "テキスト", "真偽", "日付", "複合"];
        string[][] rows =
        [
            ["< <= <> > >=", "○", "×", "×", "○", "○"],
            ["=", "○", "○", "○", "○", "○"],
            ["Filter / LookUp", "○", "○", "○", "○", "○"],
            ["Sort / SortByColumns", "○", "○", "○", "○", "×"],
            ["StartsWith", "-", "○", "-", "-", "○*"],
            ["IsBlank", "-", "×", "-", "-", "×"],
        ];
        for (var j = 0; j < heads.Length; j++) c.Text(heads[j], j == 0 ? 10 : 140 + (j - 1) * 46, 18, Yellow, FontSize.Small);
        for (var i = 0; i < rows.Length; i++)
        {
            if (t < i * 0.25) break;
            var y = 32 + i * 14;
            for (var j = 0; j < rows[i].Length; j++)
            {
                var v = rows[i][j];
                c.Text(v, j == 0 ? 10 : 150 + (j - 1) * 46, y, j == 0 ? White : v.StartsWith('○') ? Green : v == "×" ? Red : Slate, FontSize.Small);
            }
        }
        c.Text("* 選択肢・参照の項目は不可。Not は不可、And / Or は可", 10, 120, Silver, FontSize.Small);
        c.Text("出典: Learn「SharePoint の委任できる関数と操作」", 10, 132, Slate, FontSize.Small);
    }

    private static void TwoBars(PixelCanvas c, double t, string title, string formula, int got, int truth, int limit)
    {
        c.Text(title, 10, 18, Yellow, FontSize.Small);
        c.Text(PixelCanvas.Ellipsis(formula, 364, FontSize.Small), 10, 32, White, FontSize.Small);
        var max = Math.Max(1, Math.Max(got, truth));
        var g1 = Ease(P(t, 0.3, 1));
        var g2 = Ease(P(t, 1.3, 1));
        c.Text("アプリの答え", 10, 56, Red, FontSize.Small);
        c.Fill(100, 57, (int)(240 * g1 * got / max) + 1, 12, Red);
        c.Text($"{got:N0}", 104 + (int)(240 * g1 * got / max), 56, White, FontSize.Small);
        c.Text("本当の答え", 10, 78, Green, FontSize.Small);
        c.Fill(100, 79, (int)(240 * g2 * truth / max) + 1, 12, Green);
        c.Text($"{truth:N0}", 104 + (int)(240 * g2 * truth / max), 78, White, FontSize.Small);
        c.Text($"データ行の制限 {limit:N0} 件で計算 (シミュレーター)", 10, 104, Silver, FontSize.Small);
    }

    private static int Cnt(object? v) => v is FxTable t ? t.Rows.Count : (int)FxEvaluator.Num(v);

    private static void DgSearch(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var r = x.Facts.Preset("search");
        TwoBars(c, t, "Search は SharePoint に委任されない", r.Formula, Cnt(r.Value), Cnt(r.TrueValue), r.RowLimit);
        Tag(c, "シミュレーター", 300, 126, true);
    }

    private static void DgCount(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var r = x.Facts.Preset("count");
        var r2 = x.Facts.Preset("count", rowLimit: E1Facts.DataRowLimitMax);
        TwoBars(c, t, "集計 (CountRows) も委任されない", r.Formula, Cnt(r.Value), Cnt(r.TrueValue), r.RowLimit);
        c.Text($"制限を 2,000 にすると {Cnt(r2.Value):N0} 件 (それでも足りない)", 10, 118, Orange, FontSize.Small);
        Tag(c, "シミュレーター", 300, 132, true);
    }

    private static void DgNot(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Text("言い換えで委任できる", 10, 18, Yellow, FontSize.Small);
        string[] ids = ["not", "in", "blank", "due"];
        for (var i = 0; i < ids.Length; i++)
        {
            if (t < i * 0.5) break;
            var p = QueryLab.Presets.First(q => q.Id == ids[i]);
            var y = 32 + i * 26;
            c.Text(PixelCanvas.Ellipsis(Inner(p.Formula), 170, FontSize.Small), 10, y, Red, FontSize.Small);
            c.Text("→", 186, y, White, FontSize.Small);
            c.Text(PixelCanvas.Ellipsis(Inner(p.Fixed!), 176, FontSize.Small), 200, y, Green, FontSize.Small);
            c.Text(Short(p.Point, 36), 20, y + 11, Silver, FontSize.Small);
        }
    }

    /// <summary>"Filter(依頼, 条件)" → "条件"。</summary>
    private static string Inner(string f) => f.StartsWith("Filter(依頼, ", StringComparison.Ordinal) && f.EndsWith(')') ? f[11..^1] : f;

    private static void DgId(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var r = x.Facts.Preset("idrange");
        c.Window(8, 22, 180, 64, Black, Red);
        c.Text("ID 列は = だけ", 14, 26, Red, FontSize.Small);
        c.Text("Filter(依頼, ID > 5900)", 14, 40, White, FontSize.Small);
        c.Text($"→ {QueryLab.Describe(r.Value)} (本当は {Cnt(r.TrueValue)})", 14, 54, Silver, FontSize.Small);
        c.Window(196, 22, 180, 64, Black, Red);
        c.Text("ユーザー列の Department", 202, 26, Red, FontSize.Small);
        c.Text("依頼者.Department = …", 202, 40, White, FontSize.Small);
        c.Text("→ 委任されない", 202, 54, Silver, FontSize.Small);
        if (t > 1.5)
        {
            c.Text("○ 登録日時 >= DateAdd(Today(), -14)", 10, 96, Green, FontSize.Small);
            c.Text("○ 依頼者.Email = User().Email / 部署.Value = \"営業部\"", 10, 110, Green, FontSize.Small);
        }
        Tag(c, "シミュレーター", 300, 128, true);
    }

    /*================================================================ ステージ 6 */

    private static void DsTheme(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Window(8, 20, 140, 66, Black, Green);
        c.Text("設定 リスト", 14, 24, Green, FontSize.Small);
        var rows = x.Data.Settings.Items.Take(3).ToList();
        for (var i = 0; i < rows.Count; i++) c.Text($"{rows[i]["キー"]} {rows[i]["値"]}", 14, 38 + i * 12, White, FontSize.Small);
        c.Arrow(150, 50, 176, 50, Yellow);
        c.Text("ThemePrimary", 180, 44, Yellow, FontSize.Small);
        c.Arrow(250, 50, 270, 50, Yellow);
        var k = (int)(t / 1.5) % 3;
        var col = k switch { 0 => Sky, 1 => Pink, _ => Green };
        c.Fill(274, 22, 102, 12, col);
        c.Fill(274, 36, 102, 50, White);
        c.Fill(278, 40, 40, 8, col);
        c.Fill(278, 52, 90, 6, Silver);
        c.Fill(278, 62, 90, 6, Silver);
        c.Fill(278, 74, 30, 8, col);
        c.Text("設定を 1 行直すと、全画面の色が変わる", 10, 100, White, FontSize.Small);
        c.Text("ThemePrimary = ColorValue(LookUp(設定, キー = \"主色\").値)", 10, 114, Silver, FontSize.Small);
    }

    private static void DsComp(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        Block(c, 140, 22, 104, 18, "cmpHeader / cmpNav", Pink);
        string[] screens = ["scrHome", "scrEdit", "scrReport", "scrAdmin"];
        for (var i = 0; i < screens.Length; i++)
        {
            if (t < 0.4 + i * 0.3) break;
            var bx = 10 + i * 92;
            c.Line(192, 40, bx + 42, 60, Silver);
            c.Fill(bx, 60, 84, 50, White);
            c.Fill(bx, 60, 84, 8, Sky);
            c.Fill(bx, 68, 14, 42, Slate);
            c.Text(screens[i], bx + 18, 72, Navy, FontSize.Small);
        }
        c.Text("同じ部品を全画面で使い回す (直すのは 1 か所)", 10, 118, White, FontSize.Small);
        c.Text("複数のアプリで使うならコンポーネントライブラリ", 10, 130, Silver, FontSize.Small);
    }

    private static void DsLayout(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var k = Math.Sin(t * 1.2) * 0.5 + 0.5;
        var w = (int)(120 + 230 * k);
        c.Fill(10, 22, w, 96, White);
        c.Fill(10, 22, w, 10, Sky);
        if (w > 220)
        {
            c.Fill(14, 36, (int)(w * 0.6), 78, Peach);
            c.Fill(18 + (int)(w * 0.6), 36, w - (int)(w * 0.6) - 12, 78, Silver);
            c.Text("横コンテナー", 18, 40, Navy, FontSize.Small);
        }
        else
        {
            c.Fill(14, 36, w - 8, 40, Peach);
            c.Fill(14, 80, w - 8, 34, Silver);
            c.Text("縦に積む", 18, 40, Navy, FontSize.Small);
        }
        c.Text($"幅 {w * 4} px 相当", 10, 124, White, FontSize.Small);
    }

    private static void DsModern(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.Window(10, 22, 170, 92, White, Slate);
        c.Text("クラシック", 16, 26, Navy, FontSize.Small);
        c.Fill(20, 44, 70, 16, Sky);
        c.Text("ボタン", 34, 46, White, FontSize.Small);
        c.Rect(20, 68, 140, 14, Black);
        c.Window(200, 22, 176, 92, White, Pink);
        c.Text("モダン (Fluent 2)", 206, 26, Navy, FontSize.Small);
        c.Fill(212, 44, 70, 16, Pink);
        c.Fill(212, 44, 2, 16, White);
        c.Text("ボタン", 226, 46, White, FontSize.Small);
        c.Fill(212, 68, 140, 14, Silver);
        c.Fill(212, 80, 140, 2, Pink);
        c.Text("テーマでまとめて見た目を変える。一部が一般提供", 10, 122, Silver, FontSize.Small);
    }

    private static void DsA11y(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.Window(10, 22, 170, 70, Black, Red);
        c.Text("色だけ", 16, 26, Red, FontSize.Small);
        for (var i = 0; i < 3; i++) c.Fill(20, 40 + i * 14, 12, 10, i == 0 ? Green : i == 1 ? Red : Orange);
        c.Window(200, 22, 176, 70, Black, Green);
        c.Text("色 + 文字", 206, 26, Green, FontSize.Small);
        string[] s = ["完了", "差戻し", "対応中"];
        for (var i = 0; i < 3; i++)
        {
            c.Fill(210, 40 + i * 14, 12, 10, AppMock.StatusColor(s[i]));
            c.Text(s[i], 226, 39 + i * 14, White, FontSize.Small);
        }
        c.Text("ボタンには AccessibleLabel、文字と背景の濃さの差", 10, 104, White, FontSize.Small);
    }
}
