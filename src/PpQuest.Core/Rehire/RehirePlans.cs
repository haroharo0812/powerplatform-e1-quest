using PpQuest.Core.Knowledge;
using PpQuest.Core.Sim;

namespace PpQuest.Core.Rehire;

/// <summary>構成案。推奨 (フル) → 標準 (働き方支援担当だけアプリ) → ミニマム (アプリなし・手作業あり)。</summary>
public enum PlanKind
{
    Full,
    Standard,
    Minimum,
}

/// <summary>手作業 1 つ。Minutes は 1 回あたりの目安 (仮定)、PerYear は年間の回数 (年の申請数から出す)。</summary>
public sealed record ManualTask(string Name, string Who, string How, double Minutes, double PerYear, string Risk, string Guard)
{
    public double HoursPerYear => Minutes * PerYear / 60.0;
}

/// <summary>要件 1 つを、その構成でどう満たすか。</summary>
public sealed record PlanRequirement(int No, Verdict Verdict, string How);

/// <summary>構成案 1 つ。</summary>
public sealed record Plan(
    PlanKind Kind,
    string Name,
    string Summary,
    IReadOnlyList<string> Screens,
    IReadOnlyList<FlowDesign> Flows,
    IReadOnlyList<string> Lists,
    IReadOnlyList<string> Libraries,
    IReadOnlyList<string> Forms,
    IReadOnlyList<string> Views,
    IReadOnlyList<ManualTask> Manual,
    IReadOnlyList<PlanRequirement> Requirements,
    IReadOnlyList<string> Risks,
    SecurityDesign Security)
{
    public double ManualHoursPerYear => Manual.Sum(m => m.HoursPerYear);
    public int FlowSteps => Flows.Sum(f => f.Steps.Count);
}

/// <summary>
/// 構成案の比べ方。見積が高くなりすぎて導入そのものが見送られないよう、作るものを減らし、その分を働き方支援担当の手作業で補う案も出す。
/// どの案でも変えないもの: 権限の守り方 (列単位の権限は無い → 写し・行の固有の権限・書き込みはフロー)。
/// 手作業は「権限を人が付ける」作業を入れない (付け忘れ・付け間違いがそのまま漏れになるため)。
/// 標準・ミニマムでは希望者と部署がリストを (写しの自部署の行を除いて) 読まないので、行ごとの権限は写しのリストだけになり、ほかはリスト単位の権限で足りる。
/// リストの形は 3 案で共通にしてあるので、ミニマムから始めて標準・推奨へ足していける (作り直しにならない)。
/// 手作業の分数は目安の仮定 (実測ではない)。年の回数は、題材の比率 (申請 1 件あたりの提示・条件・連絡の数) を年の申請数に掛けて出す。
/// </summary>
public static class RehirePlans
{
    public const string FormsSource = "https://learn.microsoft.com/en-us/connectors/microsoftforms/";

    public static string KindName(PlanKind k) => k switch
    {
        PlanKind.Full => "推奨 (フル)",
        PlanKind.Standard => "標準",
        _ => "ミニマム",
    };

    private const string Sp = "SharePoint", Outlook = "Office 365 Outlook", Forms = "Microsoft Forms", Appr = "Approvals", Built = "組み込み";

    /// <summary>年の申請数 n のときの、題材の比率から出した年の回数。</summary>
    public static (double Apps, double Openings, double Presents, double Offers, double Contracts, double Reaches) Volume(RehireWorld w, int appsPerYear)
    {
        var a = Math.Max(1, w.Applications.Count);
        double R(double x) => x / a * appsPerYear;
        return (appsPerYear, R(w.Openings.Count), R(w.Cases.Count), R(w.Cases.Sum(c => c.Terms.Count)), R(w.Cases.Count(c => c.State is RehireStates.Concluded or RehireStates.Contracted)),
            Math.Max(R(w.Contacts.Count), appsPerYear * 0.5));
    }

    /*================================================================ ミニマム・標準のフロー */

    private static FlowStep Mail(string to, int n = 1, int depth = 0) => new($"メールの送信: 共有メールボックスから ({to})", Outlook, "本文に機微を書かない", n, depth);

    private static FlowStep Audit() => new("監査ログに追加 (項目の作成)", Sp, "操作・前後の状態・操作者・日時");

    private static FlowStep Break(string list) => new($"継承を切る: SharePoint に HTTP 要求を送信 ({list})", Sp, "breakroleinheritance(copyRoleAssignments=false)");

    private static FlowStep Grant(string who) => new($"権限の付与: {who}", Sp, "roleassignments/addroleassignment");

    public static FlowDesign FormsApply(double perDay) => new("m_apply", "申請の受付 (Forms)", "自動化", "Microsoft Forms: 新しい応答が送信されるとき (組織内だけ・回答者の名前を記録するフォーム)",
        "Forms の申請を照合してリストに入れる。申請リストはリスト単位で働き方支援担当だけが読める (行ごとの権限は要らない)。希望者はリストを読めない (自分の内容は Forms の控えで確かめる)",
        [
            new("トリガー", Forms, "申請フォーム (規程パターンは選択式・社員番号は必須の数値)"),
            new("応答の詳細を取得する", Forms, "回答者のメール (Responders' Email) と回答"),
            new("社員照合: 複数の項目の取得", Sp, "Title eq '{社員番号}' and Mail eq '{回答者のメール}'"),
            new("条件: 照合が 1 件・6 桁・重複なし・規程パターンの範囲内", Built, "合わなければ「照合エラー」で入れて、働き方支援担当に知らせる (本人には「確認します」と送る)"),
            new("重複の確認: 複数の項目の取得 (再雇用申請)", Sp, "EmpNo eq '{社員番号}' and Status ne '取下げ'"),
            new("項目の作成 (再雇用申請)", Sp, "申請者 = 回答者、状態 = 受付 / 照合エラー。氏名・現所属・現職種・定年到達日は社員照合から入れる"),
            Audit(),
            Mail("本人: 受付 (控えは Forms から)"),
            Mail("働き方支援担当: 新しい申請"),
        ],
        perDay,
        ["Forms のフォームの所有者は働き方支援のグループにする (回答も人事の情報になる)", "Forms の回答はリストに入れたあと定期的に消す運用にする", "規程パターンは選択肢、社員番号は「数値」の制限つきの必須の質問。6 桁かどうかはフローで確かめる"],
        []);

    public static FlowDesign FormsOpening(double perDay) => new("m_opening", "募集の登録 (Forms)", "自動化", "Microsoft Forms: 新しい応答が送信されるとき (募集フォーム)",
        "部署の担当者が Forms で出した募集を、回答者の部署 (再雇用役割) で部署募集リストに入れる",
        [
            new("トリガー", Forms, "募集フォーム"),
            new("応答の詳細を取得する", Forms, "回答者のメールと回答"),
            new("役割を引く: 複数の項目の取得 (再雇用役割)", Sp, "Mail eq '{回答者のメール}'"),
            new("条件: 役割 = 受入部署", Built, "違えば働き方支援担当に知らせて終わる"),
            new("項目の作成 (部署募集)", Sp, "部署 = 役割リストの部署"),
            Audit(),
            Mail("働き方支援担当: 募集の登録"),
        ],
        perDay,
        ["部署募集リストは働き方支援担当だけが読む (部署は自分の Forms の控えで確かめる)"],
        []);

    public static FlowDesign SelectedPresent(double perDay, int deptPer) => new("m_present", "部署へ提示と回答", "インスタント (リストから)", "SharePoint: 選択したアイテムに対して (再雇用申請リストで行を選び「自動化」から実行。入力: 募集ID)",
        "公開してよい項目だけの写しを作って部署に権限を付け、部署の担当者に承認 (承認 / 否認) を依頼し、答えを調整台帳に書く",
        [
            new("トリガー: 選択したアイテムに対して", Sp, "入力: 募集ID (数値)。リストの「自動化」メニューに出るのは既定の環境のフローだけ"),
            new("呼び出した人の確認: 再雇用役割の取得", Sp, "トリガーの実行者 (User email) が働き方支援か。違えば終わる"),
            new("申請と募集の取得 (Get item)", Sp, "規程パターンが受入れ対象かを確かめる", 2),
            new("公開項目の取得 (公開項目設定)", Sp, ""),
            new("公開してよい項目だけの形を作る", Built, "氏名が非公開なら表示名は「候補者 #番号」"),
            new("項目の作成 (部署向け申請情報)", Sp, "版の履歴は取らない"),
            Break("部署向け申請情報"),
            Grant("提示先の部署のグループに閲覧 (版の表示なし)"),
            Grant("働き方支援グループに閲覧"),
            new("項目の作成 (調整台帳・働き方支援だけ)", Sp, "状態 = 部署回答待ち"),
            new("開始して承認を待機 (部署の担当者・承認 / 否認)", Appr, "詳細には公開してよい項目だけと写しへのリンク。否認はコメント (理由) を必須にする運用"),
            new("項目の更新 (調整台帳: 回答・回答者・日時・コメント)", Sp, ""),
            Audit(),
            Mail("働き方支援担当: 部署の回答"),
        ],
        perDay,
        ["部署はアプリを使わない。メールか承認センターで回答する", "承認の詳細はメールにも載るので、公開してよい項目だけを入れる"],
        []);

    public static FlowDesign SelectedTerms(double perDay) => new("m_terms", "条件の合意", "インスタント (リストから)", "SharePoint: 選択したアイテムに対して (調整台帳で行を選んで実行。入力: 週日数・時間・月額・期間・開始日)",
        "雇用条件の新しい版を作り、本人の合意 → 働き方支援担当の承認の 2 段で聞き、答えを合意履歴に残す",
        [
            new("トリガー: 選択したアイテムに対して", Sp, "入力: 条件"),
            new("呼び出した人の確認: 再雇用役割の取得", Sp, "働き方支援か"),
            new("前の版の「最新」を外す・新しい版を作る (雇用条件)", Sp, "前の版は消さない", 2),
            new("開始して承認を待機 (本人・合意 / 否認)", Appr, "詳細に条件。本人への依頼なので賃金を載せてよい"),
            new("合意履歴に追加 (本人の回答)", Sp, ""),
            new("条件: 合意?", Built, "否認なら調整台帳を「条件見直し」にして終わる"),
            new("開始して承認を待機 (働き方支援担当・承認 / 否認)", Appr, ""),
            new("合意履歴に追加 (支援担当の回答)", Sp, ""),
            new("調整台帳を「成約」または「条件見直し」に", Sp, ""),
            Audit(),
            Mail("本人・受入部署: 結果 (条件の中身は書かない)"),
        ],
        perDay,
        ["本人はアプリを使わない。承認の依頼 (メール・承認センター) で条件を見て答える", "雇用条件・合意履歴のリストは働き方支援担当だけが読む (本人の行の権限は付けない)"],
        []);

    /*================================================================ 構成案 */

    public static IReadOnlyList<Plan> All(RehireWorld w, int appsPerYear = 80)
    {
        var full = RehireFlows.Build(w);
        var days = 365.0;
        var v = Volume(w, appsPerYear);
        var deptPer = Math.Max(1, w.Users.Count(u => u.Role == RRole.Dept) / RehireSchema.Depts.Length);
        FlowDesign F(string id) => full.First(f => f.Id == id);
        var mApply = FormsApply(v.Apps / days);
        var mOpening = FormsOpening(v.Openings / days);
        var mPresent = SelectedPresent(v.Presents / days, deptPer);
        var mTerms = SelectedTerms(v.Offers / days);
        // 標準の契約書: PDF はフローで作るが、ライブラリは働き方支援だけ (本人の行の権限は付けない)。本人へは印刷して渡す
        var stdContract = F("contract") with
        {
            Name = "契約書の作成 (本人の権限なし)",
            Purpose = "HTML のひな形に差し込み、OneDrive で PDF に変換し、働き方支援担当だけが読める契約書ライブラリに保存する",
            Steps = F("contract").Steps.Where(s => !s.Name.Contains("本人に閲覧") && !s.Name.StartsWith("継承を切る", StringComparison.Ordinal) && !s.Name.Contains("グループ")).ToList(),
            Points = ["本人へは印刷して渡す (本人に権限を付けない分、権限の設定が減る)", .. F("contract").Points],
        };
        var allLists = RehireSchema.Lists.Select(l => l.Name).ToList();
        var allLibs = RehireSchema.Libraries.Select(l => l.Name).ToList();
        string[] hrScreens = ["scrHome", "scrBoard", "scrApplications", "scrMatching", "scrVisibility", "scrTerms", "scrContact", "scrHistory"];
        var reqFull = RehireEstimate.Requirements.Select(r => new PlanRequirement(r.No, r.Verdict, r.Note)).ToList();

        var full0 = new Plan(PlanKind.Full, KindName(PlanKind.Full),
            "希望者・受入部署・働き方支援担当の全員がアプリを使う。保存はすべてフロー。手作業は判断と確認だけ",
            RehireDesign.Screens.Select(s => s.Id).ToList(), full, allLists, allLibs, [], [],
            [
                new("マッチングの判断と提示", "働き方支援", "アプリの点数を見て提示ボタン", 5, v.Presents, "", ""),
                new("進捗の確認と働きかけ", "働き方支援", "進捗ボード → 働きかけの画面から送信", 5, v.Reaches, "", ""),
            ],
            reqFull, ["作るものが多い (見積が高くなる)", "画面が 13 あり、受入れテストの範囲が広い"], SecurityDesign.Recommended);

        var std = new Plan(PlanKind.Standard, KindName(PlanKind.Standard),
            "アプリは働き方支援担当だけ。希望者の申請と部署の募集は Forms、部署の回答と本人の合意は承認 (メール)。契約書・働きかけ・滞留の通知はフロー",
            hrScreens, [mApply, mOpening, mPresent, mTerms, stdContract, F("reach"), F("stall"), F("republish")],
            allLists, allLibs, ["再雇用の申請", "受入部署の募集"], [],
            [
                new("マッチングの判断と提示", "働き方支援", "アプリの点数を見て、リストの行から「部署へ提示と回答」を実行", 5, v.Presents, "", ""),
                new("進捗の確認と働きかけ", "働き方支援", "進捗ボード → 働きかけの画面から送信", 5, v.Reaches, "", ""),
                new("照合エラーの確認", "働き方支援", "照合エラーの申請を本人に確かめて直す", 10, v.Apps * 0.1, "番号の打ち間違いで止まる", "Forms の説明に社員番号の確かめ方を書く"),
            ],
            [
                new(1, Verdict.Alternative, "申請画面は Forms (規程パターンは選択・社員番号は必須)。本人のものかはフローが照合"),
                new(2, Verdict.Alternative, "募集は Forms。部署は回答者の部署で決まる"),
                new(3, Verdict.Alternative, "部署は承認の依頼と写しで見る。働き方支援担当はアプリで全部"),
                new(4, Verdict.Alternative, "公開項目設定はアプリで変える (推奨と同じ)"),
                new(5, Verdict.Ok, "アプリとリストで全部"),
                new(6, Verdict.Alternative, "希望者はリストを読めない。自分の申請は Forms の控え、条件は承認の依頼で見る (他人のものは一切見えない)"),
                new(7, Verdict.Ok, "進捗ボード (アプリ)"),
                new(8, Verdict.Ok, "マッチングの画面 (アプリ)"),
                new(9, Verdict.Alternative, "メールと承認センター。ホームの「対応待ち」は働き方支援担当だけ"),
                new(10, Verdict.Ok, "承認の 2 段と合意履歴 (推奨と同じ)"),
                new(11, Verdict.Alternative, "HTML → PDF はフロー (推奨と同じ)。ライブラリは働き方支援だけで、本人へは印刷して渡す"),
                new(12, Verdict.Ok, "働きかけの画面 (アプリ)"),
                new(13, Verdict.Ok, "進捗ボードと滞留の通知"),
            ],
            ["希望者・部署はアプリの画面で状況を見られない (メールで知る)", "Forms の回答も人事の情報なので、所有者と消す運用を決める"], SecurityDesign.FormsBased);

        var minLists = allLists.Where(l => l is not ("連絡履歴")).ToList();
        var min = new Plan(PlanKind.Minimum, KindName(PlanKind.Minimum),
            "アプリは作らない。申請・募集は Forms、権限と合意の記録が要るところだけフロー (5 本)。マッチング・状況の確認・働きかけ・契約書は働き方支援担当が手作業",
            [], [mApply, mOpening, mPresent, mTerms, F("republish")], minLists, ["契約書"], ["再雇用の申請", "受入部署の募集"],
            ["申請: 状態ごと (グループ化)", "申請: 未提示で 7 日以上", "調整台帳: 部署回答待ち (古い順)", "調整台帳: 本人回答待ち (古い順)", "部署募集: 募集中を規程パターンごと"],
            [
                new("マッチング (ビューで探す)", "働き方支援", "部署募集の「募集中を規程パターンごと」ビューで、申請の希望 (職種・勤務地・日数) に合う募集を探す", 15, v.Apps, "見落とし・人による差", "規程パターンが合わない募集はフローが提示を断る。2 人で確かめる"),
                new("部署へ提示 (フローを実行)", "働き方支援", "申請の行を選び「自動化 → 部署へ提示と回答」で募集ID を入れる", 2, v.Presents, "募集ID の入れ間違い", "フローが規程パターンと募集の状態を確かめて断る"),
                new("状況の確認", "働き方支援", "調整台帳のビュー (回答待ちの古い順) を毎週見る", 30, 52, "止まっている調整に気づくのが遅れる", "ビューを週 1 回見る日を決める"),
                new("働きかけ (メール)", "働き方支援", "共有メールボックスから本人・部署へメールを書いて送り、調整台帳のメモ欄に記録", 10, v.Reaches, "記録の書き忘れ", "送信済みフォルダーで後から確かめられる"),
                new("条件の提示 (フローを実行)", "働き方支援", "調整台帳の行を選び「自動化 → 条件の合意」で条件を入れる", 5, v.Offers, "条件の入れ間違い", "本人の合意の前に、支援担当の 2 人目が詳細を見る"),
                new("契約書の作成", "働き方支援", "Word の様式 (Word for the web) をコピーして手で入れ、PDF で保存し、契約書ライブラリ (働き方支援だけ) に置く。本人へは印刷して渡す", 30, v.Contracts, "転記の誤り", "合意履歴の版と突き合わせて 2 人で確かめる"),
                new("照合エラーの確認", "働き方支援", "照合エラーの申請を本人に確かめて直す", 10, v.Apps * 0.1, "番号の打ち間違いで止まる", "Forms の説明に社員番号の確かめ方を書く"),
            ],
            [
                new(1, Verdict.Alternative, "申請画面は Forms (規程パターンは選択・社員番号は必須)。本人のものかはフローが照合"),
                new(2, Verdict.Alternative, "募集は Forms。部署は回答者の部署で決まる"),
                new(3, Verdict.Alternative, "部署は承認の依頼と写しで見る。働き方支援担当はリストで全部"),
                new(4, Verdict.Alternative, "公開項目設定リストを働き方支援担当が直接直す (フローが写しを作り直す)"),
                new(5, Verdict.Ok, "リストで全部 (ビュー)"),
                new(6, Verdict.Alternative, "希望者はリストを読めない。自分の申請は Forms の控え、条件は承認の依頼で見る (他人のものは一切見えない)"),
                new(7, Verdict.Alternative, "調整台帳のビュー (状態ごと・回答待ちの古い順) で確かめる (手作業)"),
                new(8, Verdict.Alternative, "点数は出さない。ビューで探す (手作業)。規程パターンの確かめはフロー"),
                new(9, Verdict.Alternative, "フローが動く所 (申請・提示・回答・合意) はメールで知らせる。ほかは働き方支援担当がメール"),
                new(10, Verdict.Ok, "承認の 2 段と合意履歴 (推奨と同じ)"),
                new(11, Verdict.Alternative, "Word の様式から手で作って PDF に (手作業)。電子署名は E1 の範囲外"),
                new(12, Verdict.Alternative, "共有メールボックスから手でメール (手作業)"),
                new(13, Verdict.Alternative, "ビューで確かめる (手作業)。滞留の通知は作らない"),
            ],
            ["手作業の時間がかかる (下の見積)", "マッチングと契約書の作成が人に頼る (2 人で確かめる運用が要る)", "希望者・部署はアプリの画面で状況を見られない", "Forms の回答も人事の情報なので、所有者と消す運用を決める"],
            SecurityDesign.FormsBased);

        return [full0, std, min];
    }

    /// <summary>構成案ごとの「作るもの」の個数 (比べる表)。</summary>
    public static IReadOnlyList<(string Item, string Unit, int[] Counts)> Compare(RehireWorld w, int appsPerYear = 80)
    {
        var ps = All(w, appsPerYear);
        int[] C(Func<Plan, int> f) => ps.Select(f).ToArray();
        var formulas = RehireEstimate.Lint();
        int Formulas(Plan p) => p.Screens.Count == 0 ? 0 : formulas.Count(l => l.Where.StartsWith("App.", StringComparison.Ordinal) || RehireDesign.Controls.Any(c => p.Screens.Contains(c.Screen) && l.Where == $"{c.Control}.{c.Property}"));
        return
        [
            ("SharePoint リスト", "本", C(p => p.Lists.Count)),
            ("ライブラリ", "個", C(p => p.Libraries.Count)),
            ("リストのビュー (手作業用)", "個", C(p => p.Views.Count)),
            ("Microsoft Forms のフォーム", "個", C(p => p.Forms.Count)),
            ("Power Apps のアプリ", "本", C(p => p.Screens.Count > 0 ? 1 : 0)),
            ("画面", "画面", C(p => p.Screens.Count)),
            ("アプリの式", "本", C(Formulas)),
            ("クラウドフロー", "本", C(p => p.Flows.Count)),
            ("フローの手順の合計", "手順", C(p => p.FlowSteps)),
            ("行の固有の権限を付けるリスト", "リスト", C(p => p.Kind == PlanKind.Full ? RehireSecurity.UniqueScopes(w).Count : 1)),
            ("契約書の自動作成", "", C(p => p.Flows.Any(f => f.Id == "contract") ? 1 : 0)),
            ("テストの観点 (目安)", "件", C(p => TestCount(w, p))),
        ];
    }

    /// <summary>構成案のテストの観点の数 (権限は全部残す。画面・フローの分だけ減る)。</summary>
    public static int TestCount(RehireWorld w, Plan p)
    {
        var perms = (p.Lists.Count + p.Libraries.Count) * 3 * 2;
        var transitions = p.Kind == PlanKind.Full ? RehireWorld.Transitions.Count * 3 : 6 * 3;
        var inputs = 10;
        var leaks = 6;
        return perms + transitions + inputs + leaks + p.Manual.Count;
    }

    /// <summary>段階の進め方。リストの形が共通なので、ミニマム → 標準 → 推奨と足していける。</summary>
    public static readonly IReadOnlyList<(string Step, string Add)> Upgrade =
    [
        ("段階 1: ミニマム", "リスト・権限・Forms 2 つ・フロー 4 本。手作業で回しながら、項目と運用を固める"),
        ("段階 2: 標準へ", "働き方支援担当のアプリ (8 画面) と、契約書・働きかけ・滞留の通知・公開項目の再反映のフローを足す。リストはそのまま"),
        ("段階 3: 推奨へ", "希望者・受入部署の画面 (5 画面) を足し、Forms を Power Apps の申請画面・募集画面に置き換える。リストはそのまま"),
    ];
}
