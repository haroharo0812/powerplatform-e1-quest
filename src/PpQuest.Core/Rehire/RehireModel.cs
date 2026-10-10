using PpQuest.Core.Sim;

namespace PpQuest.Core.Rehire;

/// <summary>再雇用支援シナリオの役割。</summary>
public enum RRole
{
    /// <summary>働き方支援担当 (人事)。全体の管理統括。全部を読める。</summary>
    Hr,

    /// <summary>受入側の部署の担当者。自部署に提示された候補と自部署の募集だけ。</summary>
    Dept,

    /// <summary>再雇用希望者。自分の申請・条件・契約書だけ。</summary>
    Applicant,
}

public static class RRoleText
{
    public static string Name(RRole r) => r switch
    {
        RRole.Hr => "働き方支援",
        RRole.Dept => "受入部署",
        _ => "希望者",
    };
}

/// <summary>シナリオの利用者。社員番号は希望者だけが持つ (照合に使う)。</summary>
public sealed record RUser(string Name, string Email, RRole Role, string Dept, string EmpNo = "")
{
    public string RoleName => RRoleText.Name(Role);
    public override string ToString() => $"{Name} ({RoleName}{(Role == RRole.Dept ? "・" + Dept : "")})";
}

/// <summary>項目の区分。機微は「部署へ公開」を既定で切り、公開するときは理由を残す。</summary>
public enum Sensitivity
{
    Basic,
    Work,
    Sensitive,
}

/// <summary>申請の 1 項目 (SharePoint の列 1 つ)。DefaultPublish は部署へ出すかの初期値。</summary>
public sealed record AppField(string Name, string Internal, SpType Type, Sensitivity Sens, bool DefaultPublish, bool Required, string Note)
{
    public string SensName => Sens switch
    {
        Sensitivity.Basic => "基本",
        Sensitivity.Work => "業務",
        _ => "機微",
    };
}

/// <summary>社内規定の再雇用パターン (申請画面では選択肢にする)。</summary>
public sealed record RulePattern(string Code, string Name, int DaysMin, int DaysMax, double HoursPerDay, int ContractMonths, int UpperAge, string Wage, bool Active = true)
{
    public string Label => $"{Code}: {Name}";
}

/// <summary>希望者の申請 1 件。Values は項目名 → 値 (文字列で持つ)。</summary>
public sealed class RehireApplication
{
    public required int Id { get; init; }
    public required RUser Applicant { get; init; }
    public required Dictionary<string, string> Values { get; init; }
    public required DateTime SubmittedAt { get; init; }
    public string State { get; set; } = "受付";
    public string Get(string field) => Values.TryGetValue(field, out var v) ? v : "";
    public string Pattern => Get("規程パターン");
    public int Days => int.TryParse(Get("希望勤務日数"), out var d) ? d : 0;
}

/// <summary>部署の募集 (受入れの応募) 1 件。</summary>
public sealed record Opening(int Id, string Dept, string Job, string Work, string Site, IReadOnlyList<string> Patterns, int DaysMin, int DaysMax, IReadOnlyList<string> Skills, int Headcount, DateTime StartDate, RUser Owner)
{
    public string Title => $"{Dept} {Job}";
}

/// <summary>雇用条件の 1 版。出し直すたびに版を上げ、前の版は消さない。</summary>
public sealed record TermsVersion(int Version, DateTime OfferedAt, int Days, double Hours, int MonthlyWage, int ContractMonths, string Work, string Site, DateTime Start)
{
    public string Summary => $"第{Version}版 週{Days}日 {Hours:0.#}時間 月額{MonthlyWage:N0}円 {ContractMonths}か月";
}

/// <summary>合意 (承認・否認) の履歴 1 行。誰が・いつ・どの版に・何と答えたか。</summary>
public sealed record AgreementEntry(int CaseId, int Version, RUser By, string Step, bool Approved, string Comment, DateTime At);

/// <summary>監査ログ 1 行 (状態の遷移)。</summary>
public sealed record AuditEntry(int CaseId, int AppId, string From, string To, string Action, RUser By, DateTime At, string Note);

/// <summary>通知 1 通 (メール)。本文には機微の項目を書かない (アプリへのリンクだけ)。</summary>
public sealed record Notice(DateTime At, RUser To, string Subject, string Body, string Event, int CaseId, int AppId);

/// <summary>働き方支援担当からの働きかけ (連絡) 1 件。連絡履歴リストに残す。</summary>
public sealed record Contact(DateTime At, RUser From, RUser To, string Kind, string Subject, int CaseId, int AppId);

/// <summary>調整台帳 1 件 = 申請 × 募集の組。部署の回答・条件・合意をここで追う。</summary>
public sealed class MatchCase
{
    public required int Id { get; init; }
    public required RehireApplication App { get; init; }
    public required Opening Opening { get; init; }
    public required DateTime CreatedAt { get; init; }
    public string State { get; set; } = RehireStates.Presented;
    public DateTime UpdatedAt { get; set; }
    public string DeptComment { get; set; } = "";
    public List<TermsVersion> Terms { get; } = [];
    public bool ContractIssued { get; set; }
    public TermsVersion? Latest => Terms.Count == 0 ? null : Terms[^1];
    public bool Closed => RehireStates.ClosedStates.Contains(State);
}

/// <summary>調整台帳の状態。</summary>
public static class RehireStates
{
    public const string Presented = "部署回答待ち";
    public const string DeptApproved = "部署承認";
    public const string DeptRejected = "部署否認";
    public const string TermsOffered = "本人確認中";
    public const string ApplicantAgreed = "最終確認中";
    public const string Revising = "条件見直し";
    public const string Concluded = "成約";
    public const string Contracted = "契約書発行済";
    public const string Withdrawn = "取下げ";

    public static readonly IReadOnlyList<string> All =
        [Presented, DeptApproved, DeptRejected, TermsOffered, ApplicantAgreed, Revising, Concluded, Contracted, Withdrawn];

    public static readonly IReadOnlySet<string> ClosedStates = new HashSet<string> { DeptRejected, Contracted, Withdrawn };
}
