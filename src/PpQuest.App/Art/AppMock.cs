using PpQuest.App.Engine;
using PpQuest.Core.Fx;
using PpQuest.Core.Sim;
using static PpQuest.Core.Pixel.Palette;

namespace PpQuest.App.Art;

/// <summary>
/// 題材「社内依頼ポータル」のホーム画面の模型。役割ごとの見え方 (RoleView) で、出す部品と一覧の中身が変わる。
/// ステージの絵と工房の「権限」タブの両方で使う。
/// </summary>
public static class AppMock
{
    /// <summary>光らせる場所。</summary>
    public enum Part { None, Header, Gallery, Logs, Dept, Role, Buttons }

    public static int StatusColor(string s) => s switch
    {
        "受付" => Sky,
        "対応中" => Orange,
        "承認待ち" => Lavender,
        "完了" => Green,
        _ => Red,
    };

    private static string Ui(RoleView? v, string control) => v?.Ui.FirstOrDefault(u => u.Rule.Control == control).Value ?? "true";

    public static void Draw(PixelCanvas c, int x, int y, int w, int h, RoleView? v, SampleData d, double t, Part flash = Part.None)
    {
        var on = (int)(t * 3) % 2 == 0;
        c.Fill(x, y, w, h, White);
        c.Rect(x - 1, y - 1, w + 2, h + 2, Black);
        // ヘッダー
        c.Fill(x, y, w, 13, Sky);
        c.Text("社内依頼ポータル", x + 3, y + 1, White, FontSize.Small);
        var who = v is null ? "" : $"{v.User.DisplayName} ({v.Role})";
        c.Text(who, x + w - PixelCanvas.Measure(who, FontSize.Small) - 3, y + 1, Yellow, FontSize.Small);
        if (flash == Part.Header && on) c.Rect(x, y, w, 13, Red);

        // 部署 (リスト 3)
        var dy = y + 15;
        var depts = d.Departments.Items.Select(r => (string)r["部署名"]!).ToList();
        var cw = (w - 4) / Math.Max(1, depts.Count);
        for (var i = 0; i < depts.Count; i++)
        {
            var mine = v is not null && depts[i] == v.User.Department;
            c.Fill(x + 2 + i * cw, dy, cw - 2, 9, mine ? Peach : Silver);
            c.Text(Short(depts[i], 3), x + 3 + i * cw, dy, Black, FontSize.Small);
        }
        if (flash == Part.Dept && on) c.Rect(x + 1, dy - 1, w - 2, 11, Red);

        // 依頼 (リスト 1)
        var gx = x + 2;
        var gy = dy + 12;
        var gw = (int)(w * 0.6);
        var gh = h - (gy - y) - 14;
        c.Fill(gx, gy, gw, gh, Peach);
        var rows = v?.Items.Value is FxTable tb ? tb.Rows : d.Requests.Items.TakeLast(20).Reverse().ToList();
        var showAmount = Ui(v, "colAmount") == "true";
        var maxRows = gh / 10;
        for (var i = 0; i < rows.Count && i < maxRows; i++)
        {
            var r = rows[i];
            var ry = gy + 1 + i * 10;
            var st = ((ChoiceValue)r["状態"]!).Value;
            if (i == 0) c.Fill(gx, ry - 1, gw, 10, White);
            c.Fill(gx + 1, ry, 3, 8, StatusColor(st));
            c.Text(Short((string)r["件名"]!, showAmount ? 11 : 15), gx + 6, ry - 1, Black, FontSize.Small);
            if (showAmount) c.Text(r["金額"] is double a ? $"{a / 10000:0}万" : "-", gx + gw - 26, ry - 1, Navy, FontSize.Small);
            if ((bool)r["機密"]! && Ui(v, "icoSecret") == "true") c.Fill(gx + gw - 4, ry + 1, 3, 5, Red);
        }
        if (flash == Part.Gallery && on) c.Rect(gx - 1, gy - 1, gw + 2, gh + 2, Red);

        // 作業記録 (リスト 2): 一覧の先頭の依頼の子
        var lx = gx + gw + 3;
        var lw = x + w - lx - 2;
        c.Fill(lx, gy, lw, gh, Silver);
        c.Text("作業記録", lx + 2, gy, Navy, FontSize.Small);
        if (rows.Count > 0)
        {
            var id = Convert.ToInt32(rows[0]["ID"]);
            var logs = d.WorkLogs.Items.Where(l => ((LookupValue)l["対象依頼"]!).Id == id).Take(Math.Max(0, gh / 10 - 1)).ToList();
            for (var i = 0; i < logs.Count; i++) c.Text(Short((string)logs[i]["内容"]!, 6), lx + 2, gy + 10 + i * 10, Black, FontSize.Small);
            if (logs.Count == 0) c.Text("(なし)", lx + 2, gy + 10, Slate, FontSize.Small);
        }
        if (flash == Part.Logs && on) c.Rect(lx - 1, gy - 1, lw + 2, gh + 2, Red);

        // ボタン
        var by = y + h - 12;
        var bx = x + 2;
        foreach (var (ctl, label) in new[] { ("btnNew", "新規"), ("btnApprove", "承認"), ("tabReport", "集計"), ("btnAdmin", "管理") })
        {
            if (Ui(v, ctl) != "true") continue;
            var bw = PixelCanvas.Measure(label, FontSize.Small) + 8;
            c.Fill(bx, by, bw, 10, ctl == "btnApprove" ? Lavender : Sky);
            c.Text(label, bx + 4, by - 1, White, FontSize.Small);
            bx += bw + 3;
        }
        if (v is not null) c.Text($"役割: {v.Role}", x + w - 64, by - 1, Navy, FontSize.Small);
        if (flash == Part.Buttons && on) c.Rect(x + 1, by - 1, w - 2, 12, Red);
        if (flash == Part.Role && on) c.Rect(x + w - 66, by - 1, 64, 12, Red);
    }

    private static string Short(string s, int max) => s.Length <= max ? s : s[..max] + "…";
}
