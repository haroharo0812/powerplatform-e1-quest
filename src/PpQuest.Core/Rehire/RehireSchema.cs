using PpQuest.Core.Sim;

namespace PpQuest.Core.Rehire;

/// <summary>1 つのリストに、誰がどの権限を持つか (推奨の設計)。</summary>
public sealed record ListPermission(string Everyone, string Applicant, string Dept, string Hr, string Note);

/// <summary>
/// 再雇用支援シナリオの SharePoint 側の設計: 申請の項目・規程パターン・リスト 13 + ライブラリ 2 と、その権限。
/// 列単位の権限は SharePoint に無いので、「部署に見せてよい項目」だけを別のリスト (部署向け申請情報) に写して見せる。
/// 書き込みはすべてフロー (サービスアカウントの接続) が行い、利用者はリストに読み取りの権限しか持たない。
/// </summary>
public static class RehireSchema
{
    public static readonly string[] Depts = SampleData.DeptNames;
    public static readonly string[] Sites = ["本社", "工場", "支店"];
    public static readonly string[] Jobs = ["事務", "経理", "営業支援", "設計", "品質管理", "設備保全", "IT サポート", "教育・技能伝承"];
    public static readonly string[] SkillTags = ["Excel", "簿記", "顧客対応", "CAD", "品質", "保全", "電気", "ネットワーク", "指導", "購買", "安全衛生", "英語"];

    /// <summary>社内規定の再雇用パターン (例。実際の就業規則・再雇用規程に合わせて差し替える)。</summary>
    public static readonly IReadOnlyList<RulePattern> Patterns =
    [
        new("A", "嘱託 フルタイム", 5, 5, 7.5, 12, 65, "月給"),
        new("B", "嘱託 短時間", 5, 5, 6.0, 12, 65, "月給 (時間比例)"),
        new("C", "短日勤務", 3, 4, 7.5, 12, 65, "月給 (日数比例)"),
        new("D", "シフト勤務 (工場)", 2, 4, 7.5, 6, 65, "時給"),
        new("E", "専門職 (技能伝承)", 3, 5, 7.5, 12, 70, "月給"),
        new("Z", "旧規程 (2020 年まで)", 5, 5, 7.5, 12, 65, "月給", Active: false),
    ];

    public static RulePattern Pattern(string code) => Patterns.First(p => p.Code == code);

    /// <summary>申請の項目。社員番号と規程パターンは入力必須。機微の項目は既定で部署へ出さない。</summary>
    public static readonly IReadOnlyList<AppField> Fields =
    [
        new("社員番号", "EmpNo", SpType.Text, Sensitivity.Basic, false, true, "必須。6 桁。フローが社員照合リストと突き合わせる。部署には出さない"),
        new("氏名", "Title", SpType.Text, Sensitivity.Basic, true, true, "部署に出さない設定にすると、部署側では「候補者 #番号」と表示"),
        new("現所属", "CurDept", SpType.Text, Sensitivity.Work, true, false, ""),
        new("現職種", "CurJob", SpType.Text, Sensitivity.Work, true, false, ""),
        new("定年到達日", "RetireDate", SpType.DateTime, Sensitivity.Work, true, true, "再雇用の開始日の目安"),
        new("規程パターン", "Pattern", SpType.Lookup, Sensitivity.Work, true, true, "必須。規程パターンリストの有効なものから選ぶ"),
        new("希望職種", "WishJob", SpType.Choice, Sensitivity.Work, true, true, ""),
        new("希望勤務地", "WishSite", SpType.Choice, Sensitivity.Work, true, true, ""),
        new("希望勤務日数", "WishDays", SpType.Number, Sensitivity.Work, true, true, "週あたり。規程パターンの範囲内"),
        new("保有資格", "Licenses", SpType.Note, Sensitivity.Work, true, false, ""),
        new("スキル・経験", "Skills", SpType.Note, Sensitivity.Work, true, false, "マッチングに使う (読点区切り)"),
        new("自己PR", "Pr", SpType.Note, Sensitivity.Work, true, false, "個人的な事情が書かれていたら、その人だけ非公開にできる"),
        new("希望賃金", "WishWage", SpType.Currency, Sensitivity.Sensitive, false, false, "条件の調整は働き方支援担当が行う"),
        new("現在の等級", "Grade", SpType.Text, Sensitivity.Sensitive, false, false, ""),
        new("直近の評価", "Rating", SpType.Choice, Sensitivity.Sensitive, false, false, ""),
        new("健康上の配慮", "Health", SpType.Note, Sensitivity.Sensitive, false, false, "病歴などは要配慮個人情報にあたり得る。本人の同意なく部署へ出さない"),
        new("家庭の事情", "Family", SpType.Note, Sensitivity.Sensitive, false, false, "介護など"),
        new("私用の連絡先", "Phone", SpType.Text, Sensitivity.Sensitive, false, false, ""),
    ];

    public static AppField Field(string name) => Fields.First(f => f.Name == name);

    /*================================================================ リスト */

    private static SpList L(string name, string intern, string purpose, params SpColumn[] cols)
    {
        var l = new SpList { Name = name, InternalName = intern, Purpose = purpose };
        l.Columns.Add(new SpColumn("ID", SpType.Id, Internal: "ID"));
        l.Columns.AddRange(cols);
        return l;
    }

    private static SpColumn C(string name, SpType t, string intern, bool indexed = false, string? lookup = null, string[]? choices = null) =>
        new(name, t, lookup, choices, indexed, intern);

    /// <summary>リスト 13 本 (ライブラリは <see cref="Libraries"/>)。式の確認 (委任の判定) にも使う。</summary>
    public static IReadOnlyList<SpList> Lists { get; } = BuildLists();

    public static readonly IReadOnlyList<(string Name, string Internal, string Purpose)> Libraries =
    [
        ("契約書", "Contracts", "フローが作った契約書 (PDF)。本人と働き方支援担当だけ"),
        ("様式", "RehireTemplates", "契約書の HTML のひな形。働き方支援担当が直す"),
    ];

    public static SpList? List(string name) => Lists.FirstOrDefault(l => l.Name == name || l.InternalName == name);

    private static List<SpList> BuildLists()
    {
        var states = new[] { "受付", "照合エラー", "調整中", "成約", "契約済", "取下げ" };
        var caseStates = RehireStates.All.ToArray();
        var app = L("再雇用申請", "RehireApplications", "希望者の申請 (本人と働き方支援担当だけが読める)",
            [.. Fields.Select(f => f.Type == SpType.Lookup
                ? C(f.Name, f.Type, f.Internal, lookup: "規程パターン")
                : f.Type == SpType.Choice
                    ? C(f.Name, f.Type, f.Internal, choices: f.Name switch { "希望職種" => Jobs, "希望勤務地" => Sites, _ => ["S", "A", "B", "C"] })
                    : C(f.Name, f.Type, f.Internal, f.Name == "社員番号")),
             C("申請者", SpType.Person, "Applicant"), C("状態", SpType.Choice, "Status", true, choices: states),
             C("照合結果", SpType.Choice, "CheckResult", choices: ["一致", "不一致", "未照合"]), C("申請日", SpType.DateTime, "SubmittedAt", true)]);
        return
        [
            L("部署マスタ", "RehireDepts", "部署の一覧 (参照先。全員が読む)",
                C("部署名", SpType.Text, "Title"), C("拠点", SpType.Choice, "Site", choices: Sites)),
            L("規程パターン", "RehirePatterns", "社内規定の再雇用パターン (全員が読む)",
                C("名称", SpType.Text, "Title"), C("コード", SpType.Text, "Code", true), C("週日数の下限", SpType.Number, "DaysMin"), C("週日数の上限", SpType.Number, "DaysMax"),
                C("1日の時間", SpType.Number, "Hours"), C("契約期間(月)", SpType.Number, "Months"), C("更新の上限年齢", SpType.Number, "UpperAge"), C("賃金の形", SpType.Text, "WageType"), C("有効", SpType.Boolean, "Active")),
            L("再雇用役割", "RehireRoles", "働き方支援担当と受入部署の担当者 (載っていない人は希望者)",
                C("氏名", SpType.Text, "Title"), C("メール", SpType.Text, "Mail", true), C("役割", SpType.Choice, "Role", choices: ["働き方支援", "受入部署"]), C("部署", SpType.Lookup, "Dept", lookup: "部署マスタ")),
            L("社員照合", "EmployeeCheck", "社員番号とメールの対応 (人事システムから取り込む。働き方支援担当とフローだけ)",
                C("社員番号", SpType.Text, "Title", true), C("メール", SpType.Text, "Mail", true), C("氏名", SpType.Text, "FullName"), C("所属", SpType.Text, "Dept"), C("職種", SpType.Text, "Job"), C("生年月日", SpType.DateTime, "Birth"), C("定年到達日", SpType.DateTime, "RetireDate")),
            app,
            L("部署募集", "DeptOpenings", "受入部署の募集 (自部署の担当者と働き方支援担当)",
                C("職種", SpType.Choice, "Title", choices: Jobs), C("部署", SpType.Lookup, "Dept", true, "部署マスタ"), C("業務内容", SpType.Note, "Work"), C("勤務地", SpType.Choice, "Site", choices: Sites),
                C("受入れ可能なパターン", SpType.Text, "Patterns"), C("週日数の下限", SpType.Number, "DaysMin"), C("週日数の上限", SpType.Number, "DaysMax"), C("必要なスキル", SpType.Note, "Skills"),
                C("人数", SpType.Number, "Headcount"), C("受入開始日", SpType.DateTime, "StartDate"), C("募集状態", SpType.Choice, "Status", true, choices: ["募集中", "充足", "停止"]), C("登録者", SpType.Person, "Owner")),
            L("公開項目設定", "FieldVisibility", "申請の項目ごとに部署へ出すか (働き方支援担当だけ)",
                C("項目", SpType.Text, "Title", true), C("部署に公開", SpType.Boolean, "Publish"), C("区分", SpType.Choice, "Sens", choices: ["基本", "業務", "機微"]), C("理由", SpType.Note, "Reason"), C("対象の申請", SpType.Number, "AppId")),
            L("部署向け申請情報", "DeptCandidateViews", "公開してよい項目だけを写した写し (提示した部署だけが読む。版の履歴は取らない)",
                [C("表示名", SpType.Text, "Title"), C("申請ID", SpType.Number, "AppId", true), C("公開先部署", SpType.Lookup, "Dept", true, "部署マスタ"),
                 .. Fields.Where(f => f.DefaultPublish && f.Name != "氏名").Select(f => C(f.Name, f.Type == SpType.Lookup ? SpType.Text : f.Type, f.Internal, choices: f.Type == SpType.Choice ? (f.Name == "希望職種" ? Jobs : Sites) : null)),
                 C("公開項目", SpType.Note, "Published")]),
            L("調整台帳", "MatchCases", "申請 × 募集の調整の状態 (提示した部署と働き方支援担当)",
                C("表示名", SpType.Text, "Title"), C("申請ID", SpType.Number, "AppId", true), C("募集", SpType.Lookup, "Opening", true, "部署募集"), C("部署", SpType.Lookup, "Dept", true, "部署マスタ"),
                C("状態", SpType.Choice, "Status", true, choices: caseStates), C("部署の回答者", SpType.Person, "DeptAnswerBy"), C("部署の回答日時", SpType.DateTime, "DeptAnswerAt"),
                C("部署コメント", SpType.Note, "DeptComment"), C("完了", SpType.Boolean, "Closed", true), C("最終更新", SpType.DateTime, "Touched", true)),
            L("雇用条件", "EmploymentTerms", "提示した雇用条件の版 (本人と働き方支援担当。版ごとに 1 行)",
                C("件名", SpType.Text, "Title"), C("調整ID", SpType.Number, "CaseId", true), C("版", SpType.Number, "Version"), C("本人", SpType.Person, "Employee"), C("週日数", SpType.Number, "Days"), C("1日の時間", SpType.Number, "Hours"),
                C("月額", SpType.Currency, "Wage"), C("契約期間(月)", SpType.Number, "Months"), C("業務内容", SpType.Note, "Work"), C("勤務地", SpType.Choice, "Site", choices: Sites), C("開始日", SpType.DateTime, "StartDate"), C("最新", SpType.Boolean, "IsLatest")),
            L("合意履歴", "AgreementLog", "本人の合意・否認と、働き方支援担当の承認・否認 (消さない)",
                C("件名", SpType.Text, "Title"), C("調整ID", SpType.Number, "CaseId", true), C("版", SpType.Number, "Version"), C("段階", SpType.Choice, "Step", choices: ["本人の合意", "働き方支援の承認"]),
                C("結果", SpType.Choice, "Outcome", choices: ["承認", "否認"]), C("回答者", SpType.Person, "By"), C("コメント", SpType.Note, "Comment"), C("日時", SpType.DateTime, "At", true)),
            L("連絡履歴", "ContactLog", "働き方支援担当からの働きかけとメモ (働き方支援担当だけ)",
                C("件名", SpType.Text, "Title"), C("宛先", SpType.Person, "To"), C("宛先の区分", SpType.Choice, "ToKind", choices: ["本人", "受入部署"]), C("種類", SpType.Choice, "Kind", choices: ["回答のお願い", "面談の調整", "書類のお願い", "結果の連絡", "メモ"]),
                C("調整ID", SpType.Number, "CaseId", true), C("申請ID", SpType.Number, "AppId", true), C("送信者", SpType.Person, "From"), C("日時", SpType.DateTime, "At", true)),
            L("監査ログ", "RehireAudit", "状態の遷移・権限の付与・公開項目の変更の記録 (働き方支援担当だけ。フローが書く)",
                C("操作", SpType.Text, "Title"), C("調整ID", SpType.Number, "CaseId", true), C("申請ID", SpType.Number, "AppId", true), C("前の状態", SpType.Text, "From"), C("後の状態", SpType.Text, "To"),
                C("操作者", SpType.Person, "Actor"), C("日時", SpType.DateTime, "At", true), C("内容", SpType.Note, "Note")),
        ];
    }

    /*================================================================ 権限 */

    public const string GroupHr = "再雇用_働き方支援";
    public static string GroupDept(string dept) => "再雇用_受入_" + dept;
    public const string ServiceAccount = "再雇用フロー用アカウント";

    /// <summary>推奨の設計での各リストの権限。「-」は権限なし。「本人の行」「自部署の行」は行の固有の権限 (フローが付ける)。</summary>
    public static readonly IReadOnlyDictionary<string, ListPermission> Permissions = new Dictionary<string, ListPermission>
    {
        ["部署マスタ"] = new("閲覧", "(全員と同じ)", "(全員と同じ)", "閲覧", "参照列の参照先"),
        ["規程パターン"] = new("閲覧", "(全員と同じ)", "(全員と同じ)", "閲覧", "選択肢の元。全社員が読む"),
        ["再雇用役割"] = new("閲覧", "(全員と同じ)", "(全員と同じ)", "閲覧", "アプリの表示の切替に使う。書き換えは働き方支援担当の申請 → フロー"),
        ["社員照合"] = new("-", "-", "-", "閲覧", "照合はフローが行う。希望者は他人の番号を引けない"),
        ["再雇用申請"] = new("-", "閲覧 (本人の行)", "-", "閲覧", "部署は読めない。部署には写し (部署向け申請情報) を見せる"),
        ["部署募集"] = new("-", "-", "閲覧 (自部署の行)", "閲覧", "登録・変更はフロー経由"),
        ["公開項目設定"] = new("-", "-", "-", "投稿", "変更するとフローが写しを作り直す"),
        ["部署向け申請情報"] = new("-", "-", "閲覧・版なし (自部署の行)", "閲覧", "版の履歴を取らない。非公開にした項目は行を作り直して消す"),
        ["調整台帳"] = new("-", "-", "閲覧 (自部署の行)", "閲覧", "回答はアプリ → フロー。支援担当のメモは置かない"),
        ["雇用条件"] = new("-", "閲覧 (本人の行)", "-", "閲覧", "版ごとに 1 行。前の版は消さない"),
        ["合意履歴"] = new("-", "閲覧 (本人の行)", "-", "閲覧", "書くのはフローだけ"),
        ["連絡履歴"] = new("-", "-", "-", "閲覧", "支援担当のメモもここ"),
        ["監査ログ"] = new("-", "-", "-", "閲覧", "書くのはフローだけ"),
        ["契約書"] = new("-", "閲覧 (本人の行)", "-", "閲覧", "ライブラリ。ファイルごとに固有の権限"),
        ["様式"] = new("-", "-", "-", "投稿", "ライブラリ。契約書のひな形"),
    };

    /// <summary>SharePoint のグループ (サイトに作る)。</summary>
    public static IReadOnlyList<(string Name, string Members)> Groups =>
        [(GroupHr, "働き方支援担当"), .. Depts.Select(d => (GroupDept(d), d + " の受入担当者"))];
}
