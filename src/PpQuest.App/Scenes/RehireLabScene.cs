using PpQuest.App.Engine;
using PpQuest.Core.Kit;
using PpQuest.Core.Rehire;
using static PpQuest.Core.Pixel.Palette;

namespace PpQuest.App.Scenes;

/// <summary>
/// 再雇用支援の工房 (シミュレーター)。申請の確かめ・権限の漏れの検査・公開項目の切替・マッチング・調整の遷移・契約書・見積の資料を試す。
/// この画面だけの模型 (申請 48 件) を持ち、操作すると模型の中身が変わる。実際のテナントにはつながない。
/// </summary>
public sealed class RehireLabScene : Scene
{
    public static readonly string[] Tabs = ["申請", "権限", "公開項目", "マッチング", "調整", "契約書", "見積", "キット", "構成案"];
    public static readonly string[] EstimateViews = ["作るもの", "変化", "要件", "制約"];

    private readonly Func<Scene> _back;
    private readonly int[] _sel = new int[Tabs.Length + EstimateViews.Length + 3];
    private RehireWorld _w = RehireData.Build();
    private IReadOnlyList<InputCase> _inputs = [];
    private readonly Dictionary<(string, SecurityDesign), AccessReport> _reports = [];
    private IReadOnlyList<LintItem>? _lint;
    private IReadOnlyList<string> _written = [];
    private string _status;

    public int Tab { get; set; }

    /// <summary>見積タブの中の表示 (作るもの・変化・要件・制約)。</summary>
    public int EstimateView { get; set; }

    public SecurityDesign Design { get; set; } = SecurityDesign.Recommended;

    public bool Offline { get; init; }

    public RehireWorld World => _w;

    public string Status => _status;

    public RehireLabScene(Game game, Func<Scene> back, bool offline = false) : base(game)
    {
        _back = back;
        Offline = offline || game.Headless;
        _inputs = RehireData.InputCases(_w);
        _status = "再雇用支援の模型 (申請 48 件・募集 14 件)。操作すると模型の中身が変わります。Del で初めの状態に戻します。";
    }

    private int SelIndex => Tab == 6 ? Tabs.Length + EstimateView : Tab == 8 ? Tabs.Length + EstimateViews.Length + (int)PlanView : Tab;

    /// <summary>構成案タブで見ている案 (推奨・標準・ミニマム)。</summary>
    public PlanKind PlanView { get; set; } = PlanKind.Minimum;

    private IReadOnlyList<Plan>? _plans;

    public IReadOnlyList<Plan> Plans => _plans ??= RehirePlans.All(RehireData.Build());

    /// <summary>構成案タブの行 (見出し・詳しい説明・色)。</summary>
    public IReadOnlyList<(string Text, int Color, string Title, string Detail)> PlanRows()
    {
        var p = Plans[(int)PlanView];
        var rows = new List<(string, int, string, string)>
        {
            ("概要", White, p.Name, p.Summary),
        };
        var cmp = RehirePlans.Compare(RehireData.Build());
        string[] keys = ["SharePoint リスト", "Microsoft Forms のフォーム", "リストのビュー (手作業用)", "画面", "アプリの式", "クラウドフロー", "フローの手順の合計", "行の固有の権限を付けるリスト"];
        rows.Add(("作るもの", White, "作るものの個数", string.Join(" / ", cmp.Where(x => keys.Contains(x.Item)).Select(x => $"{x.Item.Replace("Microsoft ", "").Replace(" (手作業用)", "")} {x.Counts[(int)PlanView]}"))));
        foreach (var r in p.Requirements)
        {
            var req = RehireEstimate.Requirements.First(x => x.No == r.No);
            rows.Add(($"要件 {r.No} {req.Text}", VerdictColor(r.Verdict), $"要件 {r.No}: {RehireFacts.VerdictText(r.Verdict)}", req.Text + " → " + r.How));
        }
        foreach (var m in p.Manual)
            rows.Add(($"手作業 {m.Name}", Orange, $"手作業 {m.Name} (年 {m.HoursPerYear:0.0} 時間)", $"{m.How}。1 回 {m.Minutes:0} 分 × 年 {m.PerYear:0} 回 (目安)。{(m.Risk.Length > 0 ? "起きやすいこと: " + m.Risk + "。防ぎ方: " + m.Guard : "")}"));
        foreach (var r in p.Risks) rows.Add(($"注意 {r}", Pink, "気をつけること", r));
        foreach (var (step, add) in RehirePlans.Upgrade) rows.Add((step, Sky, step, add));
        return rows;
    }

    public int Selected => _sel[SelIndex];

    private IReadOnlyList<LintItem> Lint => _lint ??= RehireEstimate.Lint();

    private IReadOnlyList<RehireApplication> ActiveApps => _w.Applications.Where(a => a.State is "受付" or "調整中").ToList();

    private IReadOnlyList<MatchCase> ContractCases => _w.Cases.Where(c => c.State is RehireStates.Concluded or RehireStates.Contracted).ToList();

    private int Count => Tab switch
    {
        0 => _inputs.Count,
        1 => _w.Users.Count,
        2 => RehireSchema.Fields.Count,
        3 => ActiveApps.Count,
        4 => _w.Applications.Count,
        5 => ContractCases.Count,
        6 => EstimateView switch
        {
            0 => RehireEstimate.Deliverables(_w).Count,
            1 => RehireEstimate.Changes.Count,
            2 => RehireEstimate.Requirements.Count,
            _ => RehireFacts.Limits.Count,
        },
        7 => Lint.Count,
        _ => PlanRows().Count,
    };

    public void Select(int i) => _sel[SelIndex] = Math.Clamp(i, 0, Math.Max(0, Count - 1));

    public void ResetWorld()
    {
        _w = RehireData.Build();
        _inputs = RehireData.InputCases(_w);
        _reports.Clear();
        _status = "模型を初めの状態に戻しました。";
    }

    private AccessReport Report(RUser u, SecurityDesign d)
    {
        if (!_reports.TryGetValue((u.Email, d), out var r)) _reports[(u.Email, d)] = r = RehireSecurity.Check(_w, u, d);
        return r;
    }

    private void Changed() => _reports.Clear();

    /*================================================================ 操作 */

    /// <summary>申請タブ: 選んだ入力例で申請する。</summary>
    public Validation SubmitSelected()
    {
        var c = _inputs[_sel[0]];
        var (app, check) = _w.Submit(c.Caller, new Dictionary<string, string>(c.Values));
        _status = app is null ? "受け付けませんでした: " + string.Join(" / ", check.Errors) : $"受け付けました: 申請 #{app.Id}。もう一度押すと「受付済み」で断られます。";
        Changed();
        return check;
    }

    /// <summary>公開項目タブ: 選んだ項目の公開を切り替える (withReason なら理由つき)。</summary>
    public string TogglePublish(bool withReason)
    {
        var f = RehireSchema.Fields[_sel[2]];
        var now = _w.Publish[f.Name];
        var err = _w.SetPublish(_w.Hr, f.Name, !now, withReason ? "本人の同意を確認した (工房で切替)" : "");
        _status = err.Length > 0 ? "変えられません: " + err : $"{f.Name} を{(now ? "非公開" : "公開")}にしました。進行中の写し {_w.Projections.Count} 件を作り直しました (フロー「公開項目の再反映」)。";
        Changed();
        return err;
    }

    /// <summary>マッチングタブ: いちばん点数の高い (まだ提示していない) 募集へ提示する。</summary>
    public string PresentBest()
    {
        var apps = ActiveApps;
        if (apps.Count == 0) return _status = "提示できる申請がありません";
        var a = apps[Math.Min(_sel[3], apps.Count - 1)];
        var best = RehireMatch.ForApplication(_w, a).FirstOrDefault(m => m.Eligible && _w.Cases.All(c => c.App.Id != a.Id || c.Opening.Id != m.Opening.Id || c.Closed));
        if (best is null) return _status = "受け入れ対象の募集がありません (規程パターンが合わない)";
        var (c, err) = _w.Present(_w.Hr, a, best.Opening);
        _status = c is null ? "提示できません: " + err : $"申請 #{a.Id} を {best.Opening.Title} に提示しました (点数 {best.Score})。写しと調整台帳の行を作り、{best.Opening.Dept} に知らせました。";
        Changed();
        return _status;
    }

    private RehireApplication BoardApp => _w.Applications[Math.Min(_sel[4], _w.Applications.Count - 1)];

    /// <summary>調整タブ: 次の操作を、正しい役割の人で行う。</summary>
    public ActResult? Advance()
    {
        var p = _w.Progress(BoardApp);
        var c = p.Lead;
        if (c is null || c.Closed)
        {
            _sel[3] = Math.Max(0, ActiveApps.ToList().FindIndex(a => a.Id == BoardApp.Id));
            PresentBest();
            return null;
        }
        var (who, action, terms) = NextStep(c);
        var r = _w.Act(who, c, action, action.EndsWith("否認", StringComparison.Ordinal) ? "工房から" : "", terms);
        _status = r.Ok ? $"{who.Name} ({who.RoleName}) が「{action}」: {r.From} → {r.To}。通知 {r.Notices.Count} 通" : "できません: " + r.Message;
        Changed();
        return r;
    }

    /// <summary>調整タブ: 次の操作を、違う役割の人でやろうとする (断られることを見る)。</summary>
    public ActResult? TryWrongRole()
    {
        var c = _w.Progress(BoardApp).Lead;
        if (c is null || c.Closed) { _status = "進行中の調整がありません"; return null; }
        var (who, action, terms) = NextStep(c);
        var wrong = who.Role switch
        {
            RRole.Dept => _w.DeptUsers(c.Opening.Dept).Any() && _w.Users.Any(u => u.Role == RRole.Dept && u.Dept != c.Opening.Dept)
                ? _w.Users.First(u => u.Role == RRole.Dept && u.Dept != c.Opening.Dept) : _w.Hr,
            RRole.Applicant => _w.Users.First(u => u.Role == RRole.Applicant && u.Email != c.App.Applicant.Email),
            _ => _w.DeptUsers(c.Opening.Dept).First(),
        };
        var r = _w.Act(wrong, c, action, "工房から", terms);
        _status = r.Ok ? $"(想定外) {wrong.Name} が「{action}」できてしまった" : $"{wrong.Name} ({wrong.RoleName}) が「{action}」→ 断られた: {r.Message}";
        return r;
    }

    /// <summary>調整タブ: 次に動く人へ働きかけ (連絡) を送る。</summary>
    public string Reach()
    {
        var p = _w.Progress(BoardApp);
        if (p.Lead is not { } c || c.Closed) return _status = "働きかける調整がありません";
        var toApplicant = c.State == RehireStates.TermsOffered;
        if (c.State is not (RehireStates.Presented or RehireStates.TermsOffered)) return _status = "今は働き方支援担当が動く番です (働きかけの相手がいません)";
        var (k, err) = _w.Reach(_w.Hr, c, toApplicant, "回答のお願い");
        _status = k is null ? err : $"{(toApplicant ? "本人" : c.Opening.Dept)} へ「回答のお願い」を送り、連絡履歴に残しました (計 {_w.Contacts.Count} 件)";
        Changed();
        return _status;
    }

    private (RUser Who, string Action, TermsVersion? Terms) NextStep(MatchCase c)
    {
        var p = RehireSchema.Pattern(c.App.Pattern);
        var days = Math.Clamp(c.App.Days, Math.Max(p.DaysMin, c.Opening.DaysMin), Math.Min(p.DaysMax, Math.Max(p.DaysMin, c.Opening.DaysMax)));
        days = Math.Clamp(days, p.DaysMin, p.DaysMax);
        return c.State switch
        {
            RehireStates.Presented => (_w.DeptUsers(c.Opening.Dept).First(), "部署承認", null),
            RehireStates.DeptApproved or RehireStates.Revising => (_w.Hr, "条件提示", new TermsVersion(0, _w.Now, days, p.HoursPerDay, 180000 + days * 12000, p.ContractMonths, c.Opening.Work, c.Opening.Site, c.Opening.StartDate)),
            RehireStates.TermsOffered => (c.App.Applicant, "本人合意", null),
            RehireStates.ApplicantAgreed => (_w.Hr, "支援担当承認", null),
            _ => (_w.Hr, "契約書発行", null),
        };
    }

    public string IssueContract()
    {
        var cs = ContractCases;
        if (cs.Count == 0) return _status = "成約の調整がありません";
        var c = cs[Math.Min(_sel[5], cs.Count - 1)];
        if (c.State == RehireStates.Contracted) return _status = "この調整の契約書は発行済みです";
        var r = _w.Act(_w.Hr, c, "契約書発行");
        _status = r.Ok ? $"契約書を作りました: {RehireContract.FileName(c)} (本人と働き方支援担当だけが読める)" : r.Message;
        Changed();
        return _status;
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
            _written = RehireKit.Write(Game.KitDir, RehireData.Build());
            _status = $"書き出しました: {Game.KitDir} (11〜18 の {_written.Count} 個)";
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
        Ui.Hud(c, "再雇用支援の工房", $"申請 {_w.Applications.Count} 件・調整 {_w.Cases.Count} 件の模型", Peach);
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
            case 0: DrawApply(c); break;
            case 1: DrawAccess(c); break;
            case 2: DrawPublish(c); break;
            case 3: DrawMatch(c); break;
            case 4: DrawBoard(c); break;
            case 5: DrawContract(c); break;
            case 6: DrawEstimate(c); break;
            case 7: DrawKit(c); break;
            default: DrawPlans(c); break;
        }
        c.Window(2, 150, 380, 64, Navy, Peach);
        var st = PixelCanvas.Wrap(_status, 362, FontSize.Small);
        for (var i = 0; i < st.Count && i < 2; i++) c.Text(st[i], 10, 155 + i * 11, White, FontSize.Small);
        c.Text(Help(), 10, 182, Silver, FontSize.Small);
        c.Text("←→ タブ  ↑↓ 選ぶ  PgUp/PgDn 10 件  Del 初めに戻す  Esc もどる", 10, 196, Silver, FontSize.Small);
    }

    private string Help() => Tab switch
    {
        0 => "Enter: この入力で申請する (確かめの結果は右に出ています)",
        1 => $"D: 設計を切替 (今: {RehireSecurity.DesignName(Design)})  リストを直接開いたときに読めるもの",
        2 => "Enter: 公開 / 非公開を切替  S: 理由つきで切替 (機微の項目は理由が必須)",
        3 => "Enter: いちばん点数の高い募集へ提示する (働き方支援担当として)",
        4 => "Enter: 次の操作を正しい人で  T: 違う役割の人で試す  K: 働きかけを送る",
        5 => "Enter: 契約書を発行する (成約の調整)",
        6 => $"V / 1〜4: 表示を切替 (今: {EstimateViews[EstimateView]})",
        7 => "Enter: 再雇用の構築キットを書き出す (マイ ドキュメント\\工房クエスト)",
        _ => $"P: 案を切替 (今: {RehirePlans.KindName(PlanView)})  権限の守り方はどの案でも同じ",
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
        if (items.Count == 0) c.Text("(なし)", 7, 34, Slate, FontSize.Small);
    }

    private static void Lines(PixelCanvas c, string text, int x, int y, int width, int max, int color)
    {
        var l = PixelCanvas.Wrap(text, width, FontSize.Small);
        for (var i = 0; i < l.Count && i < max; i++) c.Text(l[i], x, y + i * 10, color, FontSize.Small);
    }

    public static int StateColor(string s) => s switch
    {
        "未提示" or "再提示が必要" => Orange,
        "部署回答待ち" or RehireStates.Presented => Yellow,
        "本人回答待ち" or RehireStates.TermsOffered => Lavender,
        "条件調整中" or "最終確認待ち" or RehireStates.DeptApproved or RehireStates.Revising or RehireStates.ApplicantAgreed => Sky,
        "成約 (契約書待ち)" or "契約済" or RehireStates.Concluded or RehireStates.Contracted => Green,
        "取下げ" or RehireStates.Withdrawn or RehireStates.DeptRejected => Slate,
        _ => White,
    };

    private void DrawApply(PixelCanvas c)
    {
        List(c, _inputs.Select(i => (i.Title, i.ExpectOk ? Green : Orange)).ToList(), 130);
        var ic = _inputs[_sel[0]];
        var v = _w.Validate(ic.Caller, ic.Values);
        c.Window(134, 30, 248, 118, Black, v.Ok ? Green : Red);
        c.Fill(136, 32, 244, 11, Sky);
        c.Text($"再雇用の申請  ({PixelCanvas.Ellipsis(ic.Caller.Name, 70, FontSize.Small)} / {ic.Caller.RoleName})", 140, 33, White, FontSize.Small);
        string V(string k) => ic.Values.TryGetValue(k, out var s) ? s : "";
        (string Label, string Value, bool Bad)[] rows =
        [
            ("社員番号 *", V("社員番号"), v.Errors.Any(e => e.Contains("社員番号"))),
            ("規程パターン *", V("規程パターン") is { Length: > 0 } code ? RehireSchema.Patterns.FirstOrDefault(p => p.Code == code)?.Label ?? code : "(未選択)", v.Errors.Any(e => e.Contains("規程パターン") || e.Contains("廃止"))),
            ("希望勤務日数 *", V("希望勤務日数") + " 日", v.Errors.Any(e => e.Contains("週日数"))),
            ("希望職種・勤務地", $"{V("希望職種")} / {V("希望勤務地")}", false),
        ];
        for (var i = 0; i < rows.Length; i++)
        {
            var y = 46 + i * 13;
            c.Text(rows[i].Label, 140, y + 1, Silver, FontSize.Small);
            c.Fill(222, y, 154, 11, White);
            c.Rect(222, y, 154, 11, rows[i].Bad ? Red : Slate);
            c.Text(PixelCanvas.Ellipsis(rows[i].Value, 148, FontSize.Small), 225, y + 1, Black, FontSize.Small);
        }
        var clientOk = System.Text.RegularExpressions.Regex.IsMatch(V("社員番号"), "^[0-9]{6}$") && V("規程パターン").Length > 0;
        Block(c, 140, 97, 70, 12, "申請する", clientOk ? Sky : Slate, clientOk ? White : Silver);
        c.Text(clientOk ? "アプリの確かめ: 通過 → フローへ" : "アプリの確かめ: ボタンが押せない", 216, 99, clientOk ? Green : Orange, FontSize.Small);
        c.Label(v.Ok ? "フローの確かめ: 受け付ける" : $"フローの確かめ: 受け付けない ({v.Errors.Count})", 140, 111, Black, v.Ok ? Green : Red);
        Lines(c, string.Join(" / ", v.Errors.Count > 0 ? v.Errors : v.Warnings.Count > 0 ? v.Warnings : ["社員照合: 一致・重複なし・規程の範囲内"]), 140, 123, 236, 2, v.Ok ? Silver : Orange);
    }

    private static void Block(PixelCanvas c, int x, int y, int w, int h, string text, int bg, int fg)
    {
        c.Fill(x, y, w, h, bg);
        c.Rect(x, y, w, h, Black);
        c.TextCenter(text, x + w / 2, y + 1, fg, FontSize.Small);
    }

    private void DrawAccess(PixelCanvas c)
    {
        List(c, _w.Users.Select(u => ($"{u.Name} {u.RoleName}{(u.Role == RRole.Dept ? "・" + u.Dept : "")}", u.Role switch { RRole.Hr => Peach, RRole.Dept => Sky, _ => White })).ToList(), 140);
        var u = _w.Users[_sel[1]];
        var r = Report(u, Design);
        c.Window(144, 30, 238, 118, Black, r.Leaks.Count == 0 ? Green : Red);
        c.Label(RehireSecurity.DesignName(Design), 150, 34, Black, Design == SecurityDesign.Recommended ? Green : Orange);
        c.Text($"{u.Name} がリストを直接開くと", 220, 34, Yellow, FontSize.Small);
        c.Text("リスト", 150, 48, Silver, FontSize.Small);
        c.Text("読める申請", 262, 48, Silver, FontSize.Small);
        c.Text("漏れ", 334, 48, Silver, FontSize.Small);
        var stores = r.Readable.Select(e => e.Store).Distinct().ToList();
        var y = 59;
        foreach (var s in stores.Take(5))
        {
            var apps = r.Readable.Where(e => e.Store == s).Select(e => e.AppId).Distinct().Count();
            var leak = r.Leaks.Count(e => e.Store == s);
            c.Text(s, 150, y, White, FontSize.Small);
            c.Text($"{apps,3} 件", 270, y, White, FontSize.Small);
            c.Text(leak.ToString("N0"), 334, y, leak == 0 ? Green : Red, FontSize.Small);
            y += 10;
        }
        if (stores.Count > 5) c.Text($"…ほか {stores.Count - 5} リスト (漏れ {r.Leaks.Count(e => !stores.Take(5).Contains(e.Store)):N0})", 150, y, Silver, FontSize.Small);
        if (stores.Count == 0) c.Text("(読めるリストなし)", 150, y, Slate, FontSize.Small);
        var all = Enum.GetValues<SecurityDesign>().Select(d => (d, n: Report(u, d).Leaks.Count)).ToList();
        c.Label(r.Leaks.Count == 0 ? "漏れ 0: 読めてよいものだけ" : $"漏れ {r.Leaks.Count:N0} 組 (本来読めない項目)", 150, 121, Black, r.Leaks.Count == 0 ? Green : Red);
        c.Text(PixelCanvas.Ellipsis(string.Join(" ", all.Select(x => $"{RehireSecurity.DesignName(x.d)}{x.n:N0}")), 226, FontSize.Small), 150, 134, Silver, FontSize.Small);
    }

    private void DrawPublish(PixelCanvas c)
    {
        List(c, RehireSchema.Fields.Select(f => ($"{(_w.Publish[f.Name] ? "○" : "×")} {f.Name} ({f.SensName})", f.Sens == Sensitivity.Sensitive ? Pink : f.Sens == Sensitivity.Basic ? Sky : White)).ToList(), 150);
        var f = RehireSchema.Fields[_sel[2]];
        c.Window(154, 30, 228, 118, Black, _w.Publish[f.Name] ? Green : Slate);
        c.Text($"{f.Name}: {(_w.Publish[f.Name] ? "部署へ公開" : "非公開")}", 160, 34, Yellow, FontSize.Small);
        Lines(c, f.Note.Length > 0 ? f.Note : $"区分 {f.SensName}{(f.Required ? "・必須" : "")}", 160, 46, 216, 2, Silver);
        var p = _w.Projections.FirstOrDefault();
        if (p is null) { c.Text("(提示済みの写しがありません)", 160, 70, Slate, FontSize.Small); return; }
        var app = _w.Applications.First(a => a.Id == p.AppId);
        c.Fill(158, 68, 220, 11, Sky);
        c.Text($"{p.Dept} から見える写し: {PixelCanvas.Ellipsis(p.DisplayName, 90, FontSize.Small)}", 161, 69, White, FontSize.Small);
        var y = 81;
        foreach (var name in RehireSchema.Fields.Select(x => x.Name).Where(p.Current.Contains).Take(4))
        {
            c.Text(PixelCanvas.Ellipsis($"{name}: {app.Get(name)}", 214, FontSize.Small), 161, y, name == f.Name ? Yellow : White, FontSize.Small);
            y += 10;
        }
        var hidden = RehireSchema.Fields.Count - p.Current.Count;
        c.Text($"…ほか公開 {Math.Max(0, p.Current.Count - 4)} 項目 / 写しに無い項目 {hidden}", 161, y, Silver, FontSize.Small);
        c.Text(p.History.Except(p.Current).Any() ? "版ありなら過去の版に残る項目あり" : "過去の版に残る項目: なし", 161, 133, Orange, FontSize.Small);
    }

    private void DrawMatch(PixelCanvas c)
    {
        var apps = ActiveApps;
        List(c, apps.Select(a => ($"#{a.Id} {a.Get("氏名")} {a.Pattern}", a.State == "受付" ? Orange : White)).ToList(), 130);
        if (apps.Count == 0) return;
        var a = apps[Math.Min(_sel[3], apps.Count - 1)];
        c.Window(134, 30, 248, 118, Black, Sky);
        c.Text(PixelCanvas.Ellipsis($"{RehireSchema.Pattern(a.Pattern).Label} / {a.Get("希望職種")} / {a.Get("希望勤務地")} / 週{a.Days}日", 236, FontSize.Small), 140, 34, Yellow, FontSize.Small);
        c.Text(PixelCanvas.Ellipsis("スキル: " + a.Get("スキル・経験"), 236, FontSize.Small), 140, 45, Silver, FontSize.Small);
        var ms = RehireMatch.ForApplication(_w, a);
        var y = 58;
        foreach (var m in ms.Take(5))
        {
            var presented = _w.Cases.Any(x => x.App.Id == a.Id && x.Opening.Id == m.Opening.Id);
            c.Bar(140, y + 2, 40, 6, m.Score / 100.0, m.Eligible ? Green : Slate);
            c.Text(m.Eligible ? $"{m.Score,3}" : " × ", 184, y, m.Eligible ? White : Red, FontSize.Small);
            c.Text(PixelCanvas.Ellipsis(m.Opening.Title + (presented ? " (提示済)" : ""), 170, FontSize.Small), 206, y, m.Eligible ? White : Slate, FontSize.Small);
            y += 11;
        }
        Lines(c, string.Join(" ", ms[0].Reasons.Where(r => !r.StartsWith(' '))), 140, 118, 236, 2, Silver);
    }

    private void DrawBoard(PixelCanvas c)
    {
        var board = _w.Board();
        List(c, board.Select(p => ($"#{p.App.Id} {p.Status}", StateColor(p.Status))).ToList(), 130);
        var pr = board[Math.Min(_sel[4], board.Count - 1)];
        c.Window(134, 30, 248, 118, Black, StateColor(pr.Status));
        c.Text(PixelCanvas.Ellipsis($"{pr.App.Get("氏名")} ({pr.App.Pattern}) 提示 {pr.Presented}・承認 {pr.Approved}・否認 {pr.Rejected}", 236, FontSize.Small), 140, 34, Yellow, FontSize.Small);
        c.Label(pr.Status, 140, 46, Black, StateColor(pr.Status));
        c.Text(pr.StaleDays >= 5 && pr.Status is not ("契約済" or "取下げ") ? $"止まって {pr.StaleDays} 日" : $"最終更新から {pr.StaleDays} 日", 230, 47, pr.StaleDays >= 5 ? Orange : Silver, FontSize.Small);
        c.Text(PixelCanvas.Ellipsis($"次: {pr.NextActor} … {pr.NextAction}", 236, FontSize.Small), 140, 59, White, FontSize.Small);
        var y = 71;
        foreach (var cs in _w.Cases.Where(x => x.App.Id == pr.App.Id).Take(2))
        {
            c.Text(PixelCanvas.Ellipsis($"調整 #{cs.Id} {cs.Opening.Title}: {cs.State}{(cs.Latest is { } t ? " / " + t.Summary : "")}", 236, FontSize.Small), 140, y, StateColor(cs.State), FontSize.Small);
            y += 10;
        }
        c.Text("経過の記録 (監査ログ)", 140, Math.Max(y + 2, 93), Silver, FontSize.Small);
        y = Math.Max(y + 13, 104);
        foreach (var e in _w.Audit.Where(x => x.AppId == pr.App.Id).TakeLast(4))
        {
            c.Text(PixelCanvas.Ellipsis($"{e.At:M/d} {e.Action} ({e.By.Name})", 236, FontSize.Small), 140, y, White, FontSize.Small);
            y += 10;
        }
    }

    private void DrawContract(PixelCanvas c)
    {
        var cs = ContractCases;
        List(c, cs.Select(x => ($"#{x.Id} {x.App.Get("氏名")} {x.State}", StateColor(x.State))).ToList(), 130);
        c.Window(134, 30, 248, 118, Black, Green);
        if (cs.Count == 0) { c.Text("成約の調整がありません", 140, 40, Slate, FontSize.Small); return; }
        var cc = cs[Math.Min(_sel[5], cs.Count - 1)];
        var r = RehireContract.Render(_w, cc);
        var v = r.Values;
        c.Fill(136, 32, 244, 11, White);
        c.TextCenter("再雇用契約書 (HTML → PDF)", 258, 33, Black, FontSize.Small);
        string G(string k) => v.TryGetValue(k, out var s) ? s : "(未)";
        string[] rows =
        [
            $"{G("氏名")} / {G("社員番号")} / {G("規程パターン")}",
            $"期間 {G("開始日")}〜{G("終了日")} ({G("契約期間")}か月)",
            $"{G("所属")} {G("業務内容")} / {G("勤務地")}",
            $"週 {G("週日数")} 日・{G("時間")} 時間・月額 {G("月額")} 円",
            $"第 {G("版")} 版  合意 {G("合意日")}  承認 {G("承認日")}",
        ];
        for (var i = 0; i < rows.Length; i++) c.Text(PixelCanvas.Ellipsis(rows[i], 236, FontSize.Small), 140, 46 + i * 10, White, FontSize.Small);
        var keys = RehireContract.Keys.Count;
        c.Label($"差し込み {keys - r.Unresolved.Count}/{keys}", 140, 98, Black, r.Unresolved.Count == 0 ? Green : Red);
        c.Text(PixelCanvas.Ellipsis(RehireContract.FileName(cc), 160, FontSize.Small), 218, 99, Silver, FontSize.Small);
        c.Text("ひな形→差し込み→OneDrive→PDF (2MB まで)", 140, 112, Sky, FontSize.Small);
        c.Text("Word 差し込み × / PDF 関数 × / 電子署名 ×", 140, 123, Orange, FontSize.Small);
        c.Text("押印は今の手段・証跡は合意履歴", 140, 134, Silver, FontSize.Small);
    }

    private static int VerdictColor(Verdict v) => v switch { Verdict.Ok => Green, Verdict.Alternative => Yellow, Verdict.No => Red, _ => Orange };

    private void DrawEstimate(PixelCanvas c)
    {
        switch (EstimateView)
        {
            case 0:
            {
                var ds = RehireEstimate.Deliverables(_w);
                List(c, ds.Select(d => ($"{d.Item} {d.Count}{d.Unit}", d.Size == "L" ? Pink : d.Size == "M" ? Yellow : White)).ToList(), 170);
                var d = ds[Math.Min(Selected, ds.Count - 1)];
                c.Window(174, 30, 208, 118, Black, Peach);
                c.Text($"{d.Category}: {d.Item}", 180, 34, Yellow, FontSize.Small);
                c.Label($"{d.Count} {d.Unit}・難しさ {d.Size}", 180, 46, Black, d.Size == "L" ? Pink : d.Size == "M" ? Yellow : Green);
                Lines(c, d.Detail, 180, 60, 196, 4, White);
                if (d.AskVendor.Length > 0) Lines(c, "見積で確かめる: " + d.AskVendor, 180, 104, 196, 4, Sky);
                break;
            }
            case 1:
            {
                var cs = RehireEstimate.Changes;
                List(c, cs.Select(x => (x.Topic, White)).ToList(), 130);
                var x = cs[Math.Min(Selected, cs.Count - 1)];
                c.Window(134, 30, 248, 118, Black, Peach);
                c.Text(x.Topic, 140, 34, Yellow, FontSize.Small);
                Lines(c, "現行 (想定): " + x.Current, 140, 46, 236, 2, Silver);
                Lines(c, "E1 では: " + x.NewWay, 140, 68, 236, 3, White);
                Lines(c, "使い方: " + x.UserImpact, 140, 100, 236, 2, Sky);
                Lines(c, "見積: " + x.EstimateImpact, 140, 124, 236, 2, Orange);
                break;
            }
            case 2:
            {
                var rs = RehireEstimate.Requirements;
                List(c, rs.Select(x => ($"{x.No}. {x.Text}", VerdictColor(x.Verdict))).ToList(), 150);
                var x = rs[Math.Min(Selected, rs.Count - 1)];
                c.Window(154, 30, 228, 118, Black, VerdictColor(x.Verdict));
                Lines(c, $"{x.No}. {x.Text}", 160, 34, 216, 3, Yellow);
                c.Label(RehireFacts.VerdictText(x.Verdict), 160, 66, Black, VerdictColor(x.Verdict));
                var screens = x.Screens.Select(s => RehireDesign.Screens.First(y => y.Id == s).Name);
                Lines(c, "画面: " + string.Join("・", screens), 160, 80, 216, 2, White);
                var flows = RehireFlows.Build(_w);
                Lines(c, "フロー: " + (x.Flows.Count == 0 ? "-" : string.Join("・", x.Flows.Select(f => flows.First(y => y.Id == f).Name))), 160, 100, 216, 2, Sky);
                Lines(c, x.Note, 160, 122, 216, 2, Silver);
                break;
            }
            default:
            {
                var ls = RehireFacts.Limits;
                List(c, ls.Select(x => (x.Topic, VerdictColor(x.Verdict))).ToList(), 150);
                var x = ls[Math.Min(Selected, ls.Count - 1)];
                c.Window(154, 30, 228, 118, Black, VerdictColor(x.Verdict));
                Lines(c, x.Topic, 160, 34, 216, 2, Yellow);
                c.Label(RehireFacts.VerdictText(x.Verdict), 160, 56, Black, VerdictColor(x.Verdict));
                Lines(c, x.Detail, 160, 68, 216, 4, White);
                Lines(c, "→ " + x.Instead, 160, 110, 216, 3, Sky);
                break;
            }
        }
    }

    private void DrawPlans(PixelCanvas c)
    {
        var rows = PlanRows();
        List(c, rows.Select(r => (r.Text, r.Color)).ToList(), 150);
        var p = Plans[(int)PlanView];
        var row = rows[Math.Min(Selected, rows.Count - 1)];
        c.Window(154, 30, 228, 118, Black, Peach);
        var cx = 160;
        foreach (var k in Enum.GetValues<PlanKind>())
        {
            var name = RehirePlans.KindName(k);
            var w = PixelCanvas.Measure(name, FontSize.Small) + 6;
            c.Fill(cx, 34, w, 11, k == PlanView ? Yellow : Slate);
            c.Text(name, cx + 3, 35, Black, FontSize.Small);
            cx += w + 3;
        }
        c.Text($"画面{p.Screens.Count} フロー{p.Flows.Count} Forms{p.Forms.Count} 手作業 年{p.ManualHoursPerYear:0}時間", 160, 48, Silver, FontSize.Small);
        Lines(c, row.Title, 160, 62, 216, 1, Yellow);
        Lines(c, row.Detail, 160, 74, 216, 6, White);
        var leaks = RehireSecurity.CheckAll(World, p.Security).Sum(r => r.Leaks.Count);
        c.Label($"守り方: {RehireSecurity.DesignName(p.Security)}・漏れ {leaks}", 160, 135, Black, leaks == 0 ? Green : Red);
    }

    private void DrawKit(PixelCanvas c)
    {
        var lint = Lint;
        List(c, lint.Select(l => (l.Where, l.Ok ? Green : Red)).ToList(), 150);
        var l = lint[Math.Min(_sel[7], lint.Count - 1)];
        c.Window(154, 30, 228, 118, Black, l.Ok ? Green : Red);
        var f = PixelCanvas.Wrap(l.Formula, 216, FontSize.Small);
        for (var i = 0; i < f.Count && i < 6; i++) c.Text(f[i], 160, 34 + i * 10, White, FontSize.Small);
        c.Label(l.Ok ? "構文○ 関数名○ 委任○" : "要確認", 160, 100, Black, l.Ok ? Green : Red);
        c.Text($"{lint.Count(x => x.Ok)} / {lint.Count} 本が確認を通った", 160, 114, Yellow, FontSize.Small);
        c.Text(_written.Count > 0 ? $"{_written.Count} 個のファイルを書き出し済み" : "Enter でキット (11〜18) を書き出す", 160, 128, Silver, FontSize.Small);
    }

    /*================================================================ キー */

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
            case Keys.Delete:
                ResetWorld();
                break;
            case Keys.D when Tab == 1:
                Design = (SecurityDesign)(((int)Design + 1) % Enum.GetValues<SecurityDesign>().Length);
                break;
            case Keys.S when Tab == 2:
                TogglePublish(true);
                break;
            case Keys.T when Tab == 4:
                TryWrongRole();
                break;
            case Keys.K when Tab == 4:
                Reach();
                break;
            case Keys.P when Tab == 8:
                PlanView = (PlanKind)(((int)PlanView + 1) % 3);
                break;
            case Keys.V when Tab == 6:
                EstimateView = (EstimateView + 1) % EstimateViews.Length;
                break;
            case >= Keys.D1 and <= Keys.D4 when Tab == 6:
                EstimateView = key - Keys.D1;
                break;
            case Keys.Enter:
            case Keys.Space:
                switch (Tab)
                {
                    case 0: SubmitSelected(); break;
                    case 2: TogglePublish(false); break;
                    case 3: PresentBest(); break;
                    case 4: Advance(); break;
                    case 5: IssueContract(); break;
                    case 7: WriteKit(); break;
                }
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
        if (x < 130 && y >= 34 && y < 144) Select(Math.Max(0, Selected - 9) + (y - 34) / 11);
    }
}
