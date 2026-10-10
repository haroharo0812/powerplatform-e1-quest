using System.Text.RegularExpressions;

namespace PpQuest.Core.Rehire;

/// <summary>入力の確かめの結果。Errors が空なら受け付ける。</summary>
public sealed record Validation(IReadOnlyList<string> Errors, IReadOnlyList<string> Warnings)
{
    public bool Ok => Errors.Count == 0;
}

/// <summary>操作の結果 (状態の遷移)。</summary>
public sealed record ActResult(bool Ok, string Message, string From, string To, IReadOnlyList<Notice> Notices);

/// <summary>状態の遷移 1 つ。Actor の役割の人だけが行える。</summary>
public sealed record Transition(string Action, IReadOnlyList<string> From, string To, RRole Actor, string Event);

/// <summary>部署に見せる写し (部署向け申請情報の 1 行)。History は「版の履歴を取る設定にしていた場合」に残る過去の項目。</summary>
public sealed class Projection
{
    public required int AppId { get; init; }
    public required string Dept { get; init; }
    public HashSet<string> Current { get; } = [];
    public HashSet<string> History { get; } = [];
    public string DisplayName { get; set; } = "";
}

/// <summary>
/// 再雇用支援の模型 (SharePoint のリストとフローの動きを、メモリの中で再現する)。
/// 書き込みはすべて「フローが呼び出した人の役割を確かめてから書く」形にしてあり、
/// 役割の違う人が操作しようとすると断る (アプリのボタンを隠すだけに頼らない)。
/// 実際のテナントで動かしたものではない。
/// </summary>
public sealed class RehireWorld
{
    public DateTime Now { get; set; }
    public List<RUser> Users { get; } = [];
    public Dictionary<string, (string Email, string Name, DateTime Birth, DateTime Retire)> EmployeeCheck { get; } = [];
    public List<RehireApplication> Applications { get; } = [];
    public List<Opening> Openings { get; } = [];
    public List<MatchCase> Cases { get; } = [];
    public List<AuditEntry> Audit { get; } = [];
    public List<AgreementEntry> Agreements { get; } = [];
    public List<Notice> Notices { get; } = [];
    public List<Contact> Contacts { get; } = [];
    public List<Projection> Projections { get; } = [];

    /// <summary>項目ごとに部署へ出すか (公開項目設定)。働き方支援担当が決める。</summary>
    public Dictionary<string, bool> Publish { get; } = RehireSchema.Fields.ToDictionary(f => f.Name, f => f.DefaultPublish);

    /// <summary>申請ごとに追加で隠す項目 (その人だけ非公開)。</summary>
    public Dictionary<int, HashSet<string>> HiddenFor { get; } = [];

    private int _nextApp = 1, _nextOpening = 1, _nextCase = 1;

    public RUser Hr => Users.First(u => u.Role == RRole.Hr);
    public IEnumerable<RUser> HrUsers => Users.Where(u => u.Role == RRole.Hr);
    public IEnumerable<RUser> DeptUsers(string dept) => Users.Where(u => u.Role == RRole.Dept && u.Dept == dept);
    public RUser User(string email) => Users.First(u => u.Email == email);

    public bool IsPublished(int appId, string field) =>
        Publish.TryGetValue(field, out var p) && p && !(HiddenFor.TryGetValue(appId, out var h) && h.Contains(field));

    public IEnumerable<string> PublishedFields(int appId) => RehireSchema.Fields.Select(f => f.Name).Where(f => IsPublished(appId, f));

    /*================================================================ 申請 */

    private static readonly Regex EmpNoFormat = new("^[0-9]{6}$");

    /// <summary>
    /// 申請の確かめ。アプリ側 (入力欄の赤枠・送信ボタンの無効化) と、フロー側 (社員照合リストとの突き合わせ・重複の確認) の両方で行う。
    /// 社員照合はフロー (サービスアカウント) だけが読めるので、希望者は他人の番号を引けない。
    /// </summary>
    public Validation Validate(RUser caller, IReadOnlyDictionary<string, string> v)
    {
        var errors = new List<string>();
        var warnings = new List<string>();
        string Get(string k) => v.TryGetValue(k, out var s) ? s.Trim() : "";
        if (caller.Role != RRole.Applicant)
            return new Validation(["申請できるのは本人だけです (代理入力は働き方支援担当の別の画面で)"], []);
        foreach (var f in RehireSchema.Fields.Where(f => f.Required))
            if (Get(f.Name).Length == 0) errors.Add($"{f.Name}は必須です");
        var no = Get("社員番号");
        if (no.Length > 0 && !EmpNoFormat.IsMatch(no)) errors.Add("社員番号は 6 桁の数字です");
        else if (no.Length > 0)
        {
            if (!EmployeeCheck.TryGetValue(no, out var ec)) errors.Add("社員番号が社員照合リストにありません");
            else if (!string.Equals(ec.Email, caller.Email, StringComparison.OrdinalIgnoreCase)) errors.Add("社員番号がログインしている人と一致しません (他人の番号では申請できません)");
            if (Applications.Any(a => a.Get("社員番号") == no && a.State is not ("取下げ" or "照合エラー"))) errors.Add("この社員番号の申請は受付済みです");
        }
        var code = Get("規程パターン");
        if (code.Length > 0)
        {
            var p = RehireSchema.Patterns.FirstOrDefault(x => x.Code == code);
            if (p is null) errors.Add("規程パターンを一覧から選んでください");
            else if (!p.Active) errors.Add($"規程パターン {p.Label} は廃止されています");
            else if (int.TryParse(Get("希望勤務日数"), out var d) && (d < p.DaysMin || d > p.DaysMax))
                errors.Add($"{p.Label} の週日数は {p.DaysMin}〜{p.DaysMax} 日です");
        }
        if (Get("希望勤務日数").Length > 0 && !int.TryParse(Get("希望勤務日数"), out _)) errors.Add("希望勤務日数は数字です");
        if (Get("健康上の配慮").Length > 0) warnings.Add("健康上の配慮は部署へは出しません (働き方支援担当だけが読みます)");
        return new Validation(errors, warnings);
    }

    public (RehireApplication? App, Validation Check) Submit(RUser caller, Dictionary<string, string> values)
    {
        var check = Validate(caller, values);
        if (!check.Ok) return (null, check);
        var app = new RehireApplication { Id = _nextApp++, Applicant = caller, Values = values, SubmittedAt = Now };
        Applications.Add(app);
        Log(0, app.Id, "", "受付", "申請", caller, "社員照合: 一致。本人の行に閲覧の権限を付与");
        NotifyTo(caller, "【再雇用支援】申請を受け付けました", "申請を受け付けました。進み具合はアプリの「自分の申請」で確認できます。", "申請受付", 0, app.Id);
        foreach (var h in HrUsers) NotifyTo(h, "【再雇用支援】新しい申請", $"申請 #{app.Id} が届きました。アプリで内容を確認してください。", "申請受付", 0, app.Id);
        return (app, check);
    }

    public (Opening? Opening, string Error) RegisterOpening(RUser caller, string dept, string job, string work, string site, string[] patterns, int dmin, int dmax, string[] skills, int headcount, DateTime start)
    {
        if (caller.Role == RRole.Applicant) return (null, "希望者は募集を登録できません");
        if (caller.Role == RRole.Dept && caller.Dept != dept) return (null, $"{caller.Dept} の担当者は {dept} の募集を登録できません");
        if (patterns.Length == 0) return (null, "受入れ可能な規程パターンを 1 つ以上選んでください");
        if (patterns.Any(p => RehireSchema.Patterns.All(x => x.Code != p || !x.Active))) return (null, "有効な規程パターンから選んでください");
        if (dmin > dmax) return (null, "週日数の下限が上限を超えています");
        var o = new Opening(_nextOpening++, dept, job, work, site, patterns, dmin, dmax, skills, headcount, start, caller);
        Openings.Add(o);
        Log(0, 0, "", "募集中", $"募集の登録 #{o.Id} {o.Title}", caller, "自部署のグループに閲覧の権限を付与");
        foreach (var h in HrUsers) NotifyTo(h, "【再雇用支援】受入部署の募集が登録されました", $"{o.Title} の募集 (#{o.Id}) が登録されました。", "募集登録", 0, 0);
        return (o, "");
    }

    /*================================================================ 状態の遷移 */

    public static readonly IReadOnlyList<Transition> Transitions =
    [
        new("部署承認", [RehireStates.Presented], RehireStates.DeptApproved, RRole.Dept, "部署の回答"),
        new("部署否認", [RehireStates.Presented], RehireStates.DeptRejected, RRole.Dept, "部署の回答"),
        new("条件提示", [RehireStates.DeptApproved, RehireStates.Revising], RehireStates.TermsOffered, RRole.Hr, "条件の提示"),
        new("本人合意", [RehireStates.TermsOffered], RehireStates.ApplicantAgreed, RRole.Applicant, "本人の回答"),
        new("本人否認", [RehireStates.TermsOffered], RehireStates.Revising, RRole.Applicant, "本人の回答"),
        new("支援担当承認", [RehireStates.ApplicantAgreed], RehireStates.Concluded, RRole.Hr, "成約"),
        new("支援担当否認", [RehireStates.ApplicantAgreed], RehireStates.Revising, RRole.Hr, "差戻し"),
        new("契約書発行", [RehireStates.Concluded], RehireStates.Contracted, RRole.Hr, "契約書"),
        new("取下げ", [RehireStates.Presented, RehireStates.DeptApproved, RehireStates.TermsOffered, RehireStates.Revising, RehireStates.ApplicantAgreed], RehireStates.Withdrawn, RRole.Hr, "取下げ"),
    ];

    /// <summary>その人が、その調整に対して今できる操作。</summary>
    public IReadOnlyList<Transition> Allowed(RUser caller, MatchCase c) =>
        Transitions.Where(t => t.From.Contains(c.State) && CanAct(caller, c, t, out _)).ToList();

    private static bool CanAct(RUser caller, MatchCase c, Transition t, out string why)
    {
        why = "";
        if (caller.Role != t.Actor)
        {
            why = t.Actor switch
            {
                RRole.Dept => "部署の回答は、受入部署の担当者だけが行えます (働き方支援担当が代わりに回答はできません)",
                RRole.Applicant => "本人の合意・否認は、本人だけが行えます",
                _ => "この操作は働き方支援担当だけが行えます",
            };
            return false;
        }
        if (t.Actor == RRole.Dept && caller.Dept != c.Opening.Dept) { why = $"{c.Opening.Dept} に提示された候補です"; return false; }
        if (t.Actor == RRole.Applicant && caller.Email != c.App.Applicant.Email) { why = "他人の条件には回答できません"; return false; }
        return true;
    }

    /// <summary>働き方支援担当が、申請を募集の部署へ提示する (調整台帳と、部署向けの写しを作る)。</summary>
    public (MatchCase? Case, string Error) Present(RUser caller, RehireApplication app, Opening o)
    {
        if (caller.Role != RRole.Hr) return (null, "提示は働き方支援担当だけが行えます");
        if (!o.Patterns.Contains(app.Pattern)) return (null, $"この募集は規程パターン {app.Pattern} を受け入れていません");
        if (Cases.Any(c => c.App.Id == app.Id && c.Opening.Id == o.Id && !c.Closed)) return (null, "同じ組の調整が進行中です");
        var c = new MatchCase { Id = _nextCase++, App = app, Opening = o, CreatedAt = Now, UpdatedAt = Now };
        Cases.Add(c);
        app.State = "調整中";
        Reproject(app.Id, o.Dept);
        Log(c.Id, app.Id, "", RehireStates.Presented, "部署へ提示", caller, $"{o.Dept} に写し (公開項目 {PublishedFields(app.Id).Count()} 個) を作り、閲覧の権限を付与");
        foreach (var d in DeptUsers(o.Dept))
            NotifyTo(d, "【再雇用支援】候補者の提示 (回答のお願い)", $"{o.Title} の募集に候補者を提示しました。アプリの「提示された候補」で承認または否認してください。(調整 #{c.Id})", "部署へ提示", c.Id, app.Id);
        return (c, "");
    }

    public ActResult Act(RUser caller, MatchCase c, string action, string comment = "", TermsVersion? terms = null)
    {
        var t = Transitions.FirstOrDefault(x => x.Action == action);
        if (t is null) return Fail(c, $"操作「{action}」はありません");
        if (!t.From.Contains(c.State)) return Fail(c, $"今の状態「{c.State}」では「{action}」はできません");
        if (!CanAct(caller, c, t, out var why)) return Fail(c, why);
        if (action == "部署否認" && comment.Trim().Length == 0) return Fail(c, "否認の理由を入れてください (働き方支援担当が次の調整に使います)");
        if (action == "本人否認" && comment.Trim().Length == 0) return Fail(c, "否認の理由を入れてください");
        if (action == "条件提示")
        {
            if (terms is null) return Fail(c, "雇用条件を入れてください");
            var p = RehireSchema.Pattern(c.App.Pattern);
            if (terms.Days < p.DaysMin || terms.Days > p.DaysMax) return Fail(c, $"{p.Label} の週日数は {p.DaysMin}〜{p.DaysMax} 日です");
            terms = terms with { Version = c.Terms.Count + 1, OfferedAt = Now };
            c.Terms.Add(terms);
        }
        if (action == "契約書発行")
        {
            var r = RehireContract.Render(this, c);
            if (r.Unresolved.Count > 0) return Fail(c, "契約書の差し込みが足りません: " + string.Join("・", r.Unresolved));
            c.ContractIssued = true;
        }
        var from = c.State;
        c.State = t.To;
        c.UpdatedAt = Now;
        if (t.Actor == RRole.Dept) c.DeptComment = comment;
        if (action is "本人合意" or "本人否認" or "支援担当承認" or "支援担当否認")
            Agreements.Add(new AgreementEntry(c.Id, c.Latest!.Version, caller, action.StartsWith("本人", StringComparison.Ordinal) ? "本人の合意" : "働き方支援の承認", action.EndsWith("承認", StringComparison.Ordinal) || action == "本人合意", comment, Now));
        if (c.State == RehireStates.Contracted) c.App.State = "契約済";
        else if (c.State == RehireStates.Concluded) c.App.State = "成約";
        Log(c.Id, c.App.Id, from, c.State, action, caller, comment);
        var before = Notices.Count;
        NotifyFor(c, action, caller);
        return new ActResult(true, $"{action}: {from} → {c.State}", from, c.State, Notices.Skip(before).ToList());
    }

    private static ActResult Fail(MatchCase c, string message) => new(false, message, c.State, c.State, []);

    /*================================================================ 公開項目 */

    /// <summary>働き方支援担当が公開項目を変える。変えたら、進行中の写しを全部作り直す (フロー「公開項目の再反映」)。</summary>
    public string SetPublish(RUser caller, string field, bool publish, string reason, int appId = 0)
    {
        if (caller.Role != RRole.Hr) return "公開項目を変えられるのは働き方支援担当だけです";
        var f = RehireSchema.Field(field);
        if (publish && f.Sens == Sensitivity.Sensitive && reason.Trim().Length == 0) return "機微の項目を公開するときは理由 (本人の同意など) を入れてください";
        if (appId == 0) Publish[field] = publish;
        else
        {
            if (!HiddenFor.TryGetValue(appId, out var h)) HiddenFor[appId] = h = [];
            if (publish) h.Remove(field);
            else h.Add(field);
        }
        Log(0, appId, "", "", $"公開項目の変更: {field} → {(publish ? "公開" : "非公開")}{(appId == 0 ? "" : $" (申請 #{appId} だけ)")}", caller, reason);
        foreach (var p in Projections.Where(p => appId == 0 || p.AppId == appId).ToList()) Reproject(p.AppId, p.Dept);
        return "";
    }

    private void Reproject(int appId, string dept)
    {
        var p = Projections.FirstOrDefault(x => x.AppId == appId && x.Dept == dept);
        if (p is null) Projections.Add(p = new Projection { AppId = appId, Dept = dept });
        foreach (var f in p.Current) p.History.Add(f);
        p.Current.Clear();
        foreach (var f in PublishedFields(appId)) p.Current.Add(f);
        var app = Applications.First(a => a.Id == appId);
        p.DisplayName = p.Current.Contains("氏名") ? app.Get("氏名") : $"候補者 #{appId}";
    }

    /*================================================================ 働きかけ */

    public (Contact? Contact, string Error) Reach(RUser caller, MatchCase c, bool toApplicant, string kind)
    {
        if (caller.Role != RRole.Hr) return (null, "働きかけは働き方支援担当だけが行えます");
        var to = toApplicant ? new[] { c.App.Applicant } : DeptUsers(c.Opening.Dept).ToArray();
        Contact? last = null;
        foreach (var u in to)
        {
            var subject = $"【再雇用支援】{kind} (調整 #{c.Id})";
            last = new Contact(Now, caller, u, kind, subject, c.Id, c.App.Id);
            Contacts.Add(last);
            NotifyTo(u, subject, $"働き方支援担当の {caller.Name} から連絡です。アプリで調整 #{c.Id} を確認してください。", "働きかけ", c.Id, c.App.Id);
        }
        return (last, "");
    }

    /*================================================================ 通知 */

    private void NotifyFor(MatchCase c, string action, RUser by)
    {
        var id = $"(調整 #{c.Id})";
        switch (action)
        {
            case "部署承認":
            case "部署否認":
                foreach (var h in HrUsers) NotifyTo(h, $"【再雇用支援】部署の回答: {(action == "部署承認" ? "承認" : "否認")} {id}", $"{c.Opening.Dept} の {by.Name} さんが回答しました。アプリの進捗ボードで確認してください。", "部署の回答", c.Id, c.App.Id);
                break;
            case "条件提示":
                NotifyTo(c.App.Applicant, $"【再雇用支援】雇用条件の確認のお願い {id}", $"雇用条件 (第{c.Latest!.Version}版) を提示しました。アプリで内容を確認し、合意または否認してください。承認の依頼も届きます。", "条件の提示", c.Id, c.App.Id);
                break;
            case "本人合意":
            case "本人否認":
                foreach (var h in HrUsers) NotifyTo(h, $"【再雇用支援】本人の回答: {(action == "本人合意" ? "合意" : "否認")} {id}", "本人が雇用条件に回答しました。アプリで確認してください。", "本人の回答", c.Id, c.App.Id);
                break;
            case "支援担当承認":
                NotifyTo(c.App.Applicant, $"【再雇用支援】再雇用が決まりました {id}", "雇用条件の合意を確認しました。契約書ができたらお知らせします。", "成約", c.Id, c.App.Id);
                foreach (var d in DeptUsers(c.Opening.Dept)) NotifyTo(d, $"【再雇用支援】受入れが決まりました {id}", "受入れが決まりました。開始日はアプリで確認してください。", "成約", c.Id, c.App.Id);
                break;
            case "支援担当否認":
                NotifyTo(c.App.Applicant, $"【再雇用支援】雇用条件を見直します {id}", "働き方支援担当が条件を見直します。改めてご連絡します。", "差戻し", c.Id, c.App.Id);
                break;
            case "契約書発行":
                NotifyTo(c.App.Applicant, $"【再雇用支援】契約書の確認のお願い {id}", "契約書を作りました。アプリの「自分の申請」から開いて確認してください。", "契約書", c.Id, c.App.Id);
                foreach (var h in HrUsers) NotifyTo(h, $"【再雇用支援】契約書を作りました {id}", "契約書のライブラリに保存しました。", "契約書", c.Id, c.App.Id);
                break;
            case "取下げ":
                foreach (var d in DeptUsers(c.Opening.Dept)) NotifyTo(d, $"【再雇用支援】提示の取下げ {id}", "この候補者の提示を取り下げました。", "取下げ", c.Id, c.App.Id);
                NotifyTo(c.App.Applicant, $"【再雇用支援】調整の取下げ {id}", "この募集との調整を取り下げました。詳しくは働き方支援担当から連絡します。", "取下げ", c.Id, c.App.Id);
                break;
        }
    }

    private void NotifyTo(RUser to, string subject, string body, string ev, int caseId, int appId) =>
        Notices.Add(new Notice(Now, to, subject, body + "\nアプリを開く: https://apps.powerapps.com/play/…?case=" + caseId, ev, caseId, appId));

    private void Log(int caseId, int appId, string from, string to, string action, RUser by, string note) =>
        Audit.Add(new AuditEntry(caseId, appId, from, to, action, by, Now, note));

    /*================================================================ 見える化 */

    /// <summary>その人の「対応待ち」(アプリのホームに出す)。</summary>
    public IReadOnlyList<(MatchCase Case, string What)> Inbox(RUser u) => u.Role switch
    {
        RRole.Dept => Cases.Where(c => c.Opening.Dept == u.Dept && c.State == RehireStates.Presented).Select(c => (c, "候補者への回答 (承認 / 否認)")).ToList(),
        RRole.Applicant => Cases.Where(c => c.App.Applicant.Email == u.Email && c.State == RehireStates.TermsOffered).Select(c => (c, "雇用条件の確認 (合意 / 否認)")).ToList(),
        _ => Cases.Where(c => c.State is RehireStates.DeptApproved or RehireStates.Revising or RehireStates.ApplicantAgreed or RehireStates.Concluded)
            .Select(c => (c, c.State switch
            {
                RehireStates.ApplicantAgreed => "合意の最終確認 (承認 / 否認)",
                RehireStates.Concluded => "契約書の発行",
                _ => "雇用条件の提示",
            })).ToList(),
    };

    public IReadOnlyList<AppProgress> Board() => Applications.Select(Progress).ToList();

    public AppProgress Progress(RehireApplication a)
    {
        var cs = Cases.Where(c => c.App.Id == a.Id).ToList();
        int N(params string[] s) => cs.Count(c => s.Contains(c.State));
        var status = a.State == "取下げ" ? "取下げ"
            : cs.Count == 0 ? "未提示"
            : N(RehireStates.Contracted) > 0 ? "契約済"
            : N(RehireStates.Concluded) > 0 ? "成約 (契約書待ち)"
            : N(RehireStates.ApplicantAgreed) > 0 ? "最終確認待ち"
            : N(RehireStates.TermsOffered) > 0 ? "本人回答待ち"
            : N(RehireStates.DeptApproved, RehireStates.Revising) > 0 ? "条件調整中"
            : N(RehireStates.Presented) > 0 ? "部署回答待ち"
            : "再提示が必要";
        var open = cs.Where(c => !c.Closed).OrderByDescending(c => c.UpdatedAt).FirstOrDefault();
        var lead = open ?? cs.OrderByDescending(c => c.UpdatedAt).FirstOrDefault();
        var touched = lead?.UpdatedAt ?? a.SubmittedAt;
        var stale = (int)(Now - touched).TotalDays;
        var (who, what) = status switch
        {
            "未提示" => ("働き方支援", stale >= 7 ? "募集とのマッチングを確かめて部署へ提示" : "マッチングの確認"),
            "部署回答待ち" => ("受入部署", stale >= 5 ? "部署へ回答のお願いを送る" : "部署の回答を待つ"),
            "条件調整中" => ("働き方支援", "雇用条件を作って本人へ提示"),
            "本人回答待ち" => ("希望者", stale >= 5 ? "本人へ条件の確認のお願いを送る" : "本人の回答を待つ"),
            "最終確認待ち" => ("働き方支援", "合意を確かめて承認 (または否認)"),
            "成約 (契約書待ち)" => ("働き方支援", "契約書を発行"),
            "再提示が必要" => ("働き方支援", "ほかの募集を探す・本人と面談"),
            _ => ("-", "-"),
        };
        return new AppProgress(a, status, cs.Count, cs.Count(c => c.State is not (RehireStates.Presented or RehireStates.DeptRejected or RehireStates.Withdrawn)),
            N(RehireStates.DeptRejected), N(RehireStates.Presented), lead, stale, who, what);
    }

    /// <summary>働き方支援担当が「働きかけ」をした方がよい調整 (止まっている日数が多い順)。</summary>
    public IReadOnlyList<AppProgress> Stalled(int days = 5) =>
        Board().Where(p => p.StaleDays >= days && p.Status is "部署回答待ち" or "本人回答待ち" or "未提示" or "条件調整中" or "再提示が必要")
            .OrderByDescending(p => p.StaleDays).ToList();
}

/// <summary>申請 1 件の調整状況 (進捗ボードの 1 行)。</summary>
public sealed record AppProgress(RehireApplication App, string Status, int Presented, int Approved, int Rejected, int Pending, MatchCase? Lead, int StaleDays, string NextActor, string NextAction);
