using PpQuest.Core.Knowledge;

namespace PpQuest.Core.Sim;

/// <summary>フローの手順 1 つ。Repeat はその手順が 1 回の実行で何回動くか (Apply to each の中なら件数)。</summary>
public sealed record FlowStep(string Name, string Connector, string Detail, int Repeat = 1, int Depth = 0);

/// <summary>フロー 1 本の設計と、題材のデータで 1 回動かしたときの手順。</summary>
public sealed record FlowDesign(
    string Id,
    string Name,
    string Kind,
    string Trigger,
    string Purpose,
    IReadOnlyList<FlowStep> Steps,
    double RunsPerDay,
    IReadOnlyList<string> Points,
    IReadOnlyList<string> Warnings)
{
    /// <summary>1 回の実行で数える Power Platform 要求 (アクションの実行回数。トリガーも 1 と数える)。</summary>
    public int PprPerRun => Steps.Sum(s => s.Repeat);

    public double PprPerDay => PprPerRun * RunsPerDay;

    /// <summary>使っているコネクタ (組み込みの操作を除く)。</summary>
    public IEnumerable<string> Connectors => Steps.Select(s => s.Connector).Where(c => c != "組み込み").Distinct();
}

/// <summary>
/// 題材「社内依頼ポータル」のフロー 5 本を、サンプルデータで 1 日分動かしたとして数える。
/// 数え方は Learn「What counts as an action」の説明 (成功も失敗も、ループの中の各回も、ページングも 1 回ずつ数える) による。
/// 実際のテナントで計測した値ではない。
/// </summary>
public static class FlowSim
{
    public static IReadOnlyList<FlowDesign> Build(SampleData d)
    {
        var perDay = d.Requests.Count / 730.0;
        var secretRate = d.Requests.Items.Count(r => (bool)r["機密"]!) / (double)d.Requests.Count;
        var highRate = d.Requests.Items.Count(r => r["金額"] is double a && a >= 100000) / (double)d.Requests.Count;
        var due = d.Requests.Items.Where(r => ((ChoiceValue)r["状態"]!).Value is "受付" or "対応中" or "承認待ち"
                                            && (DateTime)r["期限"]! <= SampleData.Today.AddDays(3)).ToList();
        var dueOwners = due.Select(r => ((PersonValue)r["担当者"]!).Email).Distinct().Count();
        var done = d.Requests.Items.Count(r => ((ChoiceValue)r["状態"]!).Value == "完了");
        var pages = (int)Math.Ceiling(Math.Min(done, E1Facts.PaginationLow) / 100.0);
        var countLoops = (int)Math.Ceiling(done / (double)E1Facts.PaginationLow);

        var approval = new FlowDesign("approve", "依頼の承認", "自動化", "SharePoint: アイテムが作成または変更されたとき",
            "金額が 10 万円以上の依頼を部長が承認し、結果を書き戻して知らせる",
            [
                new("トリガー (トリガー条件: 状態 = 承認待ち)", "SharePoint", "@equals(triggerOutputs()?['body/状態/Value'], '承認待ち')"),
                new("部署の部長を調べる", "SharePoint", "部署マスタ から 部長 を取得 (Get item)"),
                new("条件: 金額 >= 100000", "組み込み", $"このデータでは {highRate:P0} の依頼が当てはまる"),
                new("開始して承認を待機", "Approvals", "承認者 = 部長、詳細にアプリへのリンク (?ID=…)"),
                new("条件: 承認された?", "組み込み", "outcome = Approve"),
                new("アイテムの更新 (状態・承認者・承認日)", "SharePoint", "トリガー条件があるので、この更新で再び動かない"),
                new("Teams にカードを投稿", "Microsoft Teams", "依頼者へチャットでアダプティブカード"),
                new("メールの送信 (V2)", "Office 365 Outlook", "依頼者と担当者へ"),
                new("監査ログに追加", "SharePoint", "監査ログ リストへ 1 行"),
            ],
            perDay * highRate,
            ["トリガー条件で「承認待ち」の時だけ動かす (更新のたびに動いて無限ループになるのを防ぐ)", "承認待ちは最大 30 日 (実行時間の上限)", "フローの所有者を個人でなく共有のアカウントにしておくと、退職で止まらない"],
            ["承認が 30 日を超えると、待機中の手順は時間切れになる"]);

        var reminder = new FlowDesign("remind", "期限リマインド", "スケジュール", "毎日 8:00 (Recurrence)",
            "期限が 3 日以内で未完了の依頼を、担当者ごとにまとめて 1 通で知らせる",
            [
                new("繰り返し (毎日 8:00 JST)", "組み込み", "タイムゾーンを東京にする"),
                new("複数の項目の取得 (OData で絞る)", "SharePoint", "期限 le '{3 日後}' and 状態 ne '完了' (サーバー側で絞る。1 ページ 100 件と仮定)", Math.Max(1, (int)Math.Ceiling(due.Count / 100.0))),
                new("担当者のメールを重複なく取り出す", "組み込み", "union(担当者の配列, 担当者の配列)"),
                new("Apply to each (担当者ごと)", "組み込み", $"{dueOwners} 人", dueOwners),
                new("その人の分だけ絞り込む (Filter array)", "組み込み", "メールが一致する行", dueOwners, 1),
                new("HTML の表を作る", "組み込み", "件名・期限・状態", dueOwners, 1),
                new("メールの送信 (V2)", "Office 365 Outlook", "1 人 1 通 (件数 0 なら送らない)", dueOwners, 1),
            ],
            1,
            ["SharePoint の絞り込みは「フィルター クエリ」に書く (取ってから絞ると件数が多い)", "Apply to each は Low (Microsoft 365 プラン) で 5,000 件まで", "同じ人に何通も送らず、まとめて 1 通"],
            due.Count > E1Facts.ApplyToEachLow ? ["期限の近い依頼が 5,000 件を超えている"] : []);

        var counter = new FlowDesign("count", "完了件数の集計", "インスタント (Power Apps から)", "Power Apps (V2)",
            "アプリでは委任できない件数 (CountRows) を、フローがサーバー側で数えてアプリに返す",
            [
                new("Power Apps (V2) のトリガー", "Power Apps", "引数: 状態 (テキスト)"),
                new("複数の項目の取得 (ページングあり)", "SharePoint", $"状態 eq '完了'。ページング上限 5,000 件 (Low) のため {countLoops} 回に分ける (1 ページ 100 件と仮定)", pages),
                new("Do until (ID で区切って次の 5,000 件へ)", "組み込み", $"{countLoops} 回", countLoops),
                new("件数を変数に足す", "組み込み", "length(body('複数の項目の取得')?['value'])", countLoops, 1),
                new("Power App またはフローに応答する", "Power Apps", "件数 (数値) を返す"),
            ],
            20,
            ["1 日 20 回、集計画面で呼ばれると仮定", $"完了は {done:N0} 件。Low のページング上限 5,000 件を超えるので、ID の範囲で区切って数える", "アプリ側は Set(varDone, 完了件数の集計.Run(\"完了\").count)"],
            done > E1Facts.PaginationLow ? [$"1 回の取得では {E1Facts.PaginationLow:N0} 件までしか取れない (完了は {done:N0} 件)"] : []);

        var secret = new FlowDesign("secret", "機密の権限設定", "自動化", "SharePoint: アイテムが作成されたとき (トリガー条件: 機密 = はい)",
            "機密の依頼だけ継承を切り、関係者にだけ読み取りを付ける",
            [
                new("トリガー (トリガー条件: 機密 = true)", "SharePoint", "@equals(triggerOutputs()?['body/機密'], true)"),
                new("SharePoint に HTTP 要求を送信 (継承を切る)", "SharePoint", "POST _api/web/lists/getbytitle('依頼')/items(ID)/breakroleinheritance(copyRoleAssignments=false)"),
                new("アイテムへのアクセス権の付与 (依頼者)", "SharePoint", "閲覧"),
                new("アイテムへのアクセス権の付与 (担当者)", "SharePoint", "編集"),
                new("アイテムへのアクセス権の付与 (部長)", "SharePoint", "閲覧"),
                new("監査ログに追加", "SharePoint", "誰に何を付けたか"),
            ],
            perDay * secretRate,
            ["継承を切るのは機密の行だけ (固有の権限は 1 リスト 5,000 までが推奨)", "SharePoint に HTTP 要求を送信は SharePoint コネクタの標準アクション (一般の HTTP コネクタはプレミアム)"],
            []);

        var forms = new FlowDesign("forms", "Forms から受付", "自動化", "Microsoft Forms: 新しい応答が送信されるとき",
            "社外の人でも出せる Forms の回答を依頼リストに入れ、担当チームに知らせる",
            [
                new("トリガー", "Microsoft Forms", "フォームを選ぶ"),
                new("応答の詳細を取得する", "Microsoft Forms", "回答の中身"),
                new("項目の作成", "SharePoint", "依頼 リストへ (状態 = 受付)"),
                new("Planner にタスクを作成", "Planner", "担当チームのプランへ"),
                new("Teams のチャネルに投稿", "Microsoft Teams", "新しい依頼のお知らせ"),
            ],
            perDay * 0.3,
            ["Forms のコネクタは Power Automate だけ (Power Apps からは使えない)"],
            []);

        return [approval, reminder, counter, secret, forms];
    }

    /// <summary>1 日の合計と上限。所有者 1 人がすべて持つとした場合。</summary>
    public static (double Total, int Official, int Transition) Daily(IReadOnlyList<FlowDesign> flows) =>
        (flows.Sum(f => f.PprPerDay), E1Facts.PprOfficialPerUser, E1Facts.PprTransitionPerFlow);

    /// <summary>全フローが標準コネクタだけか。</summary>
    public static IReadOnlyList<(string Connector, Tier Tier)> ConnectorTiers(IEnumerable<FlowDesign> flows)
    {
        var map = new Dictionary<string, string>
        {
            ["SharePoint"] = "sp", ["Approvals"] = "approvals", ["Microsoft Teams"] = "teams", ["Office 365 Outlook"] = "outlook",
            ["Microsoft Forms"] = "forms", ["Planner"] = "planner", ["Power Apps"] = "canvas",
        };
        return flows.SelectMany(f => f.Connectors).Distinct()
            .Select(c => (c, map.TryGetValue(c, out var id) ? E1Facts.Get(id).Tier : Tier.Unverified)).ToList();
    }
}
