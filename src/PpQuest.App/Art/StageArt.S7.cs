using PpQuest.App.Engine;
using PpQuest.Core.Fx;
using PpQuest.Core.Knowledge;
using PpQuest.Core.Sim;
using static PpQuest.Core.Pixel.Palette;

namespace PpQuest.App.Art;

/// <summary>ステージ 7〜10 (書き込みとエラー・役割と権限・フロー・連携と運用)。</summary>
public static partial class StageArt
{
    /*================================================================ ステージ 7 */

    private static void WrPatch(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Text("Patch(依頼, Defaults(依頼), { … })", 10, 18, Yellow, FontSize.Small);
        (string Col, string Shape, int Color)[] rows =
        [
            ("件名 (テキスト)", "\"VPN に入れない\"", Green),
            ("状態 (選択肢)", "{Value: \"受付\"}", Orange),
            ("部署 (参照)", "{Id: 6, Value: \"情報システム部\"}", Sky),
            ("依頼者 (ユーザー)", "{Claims: \"i:0#.f|membership|…\", Email: …}", Pink),
            ("期限 (日付)", "dteDue.SelectedDate", Green),
            ("機密 (はい/いいえ)", "chkSecret.Checked", Green),
        ];
        for (var i = 0; i < rows.Length; i++)
        {
            if (t < i * 0.3) break;
            var y = 32 + i * 16;
            c.Text(rows[i].Col, 10, y, White, FontSize.Small);
            c.Label(PixelCanvas.Ellipsis(rows[i].Shape, 210, FontSize.Small), 150, y, Black, rows[i].Color);
        }
        c.Text("複合型の列はレコードの形で渡す", 10, 130, Silver, FontSize.Small);
    }

    private static void WrForm(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.Fill(10, 22, 170, 100, White);
        c.Fill(10, 22, 170, 10, Sky);
        c.Text("frmRequest", 14, 22, White, FontSize.Small);
        string[] fields = ["件名", "種別", "期限", "金額", "機密"];
        for (var i = 0; i < fields.Length; i++)
        {
            c.Text(fields[i], 16, 36 + i * 14, Navy, FontSize.Small);
            c.Rect(60, 36 + i * 14, 110, 11, Slate);
        }
        var k = Loop(t, 4);
        Block(c, 60, 108, 60, 12, "保存", Sky, White);
        c.Arrow(182, 70, 220, k < 2 ? 46 : 96, White);
        Block(c, 224, 38, 150, 18, "OnSuccess: 戻る", k < 2 ? Green : Slate);
        Block(c, 224, 88, 150, 18, "OnFailure: 理由を出す", k >= 2 ? Red : Slate, White);
        c.Text("SubmitForm(frmRequest)", 224, 64, Yellow, FontSize.Small);
    }

    private static void WrError(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        CodeBox(c, ["IfError(", "    Patch(依頼, galRequests.Selected, {状態: {Value: \"対応中\"}}),", "    Notify(\"更新できませんでした: \" & FirstError.Message, NotificationType.Error),", "    Notify(\"承認しました\", NotificationType.Success))"], 6, 20, 372, t);
        if (t > 1.5)
        {
            c.Fill(60, 86, 260, 16, Red);
            c.Text("更新できませんでした: 権限がありません", 66, 88, White, FontSize.Small);
        }
        c.Text("App.OnError: Trace(…); Error(FirstError) で全体を記録", 10, 114, Silver, FontSize.Small);
    }

    private static void WrBulk(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.Text("ForAll(Filter(依頼, 状態.Value = \"対応中\", 期限 < …) As r,", 10, 20, Yellow, FontSize.Small);
        c.Text("       Patch(依頼, r, {状態: {Value: \"差戻し\"}}))", 10, 32, Yellow, FontSize.Small);
        var n = (int)(t * 6) % 30;
        for (var i = 0; i < 30; i++)
        {
            var col = i < n ? Red : Orange;
            c.Fill(10 + (i % 15) * 24, 50 + i / 15 * 16, 20, 12, col);
        }
        c.Text("1 行ずつ Patch → 件数が多いと遅い・2,000 件の上限に注意", 10, 94, White, FontSize.Small);
        c.Text("大量の更新はフローに任せる方が安全", 10, 108, Silver, FontSize.Small);
    }

    private static void WrCustomForm(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.Fill(10, 22, 220, 100, White);
        c.Fill(10, 22, 220, 12, Green);
        c.Text("Microsoft Lists: 依頼", 14, 23, White, FontSize.Small);
        for (var i = 0; i < 6; i++) c.Fill(14, 40 + i * 12, 212, 9, i % 2 == 0 ? Silver : White);
        if (t > 1)
        {
            c.Fill(150, 30, 100, 92, White);
            c.Rect(150, 30, 100, 92, Pink);
            c.Fill(150, 30, 100, 10, Pink);
            c.Text("Power Apps", 154, 30, White, FontSize.Small);
            for (var i = 0; i < 4; i++) c.Rect(156, 46 + i * 16, 88, 11, Slate);
        }
        c.Text("リストの「統合 → Power Apps → フォームのカスタマイズ」", 10, 128, Yellow, FontSize.Small);
    }

    /*================================================================ ステージ 8 */

    private static void RlRole(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var u = x.Data.UserByRole("担当者");
        c.Sprite("person", 16, 30, 2);
        c.Text(u.Email, 10, 56, White, FontSize.Small);
        c.Arrow(110, 40, 150, 40, Yellow);
        c.Window(152, 22, 224, 82, Black, Yellow);
        c.Text("権限 リスト (メール: インデックス)", 158, 26, Yellow, FontSize.Small);
        var rows = x.Data.AppRoles.Items;
        for (var i = 0; i < rows.Count && i < 6; i++)
        {
            var hit = (string)rows[i]["メール"]! == u.Email && t > 1;
            if (hit) c.Fill(156, 39 + i * 10, 216, 10, Plum);
            c.Text($"{Short((string)rows[i]["メール"]!, 18)} {((ChoiceValue)rows[i]["役割"]!).Value}", 158, 39 + i * 10, hit ? Yellow : White, FontSize.Small);
        }
        c.Text("CurrentRole = LookUp(権限, メール = CurrentUserEmail).役割.Value", 8, 112, Green, FontSize.Small);
        c.Text($"→ \"{x.Facts.Views.First(v => v.User == u).Role}\"", 8, 124, White, FontSize.Small);
    }

    private static void RlUi(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var v = x.View((int)(t / 2) % 2 == 0 ? "承認者" : "一般");
        c.Text($"{v.User.DisplayName} ({v.Role}) で見ると", 10, 18, Yellow, FontSize.Small);
        for (var i = 0; i < v.Ui.Count; i++)
        {
            var (rule, value) = v.Ui[i];
            var y = 32 + i * 14;
            c.Text(rule.Label, 10, y, White, FontSize.Small);
            c.Text($"{rule.Property}", 120, y, Silver, FontSize.Small);
            var on = value is "true" or "Edit";
            c.Label(value, 200, y, Black, on ? Green : Slate);
        }
    }

    private static void RlPreview(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        string[] roles = ["管理者", "承認者", "担当者", "一般"];
        var role = roles[(int)(t / 1.5) % 4];
        AppMock.Draw(c, 8, 18, 250, 124, x.View(role), x.Data, t);
        for (var i = 0; i < roles.Length; i++)
        {
            var v = x.View(roles[i]);
            c.Label($"{roles[i]} {(v.Items.Value as FxTable)?.Rows.Count ?? 0} 件", 266, 26 + i * 18, Black, roles[i] == role ? Yellow : Silver);
        }
        Tag(c, "シミュレーター", 290, 120, true);
    }

    private static void RlHole(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var v = x.View("一般");
        c.Window(8, 22, 170, 64, Black, Pink);
        c.Text("アプリで見える", 14, 26, Pink, FontSize.Small);
        c.TextCenter($"{(v.Items.Value as FxTable)?.Rows.Count ?? 0} 件", 92, 46, White, FontSize.Normal);
        c.Window(204, 22, 172, 64, Black, Red);
        c.Text("リストを直接開くと", 210, 26, Red, FontSize.Small);
        c.TextCenter($"{v.SpReadableUiOnly:N0} 件", 290, 46, Red, FontSize.Normal);
        if (t > 1) c.Sprite("ghost", 270, 64, 1);
        c.Text("Visible で隠すのは見せ方。セキュリティではない", 10, 98, Yellow, FontSize.Small);
        c.Text("本当の権限は SharePoint の権限で決まる", 10, 112, White, FontSize.Small);
    }

    private static void RlItem(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var (all, secret) = RoleSim.UniquePermissionScopes(x.Data);
        c.Text("行ごとの固有の権限の数", 10, 18, Yellow, FontSize.Small);
        var max = (double)Math.Max(all, E1Facts.UniquePermsRecommended);
        var g = Ease(P(t, 0.2, 1.2));
        c.Text("全部の行", 10, 36, White, FontSize.Small);
        c.Fill(90, 37, (int)(260 * g * all / max) + 1, 12, Red);
        c.Text($"{all:N0}", 94 + (int)(260 * g * all / max), 36, White, FontSize.Small);
        c.Text("機密だけ", 10, 58, White, FontSize.Small);
        c.Fill(90, 59, (int)(260 * g * secret / max) + 1, 12, Green);
        c.Text($"{secret:N0}", 94 + (int)(260 * g * secret / max), 58, White, FontSize.Small);
        var rx = 90 + (int)(260 * E1Facts.UniquePermsRecommended / max);
        c.Fill(rx, 30, 2, 46, Yellow);
        c.Text("推奨 5,000", rx - 30, 78, Yellow, FontSize.Small);
        var v = x.View("一般");
        c.Text($"一般の人が読める件数: 隠すだけ {v.SpReadableUiOnly:N0} → 機密を絞ると {v.SpReadableItemLevel:N0}", 10, 100, White, FontSize.Small);
        Tag(c, "シミュレーター", 300, 126, true);
    }

    private static void RlGroups(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        Block(c, 10, 30, 150, 20, "Microsoft Entra のグループ", Lavender);
        c.Arrow(162, 40, 210, 40, White);
        Block(c, 212, 30, 160, 20, "Office 365 Groups (標準)", Green);
        c.Text("Office365Groups.ListGroupMembers(グループ ID).value", 10, 60, Yellow, FontSize.Small);
        c.Text("→ 自分のメールが入っていれば管理者", 10, 72, White, FontSize.Small);
        c.Text("1 接続 60 秒に 100 回まで → 名前付き数式で 1 回だけ", 10, 96, Orange, FontSize.Small);
        c.Text("リストで持つ (今回) か、グループで持つかを選ぶ", 10, 110, Silver, FontSize.Small);
    }

    /*================================================================ ステージ 9 */

    private static void FlowSteps(PixelCanvas c, FlowDesign f, double t, int y0 = 30, int max = 9, bool title = true)
    {
        if (title) c.Text($"{f.Name} ({f.Kind})  1 回 {f.PprPerRun} 要求", 10, 18, Yellow, FontSize.Small);
        for (var i = 0; i < f.Steps.Count && i < max; i++)
        {
            if (t < i * 0.3) break;
            var s = f.Steps[i];
            var y = y0 + i * 12;
            var col = s.Connector switch
            {
                "SharePoint" => Green,
                "Approvals" => Lavender,
                "Microsoft Teams" => Pink,
                "Office 365 Outlook" => Sky,
                "組み込み" => Silver,
                _ => Orange,
            };
            c.Fill(10 + s.Depth * 12, y + 1, 6, 8, col);
            c.Text(PixelCanvas.Ellipsis(s.Name, 220 - s.Depth * 12, FontSize.Small), 20 + s.Depth * 12, y, White, FontSize.Small);
            c.Text(s.Repeat > 1 ? $"× {s.Repeat}" : "", 250, y, Yellow, FontSize.Small);
            c.Text(Short(s.Connector, 10), 290, y, col, FontSize.Small);
        }
    }

    private static FlowDesign Flow(ArtContext x, string id) => x.Facts.Flows.First(f => f.Id == id);

    private static void FlTrigger(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var f = Flow(x, "approve");
        FlowSteps(c, f, t, 30, 5);
        c.Text("トリガー条件:", 10, 98, Yellow, FontSize.Small);
        c.Text("@equals(triggerOutputs()?['body/状態/Value'], '承認待ち')", 10, 110, Green, FontSize.Small);
        c.Text("更新 → また発火 → 更新 … の無限ループを防ぐ", 10, 124, White, FontSize.Small);
    }

    private static void FlApproval(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.Sprite("person", 14, 40, 2);
        c.Text("依頼者", 10, 66, White, FontSize.Small);
        c.Arrow(46, 50, 120, 50, Yellow);
        Block(c, 122, 40, 120, 20, "開始して承認を待機", Lavender);
        c.Arrow(244, 50, 300, 50, Yellow);
        c.Sprite("hakase", 306, 36, 2);
        c.Text("部長", 310, 66, White, FontSize.Small);
        var days = Math.Min(30, (int)(t * 6));
        c.Fill(10, 86, 364, 8, Slate);
        c.Fill(10, 86, (int)(364 * days / 30.0), 8, days >= 30 ? Red : Lavender);
        c.Text($"待機 {days} 日 / 上限 30 日 (1 回の実行の長さ)", 10, 98, White, FontSize.Small);
        c.Text("結果 → リストへ書き戻し・Teams のカード・メール", 10, 114, Green, FontSize.Small);
    }

    private static void FlOdata(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        FlowSteps(c, Flow(x, "remind"), t, 30, 7);
        c.Text("フィルター クエリ: DueDate le '…' and Status ne '完了'", 10, 118, Green, FontSize.Small);
        Tag(c, "シミュレーター", 300, 130, true);
    }

    private static void FlPaging(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var done = int.Parse(x.P("done.count").Replace(",", ""));
        c.Text($"完了 {done:N0} 件を数える (Low のページング上限 5,000 件)", 10, 18, Yellow, FontSize.Small);
        var chunks = (int)Math.Ceiling(done / 5000.0);
        var w = 360.0 / done;
        var shown = Math.Min(chunks, (int)(t / 1) + 1);
        for (var i = 0; i < shown; i++)
        {
            var n = Math.Min(5000, done - i * 5000);
            c.Fill(10 + (int)(i * 5000 * w), 36, (int)(n * w) - 2, 18, i == 0 ? Sky : Lavender);
            c.Text($"{i + 1} 回目 {n:N0}", Math.Min(300, 14 + (int)(i * 5000 * w)), 58 + i * 0, White, FontSize.Small);
        }
        FlowSteps(c, Flow(x, "count"), 99, 76, 5, false);
    }

    private static void FlPpr(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var flows = x.Facts.Flows;
        var (total, official, _) = FlowSim.Daily(flows);
        c.Text("1 日の要求の見込み (所有者 1 人がすべて持つ場合)", 10, 18, Yellow, FontSize.Small);
        var max = (double)official;
        var x0 = 10.0;
        for (var i = 0; i < flows.Count; i++)
        {
            var g = Ease(P(t, i * 0.3, 0.6));
            var w = 360 * flows[i].PprPerDay / max * g;
            c.Fill((int)x0, 34, Math.Max(1, (int)w), 16, i switch { 0 => Lavender, 1 => Sky, 2 => Orange, 3 => Green, _ => Pink });
            c.Text($"{flows[i].Name} {flows[i].PprPerDay:N0}", 10 + (i % 2) * 186, 58 + i / 2 * 12, White, FontSize.Small);
            x0 += w;
        }
        c.Fill(369, 30, 2, 24, Red);
        c.Text("上限", 346, 20, Red, FontSize.Small);
        c.Text($"合計 {total:N0} / 上限 {official:N0}", 10, 100, Green, FontSize.Small);
        c.Text("1 ページ 100 件などの仮定を含む見込み (実測ではない)", 10, 114, Silver, FontSize.Small);
        Tag(c, "シミュレーター", 300, 128, true);
    }

    private static void FlPerm(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        FlowSteps(c, Flow(x, "secret"), t, 30, 6);
        c.Text("POST …/items(ID)/breakroleinheritance", 10, 108, Green, FontSize.Small);
        c.Text("SharePoint コネクタの標準アクション (HTTP コネクタはプレミアム)", 10, 122, White, FontSize.Small);
    }

    /*================================================================ ステージ 10 */

    private static void OpForms(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        Chain(c, [("Forms", Green), ("依頼 リスト", Orange), ("Planner", Sky), ("Teams", Pink)], 10, 40, 82, 12, t, 0.5);
        c.Text("Forms のコネクタは Power Automate だけ (Power Apps からは使えない)", 10, 80, Yellow, FontSize.Small);
        c.Text("社外の人の申込みも受けられる (フォームの設定による)", 10, 94, Silver, FontSize.Small);
    }

    private static void OpTeams(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.Fill(10, 22, 240, 108, White);
        c.Fill(10, 22, 30, 108, Lavender);
        c.Fill(40, 22, 210, 12, Lavender);
        c.Text("Teams: 依頼ポータル タブ", 44, 23, White, FontSize.Small);
        AppMock.Draw(c, 44, 38, 202, 88, x.View("担当者"), x.Data, t);
        c.Window(258, 40, 118, 70, White, Lavender);
        c.Text("承認のカード", 264, 44, Navy, FontSize.Small);
        Block(c, 264, 86, 48, 14, "承認", Green);
        Block(c, 318, 86, 52, 14, "却下", Red, White);
    }

    private static void OpShare(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        Block(c, 10, 30, 160, 20, "アプリの共有", Pink);
        Block(c, 210, 30, 166, 20, "SharePoint の権限", Green);
        var k = Loop(t, 4);
        if (k < 2)
        {
            Check(c, 80, 60);
            Cross(c, 290, 58, 8, Red);
            c.Text("アプリは開けるが一覧が空", 10, 84, Red, FontSize.Small);
        }
        else
        {
            Check(c, 80, 60);
            Check(c, 290, 60);
            c.Text("両方そろえて渡す", 10, 84, Green, FontSize.Small);
        }
    }

    private static void OpOwner(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.Sprite("person", 20, 30, 2);
        c.Text("所有者", 16, 56, White, FontSize.Small);
        if (t > 1) { Cross(c, 20, 30, 16, Red); c.Text("退職", 50, 36, Red, FontSize.Small); }
        c.Arrow(70, 44, 140, 44, t > 1 ? Red : White);
        Block(c, 142, 34, 120, 20, t > 1 ? "フローが止まる" : "フロー", t > 1 ? Red : Sky, White);
        c.Text("対策: 運用のアカウント・共同所有者", 10, 80, Green, FontSize.Small);
        c.Text($"{E1Facts.IdleTurnOffDays} 日動かないフローは止められることがある", 10, 94, Yellow, FontSize.Small);
        c.Text("エラーが 14 日続くフローも止められる", 10, 108, Silver, FontSize.Small);
    }

    private static void OpKit(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        string[] files = ["01_SharePointリスト作成.ps1", "02_App.Formulas.txt", "03_コントロールの式.txt", "04_フロー設計.md", "05_構築手順書.html"];
        for (var i = 0; i < files.Length; i++)
        {
            if (t < i * 0.4) break;
            c.Sprite("file", 14, 24 + i * 20, 1);
            c.Text(files[i], 32, 26 + i * 20, White, FontSize.Small);
        }
        c.Text("工房 → キット → Enter", 220, 40, Yellow, FontSize.Small);
        c.Text("実テナントでは未検証", 220, 56, Orange, FontSize.Small);
    }

    private static void OpEnd(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        for (var i = 0; i < 40; i++) c.Pixel((i * 97) % 384, Top + (i * 53) % 60, (i + (int)(t * 4)) % 5 == 0 ? Yellow : Silver);
        (string Icon, string Label)[] steps = [("key", "E1"), ("db", "リスト"), ("file", "数式"), ("app", "4 リスト"), ("shield", "委任"), ("star", "デザイン"), ("box", "保存"), ("lock", "権限"), ("gear", "フロー"), ("tree", "運用")];
        var y = 92;
        c.Fill(6, y + 20, 372, 3, Peach);
        for (var i = 0; i < steps.Length; i++)
        {
            var sx = 10 + i * 37;
            var (w, h) = PixelCanvas.SpriteSize(steps[i].Icon);
            var lit = t > i * 0.3;
            c.Sprite(steps[i].Icon, sx + (14 - w) / 2, y + 18 - h, 1, false, lit ? null : "05152535455565768595a5b5c5d5e5f5");
            c.TextCenter(steps[i].Label, sx + 7, y + 26 + i % 2 * 12, lit ? White : Slate, FontSize.Small);
        }
        Pico(c, L(4, 340, Ease(P(t, 0, 3.4))), 58, t, 2);
        if (t > 3.5) c.LabelCenter("全行程クリア!", 192, 24, Black, Yellow, FontSize.Normal);
    }
}
