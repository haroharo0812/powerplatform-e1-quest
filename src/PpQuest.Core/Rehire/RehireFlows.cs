using PpQuest.Core.Knowledge;
using PpQuest.Core.Sim;

namespace PpQuest.Core.Rehire;

/// <summary>
/// 再雇用支援のフロー 9 本。どれも標準コネクタ (SharePoint・Office 365 Outlook・Office 365 Users・Approvals・OneDrive for Business・Power Apps) だけ。
/// Power Apps から呼ぶフローは「実行のみのユーザー」の設定で、SharePoint はフロー用アカウントの接続 (所有者の接続)、
/// Office 365 Users は呼び出した人の接続にする。こうすると「誰が呼んだか」を Get my profile (V2) で確かめてから、権限を持つアカウントで書ける。
/// 1 日の回数は題材の件数 (100 日で申請 48 件) から出した見込みで、実測ではない。
/// </summary>
public static class RehireFlows
{
    private const string Sp = "SharePoint", Outlook = "Office 365 Outlook", Users = "Office 365 Users", Apps = "Power Apps", Appr = "Approvals", Od = "OneDrive for Business", Built = "組み込み";

    private static FlowStep Caller() => new("呼び出した人を確かめる: Get my profile (V2)", Users, "接続は「実行のみのユーザーが指定」。メールを再雇用役割リストと突き合わせる");

    private static FlowStep Role() => new("役割を引く: 複数の項目の取得 (再雇用役割)", Sp, "フィルター クエリ: Mail eq '{呼び出した人のメール}'");

    private static FlowStep Break(string list) => new($"継承を切る: SharePoint に HTTP 要求を送信 ({list})", Sp, "POST _api/web/lists/getbytitle('…')/items(ID)/breakroleinheritance(copyRoleAssignments=false)");

    private static FlowStep GrantGroup(string who, string level) => new($"権限の付与: {who} に {level}", Sp, "POST …/roleassignments/addroleassignment(principalid=グループのID, roledefid=権限レベルのID)");

    private static FlowStep Audit() => new("監査ログに追加 (項目の作成)", Sp, "操作・前後の状態・操作者・日時");

    private static FlowStep Mail(string to, int n = 1, int depth = 0) => new($"メールの送信: 共有メールボックスから ({to})", Outlook, "Send an email from a shared mailbox (V2)。本文に機微の項目は書かず、アプリへのリンクだけ", n, depth);

    private static FlowStep Respond() => new("Power App またはフローに応答する", Apps, "ok と message を返す (失敗の理由を画面に出す)");

    public static IReadOnlyList<FlowDesign> Build(RehireWorld w)
    {
        var days = Math.Max(1, (RehireData.Today - w.Applications.Min(a => a.SubmittedAt)).TotalDays);
        var hr = w.HrUsers.Count();
        var deptPer = Math.Max(1, w.Users.Count(u => u.Role == RRole.Dept) / RehireSchema.Depts.Length);
        var appsPerDay = w.Applications.Count / days;
        var presents = w.Cases.Count / days;
        var answers = w.Cases.Count(c => c.State != RehireStates.Presented) / days;
        var offers = w.Cases.Sum(c => c.Terms.Count) / days;
        var contracts = w.Cases.Count(c => c.State == RehireStates.Concluded || c.ContractIssued) / days;
        var open = w.Cases.Count(c => !c.Closed);
        var stalled = w.Stalled(5).Count;
        var projections = Math.Max(1, w.Projections.Count);

        var apply = new FlowDesign("apply", "申請の受付", "インスタント (Power Apps から)", "Power Apps (V2): 申請画面の「申請する」",
            "社員番号の照合・重複の確認・規程パターンの確認をしてから申請を作り、本人と働き方支援担当にだけ読める権限を付ける",
            [
                new("Power Apps (V2) のトリガー", Apps, "引数: 社員番号・規程パターン・希望 (テキスト・数値)"),
                Caller(),
                new("社員照合: 複数の項目の取得", Sp, "Title eq '{社員番号}' and Mail eq '{呼び出した人のメール}' (社員照合はフロー用アカウントと働き方支援担当しか読めない)"),
                new("条件: 照合が 1 件か", Built, "0 件なら「社員番号がログインしている人と一致しません」を返して終わる"),
                new("重複の確認: 複数の項目の取得 (再雇用申請)", Sp, "EmpNo eq '{社員番号}' and Status ne '取下げ'"),
                new("規程パターンの確認: 複数の項目の取得", Sp, "Code eq '{パターン}' and Active eq 1。週日数が範囲内か"),
                new("項目の作成 (再雇用申請)", Sp, "申請者 = 呼び出した人 (Claims)、状態 = 受付、照合結果 = 一致。氏名・現所属・現職種・定年到達日は社員照合から入れる (本人に入れさせない)"),
                Break("再雇用申請"),
                new("権限の付与: 本人に閲覧", Sp, "アイテムまたはフォルダーへのアクセス権の付与 (Can view)"),
                GrantGroup(RehireSchema.GroupHr, "閲覧"),
                Audit(),
                Mail("本人: 受付完了"),
                Mail("働き方支援担当: 新しい申請"),
                Respond(),
            ],
            appsPerDay,
            ["アプリは Patch しない。書くのはフロー用アカウントだけなので、リストを直接開いても書き換えられない", "「作成者のみ読み取り」の設定は使わない (フローが作ると作成者はフロー用アカウントになる)", "社員番号の形 (6 桁) はアプリで、本人のものかはフローで確かめる"],
            []);

        var opening = new FlowDesign("opening", "募集の登録", "インスタント (Power Apps から)", "Power Apps (V2): 募集の登録画面",
            "呼び出した人の部署で募集を作り、自部署のグループと働き方支援担当にだけ読める権限を付ける",
            [
                new("Power Apps (V2) のトリガー", Apps, "引数: 職種・業務内容・勤務地・受入れ可能なパターン (カンマ区切り)・日数・スキル・人数・開始日"),
                Caller(), Role(),
                new("条件: 役割 = 受入部署 または 働き方支援", Built, "部署は画面から受け取らず、再雇用役割リストの部署を使う"),
                new("項目の作成 (部署募集)", Sp, "部署 = 役割リストの部署、募集状態 = 募集中"),
                Break("部署募集"),
                GrantGroup("自部署のグループ", "閲覧"),
                GrantGroup(RehireSchema.GroupHr, "閲覧"),
                Audit(), Mail("働き方支援担当: 募集の登録"), Respond(),
            ],
            w.Openings.Count / days,
            ["他部署の名前で募集を作れない (部署は役割リストで決まる)"],
            []);

        var present = new FlowDesign("present", "部署へ提示", "インスタント (Power Apps から)", "Power Apps (V2): マッチング画面の「提示する」",
            "公開してよい項目だけを写した「部署向け申請情報」と「調整台帳」の行を作り、その部署にだけ読める権限を付けて知らせる",
            [
                new("Power Apps (V2) のトリガー", Apps, "引数: 申請ID・募集ID"),
                Caller(), Role(),
                new("条件: 役割 = 働き方支援", Built, "ほかの役割なら断る"),
                new("申請の取得 (Get item)", Sp, "再雇用申請"),
                new("募集の取得 (Get item)", Sp, "部署募集。規程パターンが受入れ対象かを確かめる"),
                new("公開項目の取得: 複数の項目の取得 (公開項目設定)", Sp, "全体の設定と、この申請だけの非公開"),
                new("公開してよい項目だけの形を作る (選択・作成)", Built, "非公開の項目は列ごと入れない。氏名が非公開なら表示名は「候補者 #番号」"),
                new("項目の作成 (部署向け申請情報)", Sp, "このリストは版の履歴を取らない"),
                Break("部署向け申請情報"),
                GrantGroup("提示先の部署のグループ", "閲覧 (版の履歴なし)"),
                GrantGroup(RehireSchema.GroupHr, "閲覧"),
                new("項目の作成 (調整台帳)", Sp, "状態 = 部署回答待ち"),
                Break("調整台帳"),
                GrantGroup("提示先の部署のグループ", "閲覧"),
                GrantGroup(RehireSchema.GroupHr, "閲覧"),
                new("申請の状態を「調整中」に (項目の更新)", Sp, ""),
                Audit(),
                new("部署の担当者を取得 (再雇用役割)", Sp, "Dept の担当者"),
                new("Apply to each (担当者ごと)", Built, $"1 部署 {deptPer} 人", deptPer),
                Mail("受入部署: 候補者の提示", deptPer, 1),
                Respond(),
            ],
            presents,
            ["SharePoint には列単位の権限が無い。だから「見せてよい項目だけの別のリスト」を作って、そちらに権限を付ける", "非公開にした項目が版の履歴に残らないよう、写しのリストは版をオフにし、権限レベルも「版の表示」を外したものにする"],
            []);

        var answer = new FlowDesign("answer", "部署の回答", "インスタント (Power Apps から)", "Power Apps (V2): 候補の画面の「承認」「否認」",
            "呼び出した人が提示先の部署の担当者か確かめてから、調整台帳に回答を書き、働き方支援担当に知らせる",
            [
                new("Power Apps (V2) のトリガー", Apps, "引数: 調整ID・回答 (承認 / 否認)・コメント"),
                Caller(), Role(),
                new("調整の取得 (Get item)", Sp, "調整台帳"),
                new("条件: 部署が一致 かつ 状態 = 部署回答待ち", Built, "違えば断る (二重の回答・他部署の回答を防ぐ)。否認は理由が必須"),
                new("項目の更新 (調整台帳)", Sp, "状態・回答者・回答日時・部署コメント・最終更新"),
                Audit(),
                Mail("働き方支援担当: 部署の回答", hr),
                Respond(),
            ],
            answers,
            ["働き方支援担当が部署の代わりに回答することはできない (役割で断る)"],
            []);

        var terms = new FlowDesign("terms", "条件の提示と合意", "インスタント (Power Apps から)", "Power Apps (V2): 雇用条件の画面の「提示する」",
            "雇用条件の新しい版を作って本人に承認 (合意 / 否認) を依頼し、合意なら働き方支援担当の最終承認へ。すべての回答を合意履歴に残す",
            [
                new("Power Apps (V2) のトリガー", Apps, "引数: 調整ID・週日数・時間・月額・期間・業務・勤務地・開始日"),
                Caller(), Role(),
                new("条件: 役割 = 働き方支援 かつ 状態 = 部署承認 / 条件見直し", Built, "規程パターンの日数の範囲も確かめる"),
                new("前の版の「最新」を外す (複数の項目の取得 → 更新)", Sp, "前の版は消さない"),
                new("項目の作成 (雇用条件・新しい版)", Sp, "版 = 前の版 + 1"),
                Break("雇用条件"),
                new("権限の付与: 本人に閲覧", Sp, "Can view"),
                GrantGroup(RehireSchema.GroupHr, "閲覧"),
                new("調整台帳を「本人確認中」に", Sp, ""),
                Mail("本人: 条件の確認のお願い"),
                new("開始して承認を待機 (本人・カスタム応答: 合意 / 否認)", Appr, "詳細に条件の版と、アプリへのリンク。応答はメール・承認センターから"),
                new("合意履歴に追加 (本人の回答)", Sp, "版・結果・コメント・日時・回答者"),
                new("条件: 合意?", Built, "否認なら調整台帳を「条件見直し」にして働き方支援担当へ知らせ、終わる"),
                new("調整台帳を「最終確認中」に", Sp, ""),
                new("開始して承認を待機 (働き方支援担当: 承認 / 否認)", Appr, "最初に応答した人で決まる (働き方支援グループ)"),
                new("合意履歴に追加 (支援担当の回答)", Sp, ""),
                new("調整台帳を「成約」または「条件見直し」に", Sp, "成約になると「契約書の作成」が動く"),
                Audit(),
                Mail("本人・受入部署: 結果"),
                Respond(),
            ],
            offers,
            [$"承認を待てるのは 1 回の実行の上限 {E1Facts.RunDurationDays} 日まで。回答が無いまま 30 日を超えると止まるので、滞留の通知で先に働きかける", "承認の記録は承認センターにも残る。合意履歴リストにも同じ内容を書いておく (アプリと監査で使う)"],
            []);

        var contract = new FlowDesign("contract", "契約書の作成", "自動化", "SharePoint: アイテムが作成または変更されたとき (調整台帳。トリガー条件: 状態 = 成約)",
            "HTML のひな形に差し込み、OneDrive で PDF に変換し、契約書ライブラリに保存して本人と働き方支援担当にだけ権限を付ける",
            [
                new("トリガー (トリガー条件: 状態 = 成約)", Sp, "@equals(triggerOutputs()?['body/Status/Value'], '成約')"),
                new("雇用条件 (最新の版) と合意履歴の取得", Sp, "CaseId eq {ID} and IsLatest eq 1", 2),
                new("ひな形の取得: ファイル コンテンツの取得 (様式ライブラリ)", Sp, "契約書のひな形.html"),
                new("差し込み (作成: replace を重ねる)", Built, $"{RehireContract.Keys.Count} 個の {{{{項目}}}} を置き換える。埋まらない項目があれば止める"),
                new("ファイルの作成 (OneDrive・作業フォルダ .html)", Od, "フロー用アカウントの OneDrive"),
                new("待ち (1 分)", Built, "作成直後の変換が失敗することがある (コネクタの既知の問題)"),
                new("ファイルの変換 (PDF)", Od, "Convert file。変換できるのは 2MB まで"),
                new("ファイルの作成 (契約書ライブラリ)", Sp, "再雇用契約書_{社員番号}_v{版}_{調整ID}.pdf"),
                Break("契約書"),
                new("権限の付与: 本人に閲覧", Sp, "Can view"),
                GrantGroup(RehireSchema.GroupHr, "閲覧"),
                new("作業ファイルの削除 (OneDrive)", Od, ""),
                new("調整台帳を「契約書発行済」に・リンクを書く", Sp, "このトリガー条件 (成約) に当たらなくなるので、ループしない"),
                Audit(),
                Mail("本人: 契約書の確認"),
            ],
            contracts,
            ["Word テンプレートへの差し込み (Word Online (Business)) はプレミアムなので使わない", "Power Apps の PDF 関数は試験的な機能で、日本語などラテン文字以外が出ないことがあるので使わない", "電子署名 (SharePoint eSignature) は従量課金の別契約で E1 の範囲外。署名・押印は紙か別の手段"],
            []);

        var reach = new FlowDesign("reach", "働きかけの送信", "インスタント (Power Apps から)", "Power Apps (V2): 働きかけの画面の「送信」",
            "本人または受入部署の担当者へ、共有メールボックスから連絡を送り、連絡履歴に残す",
            [
                new("Power Apps (V2) のトリガー", Apps, "引数: 調整ID・宛先の区分・種類・本文"),
                Caller(), Role(),
                new("条件: 役割 = 働き方支援", Built, ""),
                new("宛先を決める (調整台帳と再雇用役割の取得)", Sp, "本人ならその申請者、部署なら提示先の部署の担当者", 2),
                new("Apply to each (宛先ごと)", Built, $"{deptPer} 人まで", deptPer),
                Mail("宛先", deptPer, 1),
                new("連絡履歴に追加", Sp, "宛先・種類・件名・送信者・日時", deptPer, 1),
                Respond(),
            ],
            w.Contacts.Count / days + 1,
            ["連絡は Teams ではなくメール (今は別のコミュニケーションツールを使っているため、Teams は構成から外す)"],
            []);

        var stall = new FlowDesign("stall", "滞留の通知", "スケジュール", "毎朝 8:00 (Recurrence・東京)",
            "5 日以上止まっている調整と、7 日以上未提示の申請を、働き方支援担当に 1 通にまとめて知らせる",
            [
                new("繰り返し (毎日 8:00 JST)", Built, ""),
                new("複数の項目の取得 (調整台帳・OData で絞る)", Sp, $"Closed eq 0 and Touched lt '{{5 日前}}' (今は {stalled} 件)", Math.Max(1, (int)Math.Ceiling(open / 100.0))),
                new("複数の項目の取得 (再雇用申請)", Sp, "Status eq '受付' and SubmittedAt lt '{7 日前}'"),
                new("HTML の表を作る", Built, "状態・止まっている日数・次に動く人", 2),
                Mail("働き方支援担当: 今日の働きかけ候補 (0 件なら送らない)"),
            ],
            1,
            ["本人・部署へ自動で催促はしない (働き方支援担当が状況を見て働きかける)"],
            []);

        var republish = new FlowDesign("republish", "公開項目の再反映", "自動化", "SharePoint: アイテムが作成または変更されたとき (公開項目設定)",
            "公開項目を変えたら、進行中の写しを作り直す。非公開にした項目の値が写しに残らないよう、上書きではなく削除して作り直す",
            [
                new("トリガー", Sp, "公開項目設定"),
                new("写しの取得: 複数の項目の取得 (部署向け申請情報)", Sp, "対象の申請の指定があればその申請だけ", Math.Max(1, (int)Math.Ceiling(projections / 100.0))),
                new("Apply to each (写しごと)", Built, $"{projections} 件", projections),
                new("項目の削除", Sp, "版の履歴ごと消える", projections, 1),
                new("項目の作成 (公開してよい項目だけ)", Sp, "", projections, 1),
                new("継承を切る・部署と働き方支援に付与", Sp, "HTTP 要求 3 回", projections * 3, 1),
                Audit(),
            ],
            0.05,
            [$"写しが {E1Facts.ApplyToEachLow:N0} 件を超えると Apply to each の上限 (Low) に当たる。進行中のものだけを対象にする"],
            projections > E1Facts.ApplyToEachLow ? ["写しが多すぎる"] : []);

        return [apply, opening, present, answer, terms, contract, reach, stall, republish];
    }

    public static IReadOnlyList<(string Connector, Tier Tier)> ConnectorTiers(IEnumerable<FlowDesign> flows)
    {
        var map = new Dictionary<string, string>
        {
            [Sp] = "sp", [Outlook] = "outlook", [Users] = "users", [Apps] = "canvas", [Appr] = "approvals", [Od] = "onedrive", ["Microsoft Forms"] = "forms",
        };
        return flows.SelectMany(f => f.Connectors).Distinct()
            .Select(c => (c, map.TryGetValue(c, out var id) ? E1Facts.Get(id).Tier : Tier.Unverified)).ToList();
    }
}
