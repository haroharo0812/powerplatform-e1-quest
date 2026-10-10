using PpQuest.App.Engine;
using PpQuest.Core.Rehire;
using static PpQuest.Core.Pixel.Palette;

namespace PpQuest.App.Art;

/// <summary>ステージ 11〜16 (再雇用支援編)。数字は再雇用支援の模型 (Core/Rehire) で計算した値。</summary>
public static partial class StageArt
{
    private static RehireWorld Rw(ArtContext x) => x.Facts.Rehire;

    private static IReadOnlyList<(InputCase Case, Validation Check)>? _inputCache;

    private static IReadOnlyList<(InputCase Case, Validation Check)> Inputs()
    {
        if (_inputCache is not null) return _inputCache;
        var w = RehireData.Build();
        return _inputCache = RehireData.InputCases(w).Select(c => (c, w.Validate(c.Caller, c.Values))).ToList();
    }

    private static void Person(PixelCanvas c, int x, int y, string label, int color, double t = 0)
    {
        c.Sprite("person", x, y + Bob(t, 1), 2);
        c.LabelCenter(label, x + 8, y + 36, Black, color);
    }

    private static void MiniTable(PixelCanvas c, int x, int y, int cols, int rows, int cw, int rh, Func<int, int, int> color)
    {
        for (var r = 0; r < rows; r++)
            for (var k = 0; k < cols; k++)
            {
                c.Fill(x + k * cw, y + r * rh, cw - 1, rh - 1, color(r, k));
            }
    }

    /*================================================================ ステージ 11 */

    private static void RhIntro(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        Block(c, 10, 30, 110, 40, "", Slate, White);
        c.TextCenter("現行の", 65, 37, White, FontSize.Small);
        c.TextCenter("ノーコードツール", 65, 51, White, FontSize.Small);
        c.Text("項目の権限・帳票・通知", 14, 74, Silver, FontSize.Small);
        var p = Loop(t, 2.5) / 2.5;
        c.Arrow(124, 50, 168, 50, Yellow);
        Packet(c, 124, 50, 168, 50, p, Yellow);
        c.Window(172, 22, 200, 64, Black, Green);
        c.Text("Office 365 E1 の範囲だけ", 180, 26, Green, FontSize.Small);
        Block(c, 180, 40, 58, 18, "Power Apps", Pink);
        Block(c, 242, 40, 58, 18, "Automate", Sky);
        Block(c, 304, 40, 60, 18, "SP リスト", Green);
        c.Text("+ Outlook・Users・承認・OneDrive", 180, 64, Silver, FontSize.Small);
        c.Sprite("hakase", 34, 92, 2);
        c.Text("開発ベンダー", 20, 130, White, FontSize.Small);
        Bubble(c, 90, 96, t > 1.2 ? "何を・いくつ作る？\n使い方はどう変わる？" : "見積を出します", 70, 110);
        c.Sprite("file", 260, 98, 2);
        c.Text("見積の資料", 250, 132, Yellow, FontSize.Small);
        Pico(c, 330, 96, t);
    }

    private static void RhRoles(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        (string Name, string Scope, double Ratio, int Color)[] roles =
        [
            ("働き方支援", "全部 (統括)", 1.0, Peach),
            ("受入部署", "提示された候補の公開項目", 0.35, Sky),
            ("希望者", "自分の分だけ", 0.08, White),
        ];
        for (var i = 0; i < roles.Length; i++)
        {
            var bx = 14 + i * 124;
            Person(c, bx + 46, 24, roles[i].Name, roles[i].Color, t + i);
            c.Text("見てよい範囲", bx, 82, Silver, FontSize.Small);
            var pr = Ease(P(t, 0.3 + i * 0.4, 0.8));
            c.Bar(bx, 96, 112, 8, roles[i].Ratio * pr, roles[i].Color);
            c.Text(PixelCanvas.Ellipsis(roles[i].Scope, 116, FontSize.Small), bx, 108, White, FontSize.Small);
        }
        c.Label("人事の情報 → 権限は SharePoint で厳しく守る", 70, 128, Black, Yellow);
    }

    private static void RhReqs(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var rs = RehireEstimate.Requirements;
        for (var i = 0; i < rs.Count; i++)
        {
            var col = i % 3;
            var row = i / 3;
            var bx = 8 + col * 125;
            var by = 20 + row * 24;
            var on = t > 0.15 * i;
            var vc = rs[i].Verdict == Verdict.Ok ? Green : Yellow;
            c.Fill(bx, by, 120, 20, on ? Black : Navy);
            c.Rect(bx, by, 120, 20, on ? vc : Slate);
            c.Text($"{rs[i].No}", bx + 3, by + 4, on ? vc : Slate, FontSize.Small);
            c.Text(PixelCanvas.Ellipsis(rs[i].Text, 100, FontSize.Small), bx + 16, by + 4, on ? White : Slate, FontSize.Small);
        }
        c.Label("○ そのまま可", 250, 128, Black, Green);
        c.Label("△ 代替で可", 318, 128, Black, Yellow);
    }

    private static void RhParts(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var lists = RehireSchema.Lists.Count;
        c.Text($"リスト {lists}+ライブラリ {RehireSchema.Libraries.Count}", 6, 20, Green, FontSize.Small);
        for (var i = 0; i < lists; i++)
            if (t > i * 0.08) c.Sprite("db", 10 + i % 5 * 22, 34 + i / 5 * 24, 1);
        c.Text($"アプリ・{RehireDesign.Screens.Count} 画面", 150, 20, Pink, FontSize.Small);
        c.Fill(136, 34, 110, 76, White);
        c.Fill(136, 34, 110, 9, Pink);
        for (var i = 0; i < RehireDesign.Screens.Count; i++)
            if (t > 0.5 + i * 0.08) c.Fill(140 + i % 4 * 26, 47 + i / 4 * 15, 22, 11, i < 1 ? Sky : i < 5 ? Lavender : Peach);
        var flows = RehireFlows.Build(Rw(x)).Count;
        c.Text($"フロー {flows} 本", 262, 20, Sky, FontSize.Small);
        for (var i = 0; i < flows; i++)
            if (t > 1 + i * 0.1) Gear(c, 262 + i % 3 * 36, 34 + i / 3 * 26, t + i, 1);
        c.Label("すべて標準コネクタ (E1 の範囲)", 110, 124, Black, Green);
    }

    private static void RhTeams(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        Block(c, 20, 30, 100, 30, "Teams", Lavender, White);
        if (t > 0.8) Cross(c, 60, 38, 14, Red);
        c.Text("今は別のチャット", 22, 64, Silver, FontSize.Small);
        c.Text("→ 構成から外す", 22, 76, Yellow, FontSize.Small);
        c.Fill(160, 30, 70, 44, White);
        c.Line(160, 30, 195, 55, Slate);
        c.Line(230, 30, 195, 55, Slate);
        c.Text("共有メールボックス", 146, 78, White, FontSize.Small);
        string[] to = ["希望者", "受入部署", "働き方支援"];
        for (var i = 0; i < to.Length; i++)
        {
            var p = Loop(t + i * 0.5, 2) / 2;
            c.Arrow(234, 52, 300, 34 + i * 30, Sky);
            Packet(c, 234, 52, 300, 34 + i * 30, p, Yellow);
            c.Label(to[i], 306, 30 + i * 30, Black, i == 2 ? Peach : i == 1 ? Sky : White);
        }
        c.Text("本文はリンクだけ・Teams は導入後に足せる (標準)", 40, 124, Silver, FontSize.Small);
    }

    private static void RhWrite(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        Block(c, 10, 40, 70, 24, "アプリ", Pink);
        Block(c, 150, 40, 80, 24, "フロー", Sky);
        Block(c, 300, 40, 74, 24, "SP リスト", Green);
        c.Arrow(80, 52, 148, 52, Yellow);
        c.Text(".Run(…)", 92, 42, Yellow, FontSize.Small);
        c.Arrow(230, 52, 298, 52, Green);
        c.Text("書く", 254, 42, Green, FontSize.Small);
        c.Arrow(300, 70, 82, 70, Silver, 2, (int)(t * 6));
        c.Text("読むだけ", 170, 72, Silver, FontSize.Small);
        if (t > 0.8)
        {
            c.Window(130, 84, 130, 30, Black, Yellow);
            c.Text("呼んだ人の役割は？", 136, 88, Yellow, FontSize.Small);
            c.Text("合えば書く・違えば断る", 136, 100, White, FontSize.Small);
        }
        c.Sprite("person", 330, 98, 1);
        c.Arrow(330, 112, 312, 66, Red);
        if (t > 1.5) Cross(c, 314, 84, 9);
        c.Text("直接の書き換え ×", 280, 132, Red, FontSize.Small);
    }

    /*================================================================ ステージ 12 */

    private static void RhApply(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.AppWindow(16, 22, 200, 120, "再雇用の申請");
        c.Text("規程パターン *", 24, 40, Navy, FontSize.Small);
        c.Rect(100, 39, 108, 11, Slate);
        var open = Loop(t, 4) > 0.8;
        var pats = RehireSchema.Patterns;
        var sel = (int)(Loop(t, 4) / 4 * 5) % 5;
        c.Text(pats[sel].Label, 103, 40, Black, FontSize.Small);
        if (open)
            for (var i = 0; i < pats.Count; i++)
            {
                if (!pats[i].Active) continue;
                c.Fill(100, 51 + i * 10, 108, 10, i == sel ? Sky : White);
                c.Rect(100, 51 + i * 10, 108, 10, Slate);
                c.Text(PixelCanvas.Ellipsis(pats[i].Label, 104, FontSize.Small), 103, 51 + i * 10, Black, FontSize.Small);
            }
        else
        {
            var p = pats[sel];
            c.Text("週の日数", 24, 62, Navy, FontSize.Small);
            c.Fill(100, 66, 108, 3, Slate);
            for (var d = 1; d <= 5; d++)
            {
                var inRange = d >= p.DaysMin && d <= p.DaysMax;
                c.Circle(100 + (d - 1) * 26, 67, 3, inRange ? Sky : Silver, true);
                c.Text(d.ToString(), 98 + (d - 1) * 26, 72, inRange ? Navy : Silver, FontSize.Small);
            }
            c.Text($"{p.Label}: 週 {(p.DaysMin == p.DaysMax ? p.DaysMin.ToString() : $"{p.DaysMin}〜{p.DaysMax}")} 日", 24, 92, Navy, FontSize.Small);
            c.Text($"契約 {p.ContractMonths} か月・上限 {p.UpperAge} 歳", 24, 104, Slate, FontSize.Small);
        }
        c.Window(230, 30, 146, 80, Black, Silver);
        c.Text("規程パターン リスト", 236, 34, Yellow, FontSize.Small);
        for (var i = 0; i < pats.Count; i++)
            c.Text($"{pats[i].Code} {(pats[i].Active ? "有効" : "廃止 (出さない)")}", 236, 46 + i * 10, pats[i].Active ? White : Slate, FontSize.Small);
        c.Text("Items = ActivePatterns", 232, 120, Green, FontSize.Small);
    }

    private static void RhEmpNo(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.AppWindow(30, 26, 220, 100, "再雇用の申請");
        const string full = "100138";
        var n = Math.Min(full.Length, (int)(Loop(t, 5) * 2));
        var typed = full[..n];
        var ok = n == full.Length;
        c.Text("社員番号 *", 40, 46, Navy, FontSize.Small);
        c.Fill(110, 44, 120, 13, White);
        c.Rect(110, 44, 120, 13, ok ? Green : Red);
        c.Rect(111, 45, 118, 11, ok ? Green : Red);
        c.Text(typed + (Blink(t) ? "|" : ""), 114, 46, Black, FontSize.Small);
        if (!ok) c.Text("6 桁の数字で入れてください", 110, 60, Red, FontSize.Small);
        Block(c, 110, 96, 80, 14, "申請する", ok ? Sky : Silver, ok ? White : Slate);
        c.Text(ok ? "押せる" : "押せない", 196, 98, ok ? Green : Red, FontSize.Small);
        c.Text("EmpNoOk(s) = IsMatch(s, \"^[0-9]{6}$\")", 30, 132, Yellow, FontSize.Small);
        Pico(c, 290, 60, t);
    }

    private static void RhCheck(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var w = Rw(x);
        var rows = w.EmployeeCheck.Take(6).ToList();
        Block(c, 10, 30, 90, 22, "申請 " + rows[3].Key, Pink);
        c.Sprite("person", 30, 60, 2);
        c.Text(rows[3].Value.Email.Split('@')[0] + "@…", 14, 96, White, FontSize.Small);
        c.Arrow(102, 41, 140, 41, Yellow);
        Gear(c, 146, 30, t);
        c.Text("フロー", 146, 54, Sky, FontSize.Small);
        c.Window(190, 22, 186, 92, Black, Peach);
        c.Text("社員照合 (支援担当とフローだけ)", 196, 26, Peach, FontSize.Small);
        for (var i = 0; i < rows.Count; i++)
        {
            var hit = t > 1 && i == 3;
            if (hit) c.Fill(194, 39 + i * 11, 178, 11, Plum);
            c.Text($"{rows[i].Key}  {rows[i].Value.Email.Split('@')[0]}", 198, 40 + i * 11, hit ? Yellow : White, FontSize.Small);
        }
        if (t > 1.8)
        {
            var mine = Blink(t, 0.5);
            c.Label(mine ? "番号とメールが一致 → 受付" : "他人の番号 → 断る", 196, 120, Black, mine ? Green : Red);
        }
        c.Text("希望者は照合リストを読めない", 10, 124, Silver, FontSize.Small);
    }

    private static void RhInputs(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var inputs = Inputs();
        for (var i = 0; i < inputs.Count; i++)
        {
            var y = 18 + i * 12;
            var on = t > i * 0.25;
            c.Text(inputs[i].Case.Title, 10, y, on ? White : Slate, FontSize.Small);
            if (!on) continue;
            if (inputs[i].Check.Ok) Check(c, 190, y + 1);
            else
            {
                Cross(c, 190, y + 1, 6);
                c.Text(PixelCanvas.Ellipsis(inputs[i].Check.Errors[0], 176, FontSize.Small), 204, y, Orange, FontSize.Small);
            }
        }
    }

    private static void RhOpening(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.AppWindow(10, 22, 236, 120, "募集の登録 (受入部署)");
        (string L, string V)[] rows = [("職種", "設備保全"), ("勤務地", "工場"), ("週日数", "2〜5 日"), ("スキル", "保全・電気"), ("人数", "1 名")];
        for (var i = 0; i < rows.Length; i++)
        {
            c.Text(rows[i].L, 18, 40 + i * 13, Navy, FontSize.Small);
            c.Rect(70, 39 + i * 13, 168, 11, Slate);
            if (t > 0.3 * i) c.Text(rows[i].V, 73, 40 + i * 13, Black, FontSize.Small);
        }
        c.Text("受入れ可能な規程パターン", 18, 106, Navy, FontSize.Small);
        string[] codes = ["A", "B", "C", "D", "E"];
        for (var i = 0; i < codes.Length; i++)
        {
            var on = codes[i] is "A" or "D" && t > 1.5;
            Block(c, 18 + i * 26, 118, 22, 12, codes[i], on ? Sky : Silver, on ? White : Slate);
        }
        c.Window(254, 30, 122, 70, Black, Yellow);
        c.Text("部署はどう決める？", 260, 34, Yellow, FontSize.Small);
        c.Text("× 画面で選ぶ", 260, 50, Red, FontSize.Small);
        c.Text("○ 呼んだ人の部署", 260, 64, Green, FontSize.Small);
        c.Text("  (再雇用役割)", 260, 76, Silver, FontSize.Small);
        c.Sprite("person", 300, 108, 1);
        c.Text("製造部", 318, 112, Sky, FontSize.Small);
    }

    private static void RhRunOnly(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.Sprite("person", 16, 50, 2);
        c.Text("呼んだ人", 10, 86, White, FontSize.Small);
        Block(c, 70, 52, 60, 20, "アプリ", Pink);
        c.Arrow(130, 62, 160, 62, Yellow);
        c.Window(162, 24, 120, 98, Black, Sky);
        c.Text("フロー", 168, 28, Sky, FontSize.Small);
        Block(c, 170, 44, 104, 20, "Office 365 Users", Lavender, White);
        c.Text("実行する人の接続", 172, 66, Lavender, FontSize.Small);
        Block(c, 170, 82, 104, 20, "SharePoint", Green);
        c.Text("フロー用アカウント", 172, 104, Green, FontSize.Small);
        var p = Loop(t, 2) / 2;
        c.Arrow(276, 54, 316, 40, Lavender);
        c.Text("誰が呼んだ？", 318, 34, Lavender, FontSize.Small);
        c.Arrow(276, 92, 316, 92, Green);
        Packet(c, 276, 92, 316, 92, p, Green);
        c.Sprite("db", 320, 82, 1);
        c.Text("書く", 342, 88, Green, FontSize.Small);
        c.Text("Get my profile (V2) で確かめる", 10, 126, Yellow, FontSize.Small);
        Tag(c, "要実機確認", 300, 128, false);
    }

    /*================================================================ ステージ 13 */

    private static void RhNoCol(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        string[] cols = ["氏名", "職種", "希望", "賃金", "健康", "評価"];
        for (var k = 0; k < cols.Length; k++) c.Text(cols[k], 22 + k * 44, 22, k >= 3 ? Pink : White, FontSize.Small);
        var phase = Loop(t, 4);
        MiniTable(c, 20, 36, 6, 6, 44, 13, (r, k) =>
            phase < 2 ? (r == 2 ? Green : Slate) : (k == 3 ? Red : Slate));
        if (phase < 2) c.Label("行を読めれば、その行の全部の列が読める", 40, 120, Black, Green);
        else
        {
            Cross(c, 160, 70, 18);
            c.Label("列だけ隠す権限は無い", 110, 120, Black, Red);
        }
        c.Text("サイト → リスト → フォルダー → 行", 200, 132, Silver, FontSize.Small);
    }

    private static void RhProjection(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.Text("再雇用申請 (本人と支援担当だけ)", 8, 18, Peach, FontSize.Small);
        var fields = RehireSchema.Fields;
        for (var i = 0; i < fields.Count; i++)
        {
            var f = fields[i];
            var col = f.Sens == Sensitivity.Sensitive ? Pink : f.DefaultPublish ? Green : Sky;
            c.Fill(8 + i % 6 * 26, 32 + i / 6 * 14, 24, 12, col);
        }
        c.Sprite("lock", 74, 78, 2);
        c.Window(218, 22, 160, 82, Black, Sky);
        c.Text("部署向け申請情報 (写し)", 224, 26, Sky, FontSize.Small);
        var p = Ease(P(Loop(t, 5), 0.3, 1.6));
        var pub = fields.Where(f => f.DefaultPublish).ToList();
        for (var i = 0; i < pub.Count; i++)
        {
            var idx = fields.ToList().IndexOf(pub[i]);
            var sx = 8 + idx % 6 * 26;
            var sy = 32 + idx / 6 * 14;
            var tx = 224 + i % 4 * 36;
            var ty = 40 + i / 4 * 14;
            c.Fill(L(sx, tx, p), L(sy, ty, p), 24, 12, Green);
        }
        c.Text("提示した部署だけが読む", 224, 90, Silver, FontSize.Small);
        c.Sprite("person", 260, 110, 1);
        c.Text("受入部署", 278, 114, Sky, FontSize.Small);
        c.Label("公開してよい項目だけを写す", 10, 124, Black, Green);
    }

    private static void RhVisibility(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.AppWindow(10, 20, 220, 124, "公開項目の設定 (働き方支援)");
        var fs = RehireSchema.Fields.Skip(6).Take(10).ToList();
        for (var i = 0; i < fs.Count; i++)
        {
            var y = 36 + i * 10;
            var f = fs[i];
            var sens = f.Sens == Sensitivity.Sensitive;
            c.Text(f.Name, 16, y, sens ? Plum : Navy, FontSize.Small);
            var on = f.DefaultPublish;
            c.Fill(150, y + 1, 18, 7, on ? Green : Silver);
            c.Fill(on ? 161 : 150, y + 1, 7, 7, White);
            c.Rect(150, y + 1, 18, 7, Slate);
            c.Text(f.SensName, 176, y, sens ? Red : Slate, FontSize.Small);
        }
        var k = Loop(t, 4);
        if (k > 1.5)
        {
            Bubble(c, 240, 40, "健康上の配慮を公開？\n→ 理由 (本人の同意) が\n  無いと公開できない", 220, 90);
            c.Text("変更は監査ログに残る", 244, 112, Yellow, FontSize.Small);
        }
        c.Text($"機微 {RehireSchema.Fields.Count(f => f.Sens == Sensitivity.Sensitive)} 項目は既定で非公開", 244, 130, Pink, FontSize.Small);
    }

    private static void RhOwn(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        Gear(c, 14, 30, t);
        c.Text("申請の受付フロー", 40, 34, Sky, FontSize.Small);
        Chain(c, [("項目の作成", Green), ("継承を切る", Orange), ("本人に閲覧", White), ("支援に閲覧", Peach)], 12, 54, 84, 10, t, 0.5);
        c.Sprite("file", 40, 86, 2);
        c.Text("申請 #12", 30, 120, White, FontSize.Small);
        if (t > 2.2)
        {
            c.Sprite("key", 100, 92, 1);
            c.Text("本人", 116, 94, White, FontSize.Small);
            c.Sprite("key", 100, 108, 1);
            c.Text("働き方支援", 116, 110, Peach, FontSize.Small);
        }
        c.Window(190, 82, 186, 52, Black, Red);
        c.Text("「作成者のみ読み取り」は ×", 196, 86, Red, FontSize.Small);
        c.Text("フローが作ると作成者は", 196, 100, White, FontSize.Small);
        c.Text("フロー用アカウントになる", 196, 112, White, FontSize.Small);
    }

    private static void RhLeak(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var w = Rw(x);
        var designs = Enum.GetValues<SecurityDesign>().Where(d => d != SecurityDesign.FormsBased).ToArray();
        var vals = designs.Select(d => RehireSecurity.CheckAll(w, d).Sum(r => r.Leaks.Count)).ToArray();
        var max = Math.Log10(Math.Max(10, vals.Max()) + 1);
        c.Text("リストを直接開くと読めてしまう組 (全員 × 全行 × 全項目)", 10, 18, Yellow, FontSize.Small);
        for (var i = 0; i < designs.Length; i++)
        {
            var y = 36 + i * 24;
            var p = Ease(P(t, 0.3 + i * 0.3, 0.8));
            var len = (int)(220 * Math.Log10(vals[i] + 1) / max * p);
            c.Text(RehireSecurity.DesignName(designs[i]), 10, y + 3, White, FontSize.Small);
            c.Fill(100, y, Math.Max(2, len), 16, vals[i] == 0 ? Green : i < 2 ? Red : Orange);
            c.Text(vals[i].ToString("N0"), 106 + Math.Max(2, len), y + 3, vals[i] == 0 ? Green : White, FontSize.Small);
        }
        c.Text("(棒は桁で描いている)", 280, 132, Silver, FontSize.Small);
    }

    private static void RhVersion(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.Text("写しの版の履歴", 10, 18, Yellow, FontSize.Small);
        string[] v = ["第 1 版", "第 2 版 (等級を公開)", "第 3 版 (取り消し)"];
        for (var i = 0; i < v.Length; i++)
        {
            var bx = 10 + i * 12;
            var by = 34 + i * 26;
            c.Fill(bx, by, 150, 22, i == 1 ? Plum : Slate);
            c.Rect(bx, by, 150, 22, Black);
            c.Text(v[i], bx + 4, by + 5, White, FontSize.Small);
        }
        var k = Loop(t, 5);
        c.Sprite("person", 200, 50, 2);
        c.Text("受入部署", 194, 86, Sky, FontSize.Small);
        if (k < 2.5)
        {
            c.Arrow(196, 62, 166, 70, Red);
            c.Label("閲覧 = 版の表示も含む → 読める", 200, 104, Black, Red);
        }
        else
        {
            c.Label("写しは版オフ + 作り直し", 200, 104, Black, Green);
            c.Text("部署には「版の表示」を外した権限", 200, 118, Silver, FontSize.Small);
        }
        c.Text($"模型: 版あり設計の漏れ {x.P("rh.leak.version")} 組", 10, 124, Orange, FontSize.Small);
    }

    /*================================================================ ステージ 14 */

    private static void RhMatch(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var w = Rw(x);
        var a = w.Applications.First(ap => RehireMatch.ForApplication(w, ap).Count(m => m.Eligible) >= 3);
        c.Window(6, 20, 120, 84, Black, Pink);
        c.Text($"申請 #{a.Id}", 12, 24, Pink, FontSize.Small);
        c.Text($"規程 {a.Pattern}", 12, 38, White, FontSize.Small);
        c.Text(a.Get("希望職種"), 12, 50, White, FontSize.Small);
        c.Text($"{a.Get("希望勤務地")}・週{a.Days}日", 12, 62, White, FontSize.Small);
        c.Text(PixelCanvas.Ellipsis(a.Get("スキル・経験"), 108, FontSize.Small), 12, 74, Silver, FontSize.Small);
        var ms = RehireMatch.ForApplication(w, a).Take(6).ToList();
        for (var i = 0; i < ms.Count; i++)
        {
            var y = 22 + i * 17;
            var p = Ease(P(t, 0.2 + i * 0.2, 0.6));
            c.Text(PixelCanvas.Ellipsis(ms[i].Opening.Title, 110, FontSize.Small), 136, y, ms[i].Eligible ? White : Slate, FontSize.Small);
            if (ms[i].Eligible)
            {
                c.Bar(250, y + 2, 90, 7, ms[i].Score / 100.0 * p, Green);
                c.Text($"{(int)(ms[i].Score * p)}", 346, y, White, FontSize.Small);
            }
            else c.Text("× パターン対象外", 250, y, Red, FontSize.Small);
        }
        c.Text("必須: 規程パターン / 点数: 職種 30・勤務地 25・日数 20・スキル 25", 6, 126, Yellow, FontSize.Small);
    }

    private static void RhPresent(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        Block(c, 8, 50, 70, 22, "提示する", Peach);
        c.Arrow(78, 61, 108, 61, Yellow);
        Gear(c, 112, 50, t);
        Chain(c, [("写しを作る", Green), ("調整台帳", Sky), ("部署に権限", Orange), ("メール", White)], 148, 24, 54, 4, t, 0.45);
        c.Window(150, 60, 226, 54, Black, Sky);
        c.Text("部署から見える写し", 156, 64, Sky, FontSize.Small);
        var hideName = Loop(t, 6) > 3;
        c.Text(hideName ? "表示名: 候補者 #12" : "表示名: 松本 茂", 156, 78, hideName ? Yellow : White, FontSize.Small);
        c.Text(hideName ? "(氏名を非公開にした場合)" : "(氏名を公開している場合)", 156, 90, Silver, FontSize.Small);
        c.Text("職種・勤務地・日数・スキル…", 156, 100, White, FontSize.Small);
        c.Sprite("lock", 340, 92, 1);
        c.Text("元の申請は部署から読めない", 8, 124, Silver, FontSize.Small);
    }

    private static void RhAnswer(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.AppWindow(10, 22, 200, 110, "提示された候補 (製造部)");
        c.Text("候補者 #12  設備保全", 18, 40, Navy, FontSize.Small);
        c.Text("コメント", 18, 58, Navy, FontSize.Small);
        var k = Loop(t, 6);
        c.Rect(70, 56, 132, 24, Slate);
        if (k > 2) c.Text("経験が近い部署で検討", 73, 58, Black, FontSize.Small);
        Block(c, 18, 96, 80, 16, "承認", Green);
        Block(c, 108, 96, 80, 16, "否認", k > 2 ? Red : Silver, k > 2 ? White : Slate);
        c.Text(k > 2 ? "否認できる" : "理由が無いと否認できない", 18, 116, k > 2 ? Green : Orange, FontSize.Small);
        c.Sprite("person", 250, 30, 2);
        c.Text("働き方支援", 240, 66, Peach, FontSize.Small);
        c.Arrow(262, 76, 210, 100, Red);
        if (t > 1) Cross(c, 230, 84, 9);
        c.Window(224, 94, 152, 40, Black, Red);
        c.Text("部署の回答は部署だけ", 230, 98, Red, FontSize.Small);
        c.Text("フローが役割で断る", 230, 112, White, FontSize.Small);
    }

    private static void RhBoard(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var board = Rw(x).Board();
        var groups = new[] { "未提示", "部署回答待ち", "条件調整中", "本人回答待ち", "最終確認待ち", "成約 (契約書待ち)", "契約済", "再提示が必要", "取下げ" };
        int[] colors = [Orange, Yellow, Sky, Lavender, Sky, Green, Green, Orange, Slate];
        c.Text("進捗ボード (申請ごと)", 10, 18, Yellow, FontSize.Small);
        var unit = Math.Min(12, 130 / Math.Max(1, groups.Max(g => board.Count(p => p.Status == g))));
        for (var i = 0; i < groups.Length; i++)
        {
            var n = board.Count(p => p.Status == groups[i]);
            var y = 32 + i * 12;
            var p = Ease(P(t, 0.1 * i, 0.6));
            c.Text(groups[i], 10, y, White, FontSize.Small);
            c.Fill(110, y + 1, (int)(n * unit * p), 8, colors[i]);
            c.Text(n.ToString(), 114 + (int)(n * unit * p), y, colors[i], FontSize.Small);
        }
        var stalled = Rw(x).Stalled(5).Take(3).ToList();
        c.Window(264, 30, 114, 80, Black, Orange);
        c.Text("止まっている", 270, 34, Orange, FontSize.Small);
        for (var i = 0; i < stalled.Count; i++)
            c.Text($"#{stalled[i].App.Id} {stalled[i].StaleDays} 日", 270, 48 + i * 12, White, FontSize.Small);
        c.Text("次に動く人も出す", 270, 94, Silver, FontSize.Small);
    }

    private static void RhReach(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.Text("毎朝 8:00", 10, 20, Sky, FontSize.Small);
        Gear(c, 10, 34, t);
        c.Arrow(40, 44, 80, 44, Sky);
        Block(c, 84, 34, 110, 20, "今日の働きかけ候補", Peach);
        c.Sprite("person", 210, 30, 1);
        c.Text("働き方支援", 228, 34, Peach, FontSize.Small);
        var k = Loop(t, 3) / 3;
        c.Arrow(220, 64, 120, 100, Yellow);
        c.Arrow(240, 64, 320, 100, Yellow);
        Packet(c, 220, 64, 120, 100, k, Yellow);
        Packet(c, 240, 64, 320, 100, k, Yellow);
        Block(c, 56, 102, 128, 18, "本人へ: 確認のお願い", Lavender, White);
        Block(c, 250, 102, 128, 18, "部署へ: 回答のお願い", Sky);
        c.Text($"連絡履歴 {x.P("rh.contacts")} 件 (送った人・日時・相手)", 10, 128, Silver, FontSize.Small);
    }

    private static void RhNotice(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.Fill(20, 24, 200, 110, White);
        c.Fill(20, 24, 200, 12, Sky);
        c.Text("【再雇用支援】雇用条件の確認のお願い", 24, 25, White, FontSize.Small);
        string[] body = ["雇用条件 (第2版) を提示しました。", "アプリで内容を確認し、", "合意または否認してください。", "", "アプリを開く: https://…?case=21"];
        for (var i = 0; i < body.Length; i++) c.Text(body[i], 26, 42 + i * 11, Black, FontSize.Small);
        string[] banned = ["月額 228,000 円", "腰痛のため…", "評価 A"];
        for (var i = 0; i < banned.Length; i++)
        {
            var y = 30 + i * 22;
            c.Text(banned[i], 250, y, Pink, FontSize.Small);
            if (t > 0.6 + i * 0.4) c.Line(246, y + 5, 250 + PixelCanvas.Measure(banned[i], FontSize.Small) + 4, y + 5, Red);
        }
        c.Text("本文には書かない", 250, 98, Red, FontSize.Small);
        c.Text($"機微が入ったメール {x.P("rh.mailleak")} 通", 250, 112, Green, FontSize.Small);
        c.Text($"全 {x.P("rh.notices")} 通を検査", 250, 124, Silver, FontSize.Small);
    }

    /*================================================================ ステージ 15 */

    private static void RhTermsArt(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        (string V, string Body, string Answer, int Color)[] vs =
        [
            ("第 1 版", "週 5 日・月額 240,000", "否認: 週 4 日を希望", Red),
            ("第 2 版", "週 4 日・月額 238,000", "合意", Green),
        ];
        for (var i = 0; i < vs.Length; i++)
        {
            if (t < i * 1.2) break;
            var y = 24 + i * 48;
            c.Window(14, y, 220, 42, Black, vs[i].Color);
            c.Text(vs[i].V, 20, y + 4, Yellow, FontSize.Small);
            c.Text(vs[i].Body, 70, y + 4, White, FontSize.Small);
            c.Label(vs[i].Answer, 20, y + 22, Black, vs[i].Color);
        }
        c.Text("前の版は消さない", 250, 40, Yellow, FontSize.Small);
        c.Text("版・回答・理由・日時", 250, 56, White, FontSize.Small);
        c.Text("→ 雇用条件リスト", 250, 72, Green, FontSize.Small);
        c.Text("→ 合意履歴リスト", 250, 86, Green, FontSize.Small);
        c.Sprite("file", 300, 104, 1);
    }

    private static void RhAgree(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        Chain(c, [("条件を提示", Peach), ("本人: 合意?", White), ("支援: 承認?", Peach), ("成約", Green)], 10, 30, 84, 8, t, 0.6);
        c.Text("開始して承認を待機 (Approvals・標準)", 10, 54, Sky, FontSize.Small);
        c.Window(10, 66, 366, 70, Black, Silver);
        c.Text("合意履歴", 16, 70, Yellow, FontSize.Small);
        string[] rows = ["#21 第1版 本人の合意     否認 「週 4 日を希望」", "#21 第2版 本人の合意     承認", "#21 第2版 働き方支援の承認 承認 「部署・本人とも合意済み」"];
        for (var i = 0; i < rows.Length; i++)
            if (t > 1 + i * 0.6) c.Text(rows[i], 16, 84 + i * 12, i == 0 ? Orange : Green, FontSize.Small);
    }

    private static void Rh30Days(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.Text("1 回の実行で待てるのは 30 日まで", 10, 18, Yellow, FontSize.Small);
        var day = (int)(Loop(t, 6) / 6 * 31);
        for (var d = 0; d < 30; d++)
        {
            var cx = 10 + d % 10 * 26;
            var cy = 34 + d / 10 * 22;
            var col = d < day ? (d >= 25 ? Red : Sky) : Slate;
            c.Fill(cx, cy, 22, 18, col);
            c.Text((d + 1).ToString(), cx + 3, cy + 4, Black, FontSize.Small);
            if (d is 4 or 9) c.Sprite("star", cx + 12, cy - 2, 1);
        }
        c.Text("★ 5 日・10 日で滞留の通知 → 働きかけ", 10, 104, Yellow, FontSize.Small);
        c.Text(day > 30 ? "30 日を超えると止まる" : $"{day} 日目", 280, 60, day > 25 ? Red : White, FontSize.Small);
        c.Text($"合意履歴 {x.P("rh.agreements")} 件", 280, 76, Green, FontSize.Small);
    }

    private static void RhWord(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        (string Name, string Why, int Color, bool Ok)[] ms =
        [
            ("Word テンプレートへ差し込み", "Word Online (Business) はプレミアム", Red, false),
            ("Power Apps の PDF 関数", "試験的。日本語が □□□ になることも", Red, false),
            ("HTML → OneDrive で PDF に変換", "OneDrive for Business (標準)", Green, true),
        ];
        for (var i = 0; i < ms.Length; i++)
        {
            var y = 24 + i * 38;
            var on = t > i * 0.7;
            c.Window(10, y, 300, 32, Black, on ? ms[i].Color : Slate);
            c.Text(ms[i].Name, 18, y + 4, on ? White : Slate, FontSize.Small);
            c.Text(ms[i].Why, 18, y + 16, on ? Silver : Slate, FontSize.Small);
            if (!on) continue;
            if (ms[i].Ok) Check(c, 326, y + 10);
            else Cross(c, 326, y + 10, 10);
        }
    }

    private static void RhPdf(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        Chain(c, [("様式.html", Silver), ("差し込み", Yellow), ("OneDrive", Sky), ("変換 PDF", Orange), ("契約書", Green)], 6, 30, 66, 8, t, 0.5);
        c.Text($"{{{{氏名}}}} {{{{月額}}}} … {x.P("rh.keys")} 項目", 10, 56, Yellow, FontSize.Small);
        c.Fill(240, 64, 90, 74, White);
        c.Rect(240, 64, 90, 74, Black);
        c.TextCenter("再雇用契約書", 285, 68, Black, FontSize.Small);
        for (var i = 0; i < 5; i++) c.Fill(248, 84 + i * 9, 74, 2, Silver);
        c.Sprite("lock", 314, 124, 1);
        c.Text("変換は 2MB まで", 10, 76, White, FontSize.Small);
        c.Text("作成直後は 1 分待つ", 10, 88, White, FontSize.Small);
        c.Text("本人と働き方支援だけに権限", 10, 100, Green, FontSize.Small);
        c.Text("作業ファイルは消す", 10, 112, Silver, FontSize.Small);
    }

    private static void RhESign(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.Window(10, 24, 170, 60, Black, Red);
        c.Text("SharePoint eSignature", 18, 28, White, FontSize.Small);
        c.Text("従量課金の別契約", 18, 42, Silver, FontSize.Small);
        c.Text("→ E1 の範囲外", 18, 56, Red, FontSize.Small);
        if (t > 0.8) Cross(c, 150, 44, 12);
        c.Fill(210, 28, 70, 90, White);
        c.Rect(210, 28, 70, 90, Black);
        c.Circle(258, 100, 9, Red);
        c.Text("印", 253, 95, Red, FontSize.Small);
        c.Text("署名・押印は", 290, 50, White, FontSize.Small);
        c.Text("今の手段のまま", 290, 64, White, FontSize.Small);
        c.Label("合意の証跡: 承認の記録 + 合意履歴", 10, 120, Black, Green);
    }

    /*================================================================ ステージ 16 */

    private static void RhChange(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        (string Old, string New)[] rows =
        [
            ("項目ごとの閲覧の設定", "写しのリスト + 行の権限"),
            ("製品内の承認ボタン", "メールと承認センター"),
            ("帳票のプラグイン", "HTML のひな形 → PDF"),
        ];
        c.Text("現行 (想定)", 20, 18, Silver, FontSize.Small);
        c.Text("E1 で作ると", 230, 18, Green, FontSize.Small);
        for (var i = 0; i < rows.Length; i++)
        {
            var y = 34 + i * 34;
            Block(c, 10, y, 150, 24, rows[i].Old, Slate, White);
            var p = Ease(P(t, 0.3 + i * 0.5, 0.6));
            c.Arrow(164, y + 12, 164 + (int)(54 * p), y + 12, Yellow);
            if (p >= 1) Block(c, 222, y, 156, 24, rows[i].New, Green);
        }
    }

    private static void RhCount(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        (string L, string V, int Color)[] cells =
        [
            ("リスト", x.P("rh.lists"), Green), ("画面", x.P("rh.screens"), Pink), ("フロー", x.P("rh.flows"), Sky),
            ("式", x.P("rh.formulas"), Yellow), ("作るもの", x.P("rh.deliver") + " 種", Peach), ("テスト観点", x.P("rh.tests"), Lavender),
        ];
        for (var i = 0; i < cells.Length; i++)
        {
            var bx = 10 + i % 3 * 124;
            var by = 22 + i / 3 * 56;
            var on = t > i * 0.3;
            c.Window(bx, by, 118, 50, Black, on ? cells[i].Color : Slate);
            c.Text(cells[i].L, bx + 8, by + 6, Silver, FontSize.Small);
            if (on) c.BigText(cells[i].V, bx + 10, by + 20, cells[i].Color, 2);
        }
        c.Text("金額・人日は入れない (ベンダーの見積で決まる)", 10, 134, Silver, FontSize.Small);
    }

    private static void RhTests(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        string[] roles = ["希望者", "受入部署", "働き方支援"];
        var lists = RehireSchema.Permissions.Keys.Take(14).ToList();
        c.Text("役割 × リスト × 読む・書く", 10, 18, Yellow, FontSize.Small);
        for (var r = 0; r < roles.Length; r++) c.Text(roles[r], 10, 40 + r * 22, White, FontSize.Small);
        var n = (int)(t * 12);
        for (var r = 0; r < roles.Length; r++)
            for (var k = 0; k < lists.Count; k++)
            {
                var idx = r * lists.Count + k;
                var bx = 80 + k * 21;
                var by = 36 + r * 22;
                var perm = RehireSchema.Permissions[lists[k]];
                var p = r switch { 0 => perm.Applicant, 1 => perm.Dept, _ => perm.Hr };
                var eff = p.StartsWith('(') ? perm.Everyone : p;
                c.Fill(bx, by, 18, 18, idx < n ? (eff == "-" ? Slate : Green) : Navy);
                c.Rect(bx, by, 18, 18, Black);
            }
        c.Text("緑 = 読める (自分・自部署の行だけを含む) / 灰 = 読めない", 10, 108, Silver, FontSize.Small);
        c.Text($"+ 遷移 × 役割・入力の誤り・漏れの検査 → 全 {x.P("rh.tests")} 件", 10, 122, Yellow, FontSize.Small);
    }

    private static void RhScale(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var years = Math.Max(1, int.TryParse(x.P("rh.years"), out var y) ? y : 10);
        var steps = Math.Min(12, years / 10 + 2);
        var top = 40;
        c.Fill(20, top, 340, 1, Red);
        c.Text("推奨 5,000 (1 リスト)", 260, top - 12, Red, FontSize.Small);
        for (var i = 0; i < steps; i++)
        {
            var yr = (i + 1) * 10;
            var p = Ease(P(t, i * 0.12, 0.4));
            var h = Math.Min(96, (int)(90.0 * yr / years * p));
            var bx = 24 + i * 28;
            c.Fill(bx, 130 - h, 20, h, yr >= years ? Orange : Sky);
            c.Text($"{yr}年", bx, 132, White, FontSize.Small);
        }
        c.Label($"年 80 件なら約 {years} 年で届く → 当面は内側", 120, 56, Black, Yellow);
        c.Text("完了した年度の行は年度のリストへ (点検が楽)", 120, 72, Silver, FontSize.Small);
    }

    private static void RhKit(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var files = RehireKit.Files(Rw(x));
        c.Sprite("box", 300, 80, 3);
        for (var i = 0; i < files.Count; i++)
        {
            var on = t > 0.3 * i;
            var y = 18 + i * 13;
            c.Sprite("file", 10, y, 1);
            c.Text(files[i].Name, 26, y + 2, on ? White : Slate, FontSize.Small);
            if (on) Check(c, 270, y + 2);
        }
        Pico(c, 330, 30, t, 1);
    }

    private static void RhEnd(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        string[] steps = ["設計図", "申請と募集", "項目の鍵", "マッチング", "合意と契約", "見積"];
        for (var i = 0; i < steps.Length; i++)
        {
            var bx = 8 + i * 62;
            var on = t > i * 0.4;
            Block(c, bx, 40, 58, 22, steps[i], on ? Peach : Slate, on ? Black : Silver);
            if (on && i < steps.Length - 1) c.Arrow(bx + 58, 51, bx + 62, 51, Yellow);
        }
        for (var i = 0; i < 6; i++)
            c.Sprite("star", 40 + i * 56, 90 + (int)(Math.Sin(t * 3 + i) * 6), 2);
        Pico(c, 170, 76, t);
        c.TextCenter("次は ミニマム構成 →", 192, 124, Yellow);
    }
}
