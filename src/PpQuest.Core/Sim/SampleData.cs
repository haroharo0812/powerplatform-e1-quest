namespace PpQuest.Core.Sim;

/// <summary>
/// 題材「社内依頼ポータル」の SharePoint リスト一式を、決まった乱数で作る (毎回同じ中身)。
/// 依頼は既定で 6,000 件 (委任しない式は 500 / 2,000 件で打ち切られることを確かめるため)。
/// 人名・メールは架空 (contoso.example)。
/// </summary>
public sealed class SampleData
{
    /// <summary>シミュレーターの「今日」。</summary>
    public static readonly DateTime Today = new(2026, 10, 10);

    public const string Domain = "contoso.example";

    public static readonly string[] Kinds = ["修理", "購入", "IT", "総務"];
    public static readonly string[] States = ["受付", "対応中", "承認待ち", "完了", "差戻し"];
    public static readonly string[] Priorities = ["高", "中", "低"];
    public static readonly string[] Roles = ["管理者", "承認者", "担当者", "一般"];
    public static readonly string[] DeptNames = ["総務部", "経理部", "営業部", "開発部", "製造部", "情報システム部"];

    public required SpList Departments { get; init; }
    public required SpList AppRoles { get; init; }
    public required SpList Requests { get; init; }
    public required SpList WorkLogs { get; init; }
    public required SpList AuditLog { get; init; }
    public required SpList Settings { get; init; }
    public required IReadOnlyList<AppUser> Users { get; init; }

    public IEnumerable<SpList> Lists => [Departments, AppRoles, Requests, WorkLogs, AuditLog, Settings];

    public SpList? List(string name) => Lists.FirstOrDefault(l => l.Name == name || l.InternalName == name);

    public AppUser UserByRole(string role) => Users.First(u => u.Role == role);

    public static SampleData Build(int requestCount = 6000, int seed = 20261010)
    {
        var rnd = new Random(seed);
        var users = new List<AppUser>
        {
            new("佐藤 一郎", $"sato@{Domain}", "管理者", "情報システム部", "システム管理"),
            new("鈴木 花子", $"suzuki@{Domain}", "承認者", "総務部", "総務部長"),
            new("高橋 健", $"takahashi@{Domain}", "承認者", "経理部", "経理部長"),
            new("田中 美咲", $"tanaka@{Domain}", "担当者", "総務部", "総務担当"),
            new("伊藤 翔", $"ito@{Domain}", "担当者", "情報システム部", "IT 担当"),
            new("渡辺 恵", $"watanabe@{Domain}", "担当者", "製造部", "設備担当"),
            new("山本 大輔", $"yamamoto@{Domain}", "一般", "営業部", "営業"),
            new("中村 さくら", $"nakamura@{Domain}", "一般", "開発部", "開発"),
        };

        var dept = new SpList { Name = "部署マスタ", InternalName = "Departments", Purpose = "部署の一覧 (参照先)" };
        dept.Columns.AddRange([
            new SpColumn("ID", SpType.Id, Internal: "ID"), new SpColumn("部署名", SpType.Text, Internal: "Title"), new SpColumn("部長", SpType.Person, Internal: "Head"),
            new SpColumn("拠点", SpType.Choice, Choices: ["本社", "工場", "支店"], Internal: "Site"),
        ]);
        for (var i = 0; i < DeptNames.Length; i++)
        {
            var head = users.FirstOrDefault(u => u.Department == DeptNames[i] && u.Role == "承認者") ?? users[0];
            dept.Items.Add(new() { ["ID"] = i + 1, ["部署名"] = DeptNames[i], ["部長"] = head.Person, ["拠点"] = new ChoiceValue(i == 4 ? "工場" : i == 2 ? "支店" : "本社") });
        }

        var roles = new SpList { Name = "権限", InternalName = "AppRoles", Purpose = "誰がどの役割か (アプリの表示切替に使う)" };
        roles.Columns.AddRange([
            new SpColumn("ID", SpType.Id, Internal: "ID"), new SpColumn("氏名", SpType.Text, Internal: "Title"), new SpColumn("メール", SpType.Text, Indexed: true, Internal: "Mail"),
            new SpColumn("役割", SpType.Choice, Choices: Roles, Internal: "Role"), new SpColumn("部署", SpType.Lookup, "部署マスタ", Internal: "Dept"),
        ]);
        for (var i = 0; i < users.Count; i++)
        {
            var d = Array.IndexOf(DeptNames, users[i].Department) + 1;
            roles.Items.Add(new() { ["ID"] = i + 1, ["氏名"] = users[i].DisplayName, ["メール"] = users[i].Email, ["役割"] = new ChoiceValue(users[i].Role), ["部署"] = new LookupValue(d, users[i].Department) });
        }

        var req = new SpList { Name = "依頼", InternalName = "Requests", Purpose = "依頼の本体 (件数が多い)" };
        req.Columns.AddRange([
            new SpColumn("ID", SpType.Id, Internal: "ID"), new SpColumn("件名", SpType.Text, Internal: "Title"), new SpColumn("種別", SpType.Choice, Choices: Kinds, Internal: "Kind"),
            new SpColumn("状態", SpType.Choice, Choices: States, Indexed: true, Internal: "Status"), new SpColumn("優先度", SpType.Choice, Choices: Priorities, Internal: "Priority"),
            new SpColumn("依頼者", SpType.Person, Internal: "Requester"), new SpColumn("担当者", SpType.Person, Internal: "Assignee"), new SpColumn("部署", SpType.Lookup, "部署マスタ", Internal: "Dept"),
            new SpColumn("期限", SpType.DateTime, Indexed: true, Internal: "DueDate"), new SpColumn("金額", SpType.Currency, Internal: "Amount"), new SpColumn("機密", SpType.Boolean, Internal: "Secret"),
            new SpColumn("登録日時", SpType.DateTime, Indexed: true, Internal: "Created"), new SpColumn("詳細", SpType.Note, Internal: "Detail"),
        ]);
        string[] subjects = ["空調の異音", "ノート PC の追加", "会議室のプロジェクター故障", "名刺の発注", "VPN に入れない", "工具の購入", "照明の交換", "共有フォルダーの権限", "制服の発注", "プリンターの紙詰まり"];
        var staff = users.Where(u => u.Role == "担当者").ToList();
        for (var i = 1; i <= requestCount; i++)
        {
            var created = Today.AddDays(-(int)((requestCount - i) * 730.0 / requestCount)).AddHours(rnd.Next(8, 19));
            var age = (Today - created).TotalDays;
            var state = age > 40 ? (rnd.Next(10) < 9 ? "完了" : "差戻し") : States[rnd.Next(States.Length)];
            var requester = users[rnd.Next(users.Count)];
            var d = Array.IndexOf(DeptNames, requester.Department) + 1;
            req.Items.Add(new()
            {
                ["ID"] = i,
                ["件名"] = subjects[rnd.Next(subjects.Length)] + $" #{i}",
                ["種別"] = new ChoiceValue(Kinds[rnd.Next(Kinds.Length)]),
                ["状態"] = new ChoiceValue(state),
                ["優先度"] = new ChoiceValue(Priorities[rnd.Next(Priorities.Length)]),
                ["依頼者"] = requester.Person,
                ["担当者"] = staff[rnd.Next(staff.Count)].Person,
                ["部署"] = new LookupValue(d, requester.Department),
                ["期限"] = created.Date.AddDays(rnd.Next(3, 21)),
                ["金額"] = rnd.Next(8) == 0 ? null : (double)(rnd.Next(0, 60) * 5000),
                ["機密"] = rnd.Next(10) == 0,
                ["登録日時"] = created,
                ["詳細"] = "詳細の本文 (サンプル)",
            });
        }

        var logs = new SpList { Name = "作業記録", InternalName = "WorkLogs", Purpose = "依頼ごとの作業 (1 対多)" };
        logs.Columns.AddRange([
            new SpColumn("ID", SpType.Id, Internal: "ID"), new SpColumn("内容", SpType.Text, Internal: "Title"), new SpColumn("対象依頼", SpType.Lookup, "依頼", Indexed: true, Internal: "Request"),
            new SpColumn("作業時間", SpType.Number, Internal: "Hours"), new SpColumn("記入者", SpType.Person, Internal: "Worker"), new SpColumn("作業日", SpType.DateTime, Internal: "WorkDate"),
        ]);
        string[] works = ["現地確認", "部品手配", "交換作業", "動作確認", "業者連絡", "設定変更"];
        var lid = 1;
        foreach (var r in req.Items.Where(r => ((ChoiceValue)r["状態"]!).Value != "受付").TakeLast(400))
        {
            var n = rnd.Next(1, 4);
            for (var k = 0; k < n; k++)
                logs.Items.Add(new()
                {
                    ["ID"] = lid++,
                    ["内容"] = works[rnd.Next(works.Length)],
                    ["対象依頼"] = new LookupValue((int)r["ID"]!, (string)r["件名"]!),
                    ["作業時間"] = rnd.Next(1, 9) * 0.5,
                    ["記入者"] = r["担当者"],
                    ["作業日"] = ((DateTime)r["登録日時"]!).Date.AddDays(k + 1),
                });
        }

        var audit = new SpList { Name = "監査ログ", InternalName = "AuditLog", Purpose = "フローが書く操作の記録" };
        audit.Columns.AddRange([new SpColumn("ID", SpType.Id, Internal: "ID"), new SpColumn("操作", SpType.Text, Internal: "Title"), new SpColumn("対象ID", SpType.Number, Internal: "TargetId"), new SpColumn("実行者", SpType.Person, Internal: "Actor"), new SpColumn("日時", SpType.DateTime, Internal: "At")]);

        var settings = new SpList { Name = "設定", InternalName = "AppSettings", Purpose = "色・文言などアプリの設定値" };
        settings.Columns.AddRange([new SpColumn("ID", SpType.Id, Internal: "ID"), new SpColumn("キー", SpType.Text, Internal: "Title"), new SpColumn("値", SpType.Text, Internal: "Value")]);
        (string, string)[] kv = [("主色", "#0F6CBD"), ("強調色", "#C239B3"), ("背景色", "#F5F5F5"), ("アプリ名", "社内依頼ポータル"), ("問合せ先", $"helpdesk@{Domain}")];
        for (var i = 0; i < kv.Length; i++) settings.Items.Add(new() { ["ID"] = i + 1, ["キー"] = kv[i].Item1, ["値"] = kv[i].Item2 });

        return new SampleData { Departments = dept, AppRoles = roles, Requests = req, WorkLogs = logs, AuditLog = audit, Settings = settings, Users = users };
    }
}
