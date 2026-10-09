using PpQuest.App.Art;
using PpQuest.App.Engine;
using PpQuest.Core.Fx;
using PpQuest.Core.Kit;
using PpQuest.Core.Knowledge;
using PpQuest.Core.Sim;
using static PpQuest.Core.Pixel.Palette;

namespace PpQuest.App.Scenes;

/// <summary>
/// 工房 (シミュレーター)。題材のサンプルデータ (依頼 6,000 件) で、
/// ライセンスの判定・委任・役割ごとの見え方・フローの要求数を試し、構築キットを書き出す。
/// どれもこのアプリの中の模型で、実際のテナントにはつながない。
/// </summary>
public sealed class WorkshopScene : Scene
{
    public static readonly string[] Tabs = ["ライセンス", "委任", "権限", "フロー", "キット"];

    private readonly Func<Scene> _back;
    private readonly int[] _sel = new int[5];
    private int _rowLimit = E1Facts.DataRowLimitDefault;
    private bool _fixed;
    private string _status = "";
    private IReadOnlyList<string> _written = [];
    private QueryResult? _query;
    private IReadOnlyList<LintItem>? _lint;

    private IReadOnlyList<LintItem> LintItems => _lint ??= KitWriter.Lint(Game.Data);

    public int Tab { get; set; }

    /// <summary>ファイルを書かない (テスト・自動撮影用)。</summary>
    public bool Offline { get; init; }

    public WorkshopScene(Game game, Func<Scene> back, bool offline = false) : base(game)
    {
        _back = back;
        Offline = offline || game.Headless;
        _status = "←→ でタブ、↑↓ で選ぶ。模型 (シミュレーター) なので実際のテナントにはつながりません。";
    }

    private int Count => Tab switch
    {
        0 => E1Facts.Components.Count,
        1 => QueryLab.Presets.Count,
        2 => Game.Data.Users.Count,
        3 => Game.Facts.Flows.Count,
        _ => LintItems.Count,
    };

    public int Selected => _sel[Tab];

    public void Select(int i)
    {
        _sel[Tab] = Math.Clamp(i, 0, Math.Max(0, Count - 1));
        _query = null;
    }

    public int RowLimit
    {
        get => _rowLimit;
        set { _rowLimit = value; _query = null; }
    }

    public bool ShowFixed
    {
        get => _fixed;
        set { _fixed = value; _query = null; }
    }

    /// <summary>委任タブで今選んでいる式の結果。</summary>
    public QueryResult CurrentQuery()
    {
        if (_query is not null) return _query;
        var p = QueryLab.Presets[_sel[1]];
        var f = _fixed && p.Fixed is not null ? p.Fixed : p.Formula;
        return _query = QueryLab.Run(f, Game.Data, Game.Data.UserByRole("一般"), _rowLimit, p);
    }

    public IReadOnlyList<string> WriteKit()
    {
        if (Offline)
        {
            _status = "この画面ではファイルを書きません (自動撮影・テスト中)";
            return [];
        }
        try
        {
            _written = KitWriter.Write(Game.KitDir, Game.Data);
            _status = $"書き出しました: {Game.KitDir}";
            Game.Sfx.Play(Sound.Correct);
        }
        catch (Exception ex)
        {
            _status = "書き出せませんでした: " + ex.Message;
        }
        return _written;
    }

    /*================================================================ 描画 */

    public override void Draw(PixelCanvas c)
    {
        c.Clear(Navy);
        Ui.Hud(c, "工房 (シミュレーター)", $"依頼 {Game.Data.Requests.Count:N0} 件の模型", Pink);
        var tx = 4;
        for (var i = 0; i < Tabs.Length; i++)
        {
            var w = PixelCanvas.Measure(Tabs[i], FontSize.Small) + 10;
            c.Fill(tx, 16, w, 12, i == Tab ? Yellow : Slate);
            c.Text(Tabs[i], tx + 5, 17, Black, FontSize.Small);
            tx += w + 2;
        }
        switch (Tab)
        {
            case 0: DrawLicense(c); break;
            case 1: DrawDelegation(c); break;
            case 2: DrawRoles(c); break;
            case 3: DrawFlows(c); break;
            default: DrawKit(c); break;
        }
        c.Window(2, 150, 380, 64, Navy, Pink);
        var st = PixelCanvas.Wrap(_status, 362, FontSize.Small);
        for (var i = 0; i < st.Count && i < 2; i++) c.Text(st[i], 10, 155 + i * 11, White, FontSize.Small);
        c.Text(Help(), 10, 182, Silver, FontSize.Small);
        c.Text("←→ タブ  ↑↓ 選ぶ  PgUp/PgDn 10 件  Esc もどる", 10, 196, Silver, FontSize.Small);
    }

    private string Help() => Tab switch
    {
        1 => $"1: 上限 500  2: 上限 2,000 (今 {_rowLimit:N0})   F: 直した式 {(_fixed ? "ON" : "OFF")}",
        4 => "Enter: 構築キットを書き出す (マイ ドキュメント\\工房クエスト)",
        2 => "その人でアプリを開いたときの見え方",
        3 => "1 日分の要求の見込み (所有者 1 人がすべて持つ場合)",
        _ => "部品ごとに E1 で使えるか (出典は Learn・ライセンスの CSV)",
    };

    private void List(PixelCanvas c, IReadOnlyList<(string Text, int Color)> items, int width = 120)
    {
        c.Window(2, 30, width, 118, Black, Silver);
        var top = Math.Max(0, Selected - 9);
        for (var i = 0; i < 10 && top + i < items.Count; i++)
        {
            var idx = top + i;
            var y = 34 + i * 11;
            if (idx == Selected) c.Fill(4, y - 1, width - 4, 11, Plum);
            c.Text(PixelCanvas.Ellipsis(items[idx].Text, width - 10, FontSize.Small), 7, y, idx == Selected ? Yellow : items[idx].Color, FontSize.Small);
        }
    }

    private static string TierText(Tier t) => t switch
    {
        Tier.Standard => "E1 で使える",
        Tier.TeamsOnly => "Teams の中でだけ",
        Tier.Premium => "プレミアム (E1 では不可)",
        Tier.NotIncluded => "E1 に含まれない",
        _ => "要確認",
    };

    private static int TierColor(Tier t) => t switch
    {
        Tier.Standard => Green,
        Tier.TeamsOnly => Yellow,
        Tier.Unverified => Orange,
        _ => Red,
    };

    private void DrawLicense(PixelCanvas c)
    {
        var comps = E1Facts.Components;
        List(c, comps.Select(k => (k.Name, TierColor(k.Tier))).ToList(), 150);
        var k = comps[Selected];
        c.Window(154, 30, 228, 118, Black, TierColor(k.Tier));
        c.Text(PixelCanvas.Ellipsis(k.Name, 216, FontSize.Small), 160, 34, Yellow, FontSize.Small);
        c.Label(TierText(k.Tier), 160, 48, Black, TierColor(k.Tier));
        var lines = PixelCanvas.Wrap(k.Note, 214, FontSize.Small);
        for (var i = 0; i < lines.Count && i < 4; i++) c.Text(lines[i], 160, 64 + i * 11, White, FontSize.Small);
        c.Text(PixelCanvas.Ellipsis(k.Source.Replace("https://", ""), 214, FontSize.Small), 160, 112, Slate, FontSize.Small);
        var used = E1Facts.SolutionParts.Contains(k.Id);
        c.Text(used ? "この構成で使う部品" : "この構成では使わない", 160, 126, used ? Green : Silver, FontSize.Small);
        var ok = E1Facts.SolutionParts.All(id => E1Facts.Get(id).Tier == Tier.Standard);
        c.Label(ok ? "構成の判定: すべて標準 → E1 で動く" : "構成の判定: 要確認あり", 160, 137, Black, ok ? Green : Orange);
    }

    private void DrawDelegation(PixelCanvas c)
    {
        List(c, QueryLab.Presets.Select(p => (p.Title, White)).ToList(), 120);
        var r = CurrentQuery();
        c.Window(124, 30, 258, 118, Black, r.Report.Delegable ? Green : Red);
        var f = PixelCanvas.Wrap(r.Formula, 246, FontSize.Small);
        for (var i = 0; i < f.Count && i < 3; i++) c.Text(f[i], 130, 34 + i * 10, _fixed ? Green : Yellow, FontSize.Small);
        var y = 34 + Math.Min(3, f.Count) * 10 + 2;
        c.Label(r.Report.Delegable ? "委任される" : "委任されない", 130, y, Black, r.Report.Delegable ? Green : Red);
        y += 13;
        foreach (var iss in r.Report.Issues.Take(2))
        {
            c.Text(PixelCanvas.Ellipsis("× " + iss.Reason, 246, FontSize.Small), 130, y, Orange, FontSize.Small);
            y += 10;
        }
        if (r.Report.Issues.Count == 0 && r.Preset is { } p) { c.Text(PixelCanvas.Ellipsis(p.Point, 246, FontSize.Small), 130, y, Silver, FontSize.Small); y += 10; }
        y = Math.Max(y + 2, 104);
        c.Text($"アプリの答え: {PixelCanvas.Ellipsis(r.Summary, 170, FontSize.Small)}", 130, y, r.Wrong ? Red : White, FontSize.Small);
        c.Text($"本当の答え  : {PixelCanvas.Ellipsis(r.TrueSummary, 170, FontSize.Small)}", 130, y + 11, Green, FontSize.Small);
        c.Text(r.Report.Delegable ? "SharePoint 側で絞った結果だけを受け取る" : $"先頭 {_rowLimit:N0} 件を受け取って手元で計算", 130, y + 22, Silver, FontSize.Small);
    }

    private void DrawRoles(PixelCanvas c)
    {
        var users = Game.Data.Users;
        List(c, users.Select(u => ($"{u.DisplayName} ({u.Role})", White)).ToList(), 120);
        var v = Game.Facts.Views[Selected];
        AppMock.Draw(c, 126, 32, 254, 92, v, Game.Data, Time);
        var items = (v.Items.Value as FxTable)?.Rows.Count ?? 0;
        c.Text($"アプリの一覧 {items} 件 ({(v.Items.Report.Delegable ? "委任○" : "委任×")})", 126, 126, White, FontSize.Small);
        c.Text($"SP で読める: 隠すだけ {v.SpReadableUiOnly:N0} / 機密を絞る {v.SpReadableItemLevel:N0}", 126, 136, Yellow, FontSize.Small);
    }

    private void DrawFlows(PixelCanvas c)
    {
        var flows = Game.Facts.Flows;
        List(c, flows.Select(f => (f.Name, White)).ToList(), 110);
        var f = flows[Selected];
        c.Window(114, 30, 268, 118, Black, Sky);
        c.Text($"{f.Kind}: {PixelCanvas.Ellipsis(f.Trigger, 200, FontSize.Small)}", 120, 34, Sky, FontSize.Small);
        for (var i = 0; i < f.Steps.Count && i < 8; i++)
        {
            var s = f.Steps[i];
            c.Text(PixelCanvas.Ellipsis(new string(' ', s.Depth * 2) + s.Name, 180, FontSize.Small), 120, 46 + i * 10, White, FontSize.Small);
            if (s.Repeat > 1) c.Text($"×{s.Repeat}", 304, 46 + i * 10, Yellow, FontSize.Small);
            c.Text(PixelCanvas.Ellipsis(s.Connector, 46, FontSize.Small), 332, 46 + i * 10, Green, FontSize.Small);
        }
        c.Text($"1 回 {f.PprPerRun} 要求 × 1 日 {f.RunsPerDay:0.#} 回 = {f.PprPerDay:N0}", 120, 125, Yellow, FontSize.Small);
        var (total, official, _) = FlowSim.Daily(flows);
        c.Text($"5 本の合計 {total:N0} / 上限 {official:N0} (1 人 24 時間)", 120, 135, total <= official ? Green : Red, FontSize.Small);
    }

    private void DrawKit(PixelCanvas c)
    {
        var lint = LintItems;
        List(c, lint.Select(l => (l.Where, l.Ok ? Green : Red)).ToList(), 150);
        var l = lint[Selected];
        c.Window(154, 30, 228, 118, Black, l.Ok ? Green : Red);
        var f = PixelCanvas.Wrap(l.Formula, 216, FontSize.Small);
        for (var i = 0; i < f.Count && i < 6; i++) c.Text(f[i], 160, 34 + i * 10, White, FontSize.Small);
        c.Label(l.Ok ? "構文○ 関数名○ 委任○" : "要確認", 160, 100, Black, l.Ok ? Green : Red);
        c.Text($"{lint.Count(x => x.Ok)} / {lint.Count} 本が確認を通った", 160, 114, Yellow, FontSize.Small);
        c.Text(_written.Count > 0 ? $"{_written.Count} 個のファイルを書き出し済み" : "Enter でキットを書き出す", 160, 128, Silver, FontSize.Small);
    }

    /*================================================================ 操作 */

    public override void Key(Keys key)
    {
        switch (key)
        {
            case Keys.Left:
                Tab = (Tab + Tabs.Length - 1) % Tabs.Length;
                Game.Sfx.Play(Sound.Select);
                break;
            case Keys.Right:
            case Keys.Tab:
                Tab = (Tab + 1) % Tabs.Length;
                Game.Sfx.Play(Sound.Select);
                break;
            case Keys.Up:
                Select(Selected - 1);
                Game.Sfx.Play(Sound.Select);
                break;
            case Keys.Down:
                Select(Selected + 1);
                Game.Sfx.Play(Sound.Select);
                break;
            case Keys.PageUp:
                Select(Selected - 10);
                break;
            case Keys.PageDown:
                Select(Selected + 10);
                break;
            case Keys.D1 when Tab == 1:
                RowLimit = E1Facts.DataRowLimitDefault;
                break;
            case Keys.D2 when Tab == 1:
                RowLimit = E1Facts.DataRowLimitMax;
                break;
            case Keys.F when Tab == 1:
                ShowFixed = !ShowFixed;
                break;
            case Keys.Enter when Tab == 4:
            case Keys.Space when Tab == 4:
                WriteKit();
                break;
            case Keys.Escape:
                Game.Go(_back());
                break;
        }
    }

    public override void Click(int x, int y, MouseButtons button)
    {
        if (button == MouseButtons.Right)
        {
            Game.Go(_back());
            return;
        }
        if (y >= 16 && y < 28)
        {
            var tx = 4;
            for (var i = 0; i < Tabs.Length; i++)
            {
                var w = PixelCanvas.Measure(Tabs[i], FontSize.Small) + 10;
                if (x >= tx && x < tx + w) { Tab = i; return; }
                tx += w + 2;
            }
        }
        if (x < 120 && y >= 34 && y < 144) Select(Math.Max(0, Selected - 9) + (y - 34) / 11);
    }
}
