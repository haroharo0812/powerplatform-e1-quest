namespace PpQuest.Core.Knowledge;

/// <summary>E1 で使えるか。</summary>
public enum Tier
{
    /// <summary>標準コネクタ・標準機能 (E1 で使える)。</summary>
    Standard,

    /// <summary>Teams の中でだけ使える (Dataverse for Teams など)。</summary>
    TeamsOnly,

    /// <summary>プレミアム (Power Apps Premium / Power Automate Premium などが要る)。</summary>
    Premium,

    /// <summary>E1 に含まれない製品。</summary>
    NotIncluded,

    /// <summary>一次情報で確かめきれていない。</summary>
    Unverified,
}

/// <summary>部品 1 つ (コネクタ・機能) と、E1 で使えるかの判定と根拠。</summary>
public sealed record Component(string Id, string Name, string Category, Tier Tier, string Note, string Source);

/// <summary>
/// 2026-10-10 に調べた E1 の範囲。出典は各 URL。docs/調査メモ.md にも同じ内容をまとめている。
/// </summary>
public static class E1Facts
{
    public const string PlansCsv = "https://download.microsoft.com/download/e/3/e/e3e9faf2-f28b-490a-9ada-c6089a1fc5b0/Product%20names%20and%20service%20plan%20identifiers%20for%20licensing.csv";
    public const string PaFaq = "https://learn.microsoft.com/en-us/power-platform/admin/power-automate-licensing/faqs";
    public const string AppsFaq = "https://learn.microsoft.com/en-us/power-platform/admin/powerapps-licensing-faq";
    public const string Requests = "https://learn.microsoft.com/en-us/power-platform/admin/api-request-limits-allocations";
    public const string FlowLimits = "https://learn.microsoft.com/en-us/power-automate/limits-and-config";
    public const string SpDelegation = "https://learn.microsoft.com/en-us/power-apps/maker/canvas-apps/connections/connection-sharepoint-online";
    public const string Delegation = "https://learn.microsoft.com/en-us/power-apps/maker/canvas-apps/delegation-overview";
    public const string AppObject = "https://learn.microsoft.com/en-us/power-platform/power-fx/reference/object-app";
    public const string SpLimits = "https://learn.microsoft.com/en-us/office365/servicedescriptions/sharepoint-online-service-description/sharepoint-online-limits";
    public const string LargeLists = "https://support.microsoft.com/en-us/office/manage-large-lists-and-libraries-b4038448-ec0e-49b7-b853-679d3d8fb784";
    public const string SpConnector = "https://learn.microsoft.com/en-us/connectors/sharepointonline/";
    public const string GroupsConnector = "https://learn.microsoft.com/en-us/connectors/office365groups/";
    public const string ModernControls = "https://learn.microsoft.com/en-us/power-apps/maker/canvas-apps/controls/modern-controls/overview-modern-controls";
    public const string Connectors = "https://learn.microsoft.com/en-us/connectors/";

    /// <summary>Office 365 E1 (STANDARDPACK) のサービスプランのうち、この題材に関係するもの (Microsoft のライセンス CSV より)。</summary>
    public static readonly IReadOnlyList<(string Plan, string Name, bool InNoTeams)> E1Plans =
    [
        ("POWERAPPS_O365_P1", "Power Apps for Office 365", true),
        ("FLOW_O365_P1", "Power Automate for Office 365", true),
        ("SHAREPOINTSTANDARD", "SharePoint (Plan 1)", true),
        ("EXCHANGE_S_STANDARD", "Exchange Online (Plan 1)", true),
        ("FORMS_PLAN_E1", "Microsoft Forms (Plan E1)", true),
        ("PROJECTWORKMANAGEMENT", "Microsoft Planner", true),
        ("TEAMS1", "Microsoft Teams", false),
        ("CDS_O365_P1", "Common Data Service for Teams", true),
        ("POWER_VIRTUAL_AGENTS_O365_P1", "Power Virtual Agents for Office 365", true),
        ("SHAREPOINTWAC", "Office for the Web", true),
        ("MICROSOFTBOOKINGS", "Microsoft Bookings", true),
        ("BPOS_S_TODO_1", "To-Do (Plan 1)", true),
    ];

    /// <summary>部品の一覧。コネクタの Standard / Premium は各コネクタの Learn ページの表 (Power Apps / Power Automate の Class 欄) で確かめた。</summary>
    public static readonly IReadOnlyList<Component> Components =
    [
        new("sp", "SharePoint", "コネクタ", Tier.Standard, "リストの読み書き・権限付与・SharePoint REST の呼び出しまで標準", SpConnector),
        new("users", "Office 365 Users", "コネクタ", Tier.Standard, "ユーザーのプロフィール・上司", Connectors + "office365users/"),
        new("outlook", "Office 365 Outlook", "コネクタ", Tier.Standard, "メール送信・予定", Connectors + "office365/"),
        new("teams", "Microsoft Teams", "コネクタ", Tier.Standard, "チャネル投稿・アダプティブカード (Teams のあるライセンスで)", Connectors + "teams/"),
        new("approvals", "Approvals (Standard approvals)", "コネクタ", Tier.Standard, "承認の開始と待機 (「開始して待機」はフローで使う)", Connectors + "approvals/"),
        new("forms", "Microsoft Forms", "コネクタ", Tier.Standard, "回答をきっかけにフロー (Power Automate のみ)", Connectors + "microsoftforms/"),
        new("planner", "Planner", "コネクタ", Tier.Standard, "タスクの作成", Connectors + "planner/"),
        new("excel", "Excel Online (Business)", "コネクタ", Tier.Standard, "表の読み書き・Office Scripts の実行 (Run script)", Connectors + "excelonlinebusiness/"),
        new("onedrive", "OneDrive for Business", "コネクタ", Tier.Standard, "ファイルの保存", Connectors + "onedriveforbusiness/"),
        new("groups", "Office 365 Groups", "コネクタ", Tier.Standard, "グループのメンバー一覧 (役割の判定に使える)。1 接続 60 秒に 100 回まで", GroupsConnector),
        new("todo", "Microsoft To-Do (Business)", "コネクタ", Tier.Standard, "To Do のタスク", Connectors + "todo/"),
        new("bookings", "Microsoft Bookings", "コネクタ", Tier.Standard, "予約", Connectors + "microsoftbookings/"),
        new("canvas", "キャンバスアプリ (標準コネクタだけ)", "Power Apps", Tier.Standard, "Power Apps for Office 365 で実行できる", AppsFaq),
        new("cloudflow", "自動化・スケジュール・インスタントのクラウドフロー", "Power Automate", Tier.Standard, "Office 365 ライセンスに含まれる (標準コネクタ)", PaFaq),
        new("dvteams", "Dataverse for Teams", "データ", Tier.TeamsOnly, "Teams の中でだけ実行できる (外のブラウザーでは要ライセンス)", AppsFaq),
        new("dataverse", "Dataverse (通常の環境)", "データ", Tier.Premium, "Dataverse のテーブルを使うとプレミアム", AppsFaq),
        new("http", "HTTP / HTTP with Microsoft Entra ID", "コネクタ", Tier.Premium, "一般の Web API の呼び出しはプレミアム", Connectors + "webcontents/"),
        new("sql", "SQL Server", "コネクタ", Tier.Premium, "プレミアム", Connectors + "sql/"),
        new("word", "Word Online (Business) (テンプレートの差し込み)", "コネクタ", Tier.Premium, "プレミアム", Connectors + "wordonlinebusiness/"),
        new("custom", "カスタムコネクタ", "コネクタ", Tier.Premium, "Office 365 では使えない", PaFaq),
        new("gateway", "オンプレミスデータゲートウェイ", "機能", Tier.Premium, "Office 365 では使えない", PaFaq),
        new("modeldriven", "モデル駆動型アプリ", "Power Apps", Tier.Premium, "Dataverse を使うためプレミアム", AppsFaq),
        new("rpa", "デスクトップフロー (RPA) をクラウドから起動", "Power Automate", Tier.Premium, "Office 365 では不可。Windows の Power Automate for desktop は既定環境で手動実行だけ", PaFaq),
        new("aibuilder", "AI Builder", "機能", Tier.NotIncluded, "Office 365 には容量が付かない", PaFaq),
        new("bpf", "ビジネスプロセスフロー", "Power Automate", Tier.Premium, "Office 365 では不可", PaFaq),
        new("officescripts", "Office Scripts をフローから実行", "機能", Tier.Unverified, "コネクタは標準。E1 (Office for the Web のみ) で使えるかは今回一次情報で確かめきれなかった", Connectors + "excelonlinebusiness/"),
    ];

    public static Component Get(string id) => Components.First(c => c.Id == id);

    /// <summary>この題材 (社内依頼ポータル) が使う部品。</summary>
    public static readonly IReadOnlyList<string> SolutionParts = ["sp", "users", "outlook", "teams", "approvals", "forms", "planner", "groups", "canvas", "cloudflow"];

    /// <summary>Power Platform 要求 (PPR) の 24 時間の上限 (Learn「Requests limits and allocations」2026-09-08 版)。</summary>
    public const int PprOfficialPerUser = 6000;

    /// <summary>移行期間中、Office 365 ライセンスのフローに当てはめている上限 (1 フローあたり)。</summary>
    public const int PprTransitionPerFlow = 10000;

    /// <summary>Low (Microsoft 365 プラン) の「Apply to each」とページングの上限。</summary>
    public const int ApplyToEachLow = 5000;

    public const int PaginationLow = 5000;
    public const int RunDurationDays = 30;
    public const int IdleTurnOffDays = 90;
    public const int ActionsPerFlow = 500;
    public const int NestingDepth = 8;
    public const int SpCallsPerMinute = 600;

    public const int DataRowLimitDefault = 500;
    public const int DataRowLimitMax = 2000;
    public const int ListViewThreshold = 5000;
    public const int ItemsPerList = 30_000_000;
    public const int UniquePermsSupported = 50_000;
    public const int UniquePermsRecommended = 5_000;
    public const int LookupThreshold = 12;
    public const int AttachmentMb = 250;
}
