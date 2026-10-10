namespace PpQuest.Core.Content;

/// <summary>
/// ステージ 1〜10 の台本 (11〜16 の再雇用支援編は StageCatalog.Rehire.cs) (Power Platform・E1 編)。Scene はアニメーションの種類 (App 側の StageArt が描く)。
/// 台詞は 1 コマ 3 行 (全角 29 文字 × 3 行) に収まる長さ。
/// 事実は 2026-10-10 に調べた Microsoft の一次情報 (Learn・ライセンスのサービスプラン一覧) にもとづく。
/// {key} はこのゲームのシミュレーターで題材のデータを計算した値 (実テナントの実測ではない)。
/// </summary>
public static partial class StageCatalog
{
    public const string Pico = "ピコ";
    public const string Sp = "SharePoint";
    public const string Apps = "Power Apps";
    public const string Flow = "Power Automate";

    public static IReadOnlyList<Stage> All { get; } = [.. Build(), .. RehireStages()];

    /// <summary>再雇用支援編の最初のステージ (前の編をクリアしていなくても選べる)。</summary>
    public const int RehireFirst = 11;

    public static Stage Get(int no) => All.First(s => s.No == no);

    private static List<Stage> Build() =>
    [
        new Stage
        {
            No = 1, Title = "E1 の地図", MapName = "ライセンスの関所", Phase = Phase.License,
            Goal = "E1 で使える部品と、使えない部品の境目を知る",
            Beats =
            [
                new("e1_bag", Pico, "ようこそ。今回は Office 365 E1 だけで、本格的な業務アプリを作る。E1 には Power Apps for Office 365 と Power Automate for Office 365 が入っている。"),
                new("e1_std", Pico, "使えるのは標準コネクタ。SharePoint・Outlook・Teams・承認・Forms・Planner・Office 365 Users / Groups は標準だ。"),
                new("e1_ng", Pico, "使えないのはプレミアム。HTTP・SQL Server・Dataverse・Word のテンプレート・カスタムコネクタ・モデル駆動型アプリは別のライセンスが要る。"),
                new("e1_teams", Pico, "Dataverse for Teams は Teams の中でだけ動く。それに E1 (no Teams) には Teams 自体が入っていない。今回は SharePoint リストを使う。"),
                new("e1_limits", Flow, "私の上限も知っておいて。Office 365 の人は 1 人 24 時間 {ppr.official} 要求。今は移行期間で 1 フロー {ppr.transition} を当てている。"),
                new("e1_check", Pico, "これから作る「社内依頼ポータル」の部品 {parts.count} 種類を判定すると {parts.ok}。E1 だけで動く構成だ。"),
            ],
            Quiz =
            [
                new("E1 で使えるコネクタは？", ["SharePoint", "SQL Server", "HTTP"], 0, "SQL Server と HTTP はプレミアム。SharePoint は標準。"),
                new("Dataverse for Teams で作ったアプリは E1 だけでどこで動く？", ["Teams の中だけ", "どこでも", "動かない"], 0, "Teams の外のブラウザーで動かすには別のライセンスが要る。"),
                new("Office 365 ライセンスの人の要求の上限 (24 時間・公式) は？", ["6,000", "40,000", "無制限"], 0, "Power Apps / Automate Premium は 40,000。"),
            ],
            Terms =
            [
                new("Office 365 E1", "Web 版の Office・Exchange・SharePoint などが入ったライセンス。Power Apps / Power Automate の基本の権利を含む。", 1),
                new("標準コネクタ", "Office 365 のライセンスで使えるコネクタ。SharePoint・Outlook・Teams など。", 1),
                new("プレミアムコネクタ", "Power Apps / Power Automate の有料ライセンスが要るコネクタ。HTTP・SQL Server・Dataverse など。", 1),
                new("Dataverse for Teams", "Teams の中で使えるデータベース。Office 365 のライセンスでは Teams の中でだけ動く。", 1),
                new("Power Platform 要求", "コネクタの呼び出しやフローのアクションの回数。24 時間ごとに上限がある。", 1),
            ],
        },
        new Stage
        {
            No = 2, Title = "リストの設計", MapName = "リストの倉庫", Phase = Phase.Data,
            Goal = "SharePoint リストを、委任と権限に強い形で作る",
            Beats =
            [
                new("sp_lists", Sp, "私は SharePoint リスト。今回は {lists.count} つ作る。主役の「依頼」は {req.count} 件。「作業記録」が {log.count} 件、ほかは部署・権限・監査ログ・設定だ。"),
                new("sp_cols", Sp, "列の種類は Power Apps では型になる。数値・日付・テキスト・真偽はそのまま、選択肢・参照・ユーザーは「複合型」で、.Value などで中身を取る。"),
                new("sp_lookup", Sp, "依頼は参照列で部署マスタに、作業記録は参照列で依頼につながる。参照やユーザーの列は、1 回の問い合わせで 12 個までが目安だ。"),
                new("sp_index", Sp, "絞り込みに使う列 (状態・期限・登録日時・メール) にはインデックスを付ける。1 つのビューが 5,000 件を超えると、しきい値に当たる。"),
                new("sp_limits", Sp, "1 リストは 3,000 万件まで。添付ファイルは 1 つ 250MB まで。行ごとの固有の権限は 50,000 まで、推奨は 5,000 まで。"),
            ],
            Quiz =
            [
                new("選択肢の列を Power Apps で比べるときに付けるのは？", [".Value", ".Id", ".Email"], 0, "選択肢は複合型。状態.Value = \"受付\" のように比べる。"),
                new("リストのビューのしきい値は？", ["5,000 件", "500 件", "3,000 万件"], 0, "3,000 万件はリストに入れられる上限。"),
                new("行ごとの固有の権限の推奨の上限は？", ["5,000", "50", "無制限"], 0, "サポートは 50,000 まで、推奨は 5,000 まで。"),
            ],
            Terms =
            [
                new("SharePoint リスト", "行と列で情報を持つ SharePoint の入れ物。Microsoft Lists からも同じものが見える。", 2),
                new("参照列", "ほかのリストの行を指す列。Power Apps では .Id と .Value を持つ。", 2),
                new("インデックス列", "絞り込みを速くし、5,000 件のしきい値を避けるために付ける。", 2),
                new("リストビューのしきい値", "1 つのビューで扱える件数の目安 (約 5,000 件)。超えると操作が止められる。", 2),
                new("内部名", "列の英数字の名前。表示名を日本語にしても変わらない。", 2),
            ],
        },
        new Stage
        {
            No = 3, Title = "アプリの骨組み", MapName = "数式の工房", Phase = Phase.App,
            Goal = "名前付き数式と利用者定義関数で、アプリの土台を組む",
            Beats =
            [
                new("ap_formulas", Apps, "私は Power Apps。土台は App.Formulas の名前付き数式だ。CurrentRole = … と書けば、どこからでも使えて、値はいつも最新になる。"),
                new("ap_udf", Apps, "引数のある式は利用者定義関数にする。StatusColor(状態) で色、DueLabel(期限) で「あと何日」。同じ式を何十か所にも書かずに済む。"),
                new("ap_start", Apps, "最初の画面は StartScreen で決める。管理者なら管理画面から。OnStart は他と同時に動くので、変数の準備を頼りすぎない。"),
                new("ap_screens", Pico, "画面は 4 つ。ホーム (一覧)・編集・集計・管理。キットの式は {formulas.count} 本で、{formulas.ok} 本が構文と委任の確認を通った。"),
                new("ap_rowlimit", Apps, "設定の「データ行の制限」は既定 500、最大 2,000。委任されない式は、この件数しか手元に持ってこない。"),
            ],
            Quiz =
            [
                new("どこからでも使えて値が自動で最新になるのは？", ["名前付き数式", "OnStart の Set", "コレクション"], 0, "Set の変数は誰かが書き換えるまで古いまま。"),
                new("最初の画面を決めるのは？", ["App.StartScreen", "OnStart の Navigate", "Screen.OnHidden"], 0, "OnStart での Navigate は廃止扱い。"),
                new("データ行の制限の最大は？", ["2,000", "500", "5,000"], 0, "既定 500、最大 2,000。"),
            ],
            Terms =
            [
                new("名前付き数式", "App.Formulas に「名前 = 式」で書く。値は常に最新で、書き換えられない。", 3),
                new("利用者定義関数", "引数を持つ名前付き数式。StatusColor(s: Text): Color = … のように型を書く。", 3),
                new("StartScreen", "アプリを開いたときの最初の画面を決めるプロパティ。", 3),
                new("データ行の制限", "委任されない式で手元に持ってくる最大件数。既定 500、最大 2,000。", 3),
            ],
        },
        new Stage
        {
            No = 4, Title = "1 画面に 4 つのリスト", MapName = "一覧の広場", Phase = Phase.App,
            Goal = "依頼・作業記録・部署・権限を 1 画面でつなげて見せる",
            Beats =
            [
                new("ml_layout", Pico, "ホーム画面には 4 つのリストを並べる。左に依頼の一覧、右に選んだ依頼の作業記録、上に部署、隅に自分の役割。"),
                new("ml_parent", Apps, "親を選ぶと子が絞られる。Filter(作業記録, 対象依頼.Id = galRequests.Selected.ID)。シミュレーターでは {child.count} 件が出た。"),
                new("ml_switch", Apps, "依頼の一覧は役割で中身を変える。名前付き数式 VisibleRequests = Switch(CurrentRole, …)。どの枝も委任できる形にしてある。"),
                new("ml_search", Apps, "検索ボックスは Search でなく StartsWith(件名, 検索語)。SharePoint では Search が委任されないからだ。"),
                new("ml_kpi", Pico, "件数のカードは CountRows で数えたくなる。でも集計は委任されない。そこで件数はフローに数えてもらう (ステージ 9)。"),
            ],
            Quiz =
            [
                new("選んだ依頼の作業記録だけを出す式の要は？", ["対象依頼.Id = galRequests.Selected.ID", "Search(作業記録, …)", "AddColumns(作業記録, …)"], 0, "参照列の .Id を = で比べると委任される。"),
                new("SharePoint で件名を検索するなら？", ["StartsWith", "Search", "in"], 0, "Search と in は SharePoint では委任されない。"),
                new("役割で一覧を変える名前付き数式に使った関数は？", ["Switch", "ForAll", "Collect"], 0, "Switch の各枝を委任できる Filter にする。"),
            ],
            Terms =
            [
                new("ギャラリー", "表の行を並べて見せるコントロール。Items に表を渡す。", 4),
                new("Selected", "ギャラリーで選ばれている行。子の一覧の絞り込みに使う。", 4),
                new("Switch", "値に応じて別の式を選ぶ関数。", 4),
                new("StartsWith", "前方一致。SharePoint のテキスト列で委任できる。", 4),
            ],
        },
        new Stage
        {
            No = 5, Title = "委任の壁", MapName = "委任の峠", Phase = Phase.App,
            Goal = "2,000 件を超えても正しく動く式を書く",
            Beats =
            [
                new("dg_what", Pico, "委任とは、絞り込みや並べ替えを SharePoint 側にやってもらうこと。委任されない式は、先頭の 500 件 (最大 2,000) だけで計算する。"),
                new("dg_table", Apps, "SharePoint で委任できるのは Filter・LookUp・Sort。比較は、数値と日付なら全部、テキストと真偽は = だけ。And と Or は委任される。"),
                new("dg_search", Pico, "シミュレーターで Search(依頼, \"VPN\", \"件名\") を試すと {search.got} 件。でも本当は {search.true} 件あった。先頭の 500 件しか見ていないからだ。"),
                new("dg_count", Pico, "完了の件数を CountRows で数えると {count.got} 件。上限を 2,000 にしても {count.got2000} 件。本当は {count.true} 件ある。"),
                new("dg_not", Apps, "言い換えで委任できる式も多い。!機密 → 機密 = false、in → = を Or で並べる、IsBlank(列) → 列 = Blank()。"),
                new("dg_id", Apps, "落とし穴が 2 つ。ID 列は = でしか委任されない。ユーザー列は Email と DisplayName だけ。部署で絞るなら参照列を持つ。"),
            ],
            Quiz =
            [
                new("SharePoint でテキスト列に委任できる比較は？", ["= だけ", "< と >", "<> も"], 0, "テキストは = と StartsWith。"),
                new("Filter(依頼, !機密) を委任できる形にすると？", ["Filter(依頼, 機密 = false)", "Filter(依頼, Not(機密))", "Search(依頼, …)"], 0, "Not は委任されない。"),
                new("ユーザー列で委任できる項目は？", ["Email と DisplayName", "Department", "JobTitle"], 0, "Learn の表の注 2。"),
            ],
            Terms =
            [
                new("委任", "絞り込みや並べ替えをデータソース側で行うこと。全件から正しく探せる。", 5),
                new("委任の警告", "委任されない式に付く黄色の三角と青い波線。", 5),
                new("CountRows", "行数を数える関数。SharePoint では委任されない。", 5),
                new("Blank()", "空の値。列 = Blank() は SharePoint に委任できる。", 5),
                new("Search", "全文の部分一致。SharePoint では委任されない。", 5),
            ],
        },
        new Stage
        {
            No = 6, Title = "デザイン", MapName = "色の画廊", Phase = Phase.App,
            Goal = "テーマ・コンポーネント・レイアウトを自分で作り込む",
            Beats =
            [
                new("ds_theme", Pico, "色は直書きしない。設定リストの「主色」を名前付き数式 ThemePrimary で読み、全部のコントロールがそれを見る。色の変更はリストを 1 行直すだけ。"),
                new("ds_comp", Apps, "ヘッダーとサイドメニューはコンポーネントにする。全画面で同じ部品を使い回し、直すのは 1 か所。複数のアプリで使うならコンポーネントライブラリへ。"),
                new("ds_layout", Apps, "コンテナー (横・縦) で並べると、画面の大きさが変わっても崩れない。PC でもスマートフォンでも 1 つのアプリで済む。"),
                new("ds_modern", Apps, "モダンコントロールは Fluent 2 にもとづく新しい部品で、一部が一般提供になった。テーマでまとめて見た目を変えられる。"),
                new("ds_a11y", Pico, "色だけに頼らない。状態は色と文字の両方で出す。ボタンには AccessibleLabel、文字と背景の濃さの差にも気を配る。"),
            ],
            Quiz =
            [
                new("全画面で使い回すヘッダーは何にする？", ["コンポーネント", "コレクション", "フロー"], 0, "直すのが 1 か所で済む。"),
                new("画面の大きさが変わっても崩れにくい並べ方は？", ["コンテナー", "座標の直書き", "画像 1 枚"], 0, "横・縦コンテナーで並べる。"),
                new("色を一括で変えやすくするには？", ["名前付き数式でテーマを持つ", "全部に RGBA を直書き", "画像にする"], 0, "設定リスト + 名前付き数式。"),
            ],
            Terms =
            [
                new("コンポーネント", "画面の部品をまとめて再利用する仕組み。", 6),
                new("コンポーネントライブラリ", "複数のアプリでコンポーネントを共有する入れ物。", 6),
                new("コンテナー", "中の部品を横や縦に並べるコントロール。レスポンシブな画面を作る。", 6),
                new("モダンコントロール", "Fluent 2 にもとづく新しいコントロール。一部が一般提供。", 6),
                new("AccessibleLabel", "画面読み上げソフトに読ませる名前。", 6),
            ],
        },
        new Stage
        {
            No = 7, Title = "書き込みとエラー", MapName = "保存の泉", Phase = Phase.App,
            Goal = "複雑な列への保存と、失敗したときの扱いを作る",
            Beats =
            [
                new("wr_patch", Apps, "Patch で複合型の列に書くときは形に注意。選択肢は Value を持つレコード、参照は Id と Value、ユーザーは Claims とメールを入れたレコードで渡す。"),
                new("wr_form", Apps, "入力画面は編集フォームが楽だ。SubmitForm で保存し、OnSuccess で戻り、OnFailure で理由を出す。列に合わせて入力欄も自動で作られる。"),
                new("wr_error", Apps, "失敗は IfError で受けて Notify で知らせる。App.OnError に書けば、アプリ全体のエラーをまとめて記録できる。"),
                new("wr_bulk", Apps, "まとめて更新は ForAll と Patch。ただし対象を集める Filter は委任できる形に。件数が多いなら、フローに任せる方が安全だ。"),
                new("wr_customform", Sp, "リストの「統合 > Power Apps」からは、リスト自体の入力フォームも Power Apps で作り直せる。リストを開いた人にも同じ見た目を出せる。"),
            ],
            Quiz =
            [
                new("選択肢の列に Patch で書く形は？", ["{Value: \"受付\"}", "\"受付\"", "{Id: 1}"], 0, "選択肢はレコードで渡す。"),
                new("Patch の失敗を受けて知らせるのは？", ["IfError と Notify", "Navigate", "Reset"], 0, "App.OnError で全体を記録することもできる。"),
                new("フォームの保存が成功したときに動くのは？", ["OnSuccess", "OnFailure", "OnReset"], 0, "失敗は OnFailure。"),
            ],
            Terms =
            [
                new("Patch", "データソースの行を作る・直す関数。", 7),
                new("SubmitForm", "編集フォームの内容を保存する関数。", 7),
                new("IfError", "エラーなら別の式を実行する関数。", 7),
                new("App.OnError", "アプリのどこかでエラーが起きたときに動く式。", 7),
                new("ForAll", "表の各行で式を繰り返す関数。", 7),
            ],
        },
        new Stage
        {
            No = 8, Title = "役割と権限", MapName = "鍵の砦", Phase = Phase.Security,
            Goal = "ログインした人で表示を変え、権限は SharePoint で守る",
            Beats =
            [
                new("rl_role", Apps, "役割は権限リストを User().Email で引いて決める。CurrentRole = LookUp(権限, メール = CurrentUserEmail).役割.Value。メール列のインデックスが効く。"),
                new("rl_ui", Apps, "Visible で出す・出さない、DisplayMode で編集・閲覧を切り替える。一般の人には金額の列を出さず、承認ボタンは承認者だけに出す。"),
                new("rl_preview", Pico, "シミュレーターで 4 つの役割で開くと、管理者の一覧は {role.admin} 件、一般の {role.general.name} さんは自分の依頼の {role.general} 件だけが見えた。"),
                new("rl_hole", Pico, "でも、これは見せ方だけ。リストを直接開けば、一般の人も {sp.all} 件を全部読める。本当の権限は SharePoint の権限で決まる。"),
                new("rl_item", Sp, "機密の {secret.count} 件だけ継承を切り、関係者にだけ権限を付ける。全部の行に付けると {sp.all} 件で、推奨の 5,000 を超えてしまう。"),
                new("rl_groups", Apps, "役割を Microsoft Entra のグループで決める手もある。Office 365 Groups コネクタ (標準) でメンバーを調べる。ただし 1 分 100 回までだ。"),
            ],
            Quiz =
            [
                new("Visible で隠した列は、リストを直接開くと？", ["読めてしまう", "読めない", "削除される"], 0, "表示の切替はセキュリティではない。"),
                new("機密の行だけ権限を絞る理由は？", ["固有の権限の推奨が 5,000 まで", "速く見せるため", "E1 の決まり"], 0, "全行に付けると推奨を超える。"),
                new("編集・閲覧を切り替えるプロパティは？", ["DisplayMode", "Visible", "Fill"], 0, "DisplayMode.Edit / View。"),
            ],
            Terms =
            [
                new("User()", "ログインしている人の情報 (Email・FullName) を返す関数。", 8),
                new("Visible / DisplayMode", "コントロールを出すか、編集できるかを決めるプロパティ。", 8),
                new("権限の継承", "サイト → リスト → 行と権限を受け継ぐ仕組み。切ると行ごとに設定できる。", 8),
                new("Office 365 Groups コネクタ", "グループのメンバーを調べられる標準コネクタ。", 8),
            ],
        },
        new Stage
        {
            No = 9, Title = "フローの町", MapName = "自動化の町", Phase = Phase.Flow,
            Goal = "承認・通知・集計・権限設定のフローを、上限を意識して作る",
            Beats =
            [
                new("fl_trigger", Flow, "私は Power Automate。承認のフローは「アイテムが作成または変更されたとき」で動く。トリガー条件で「承認待ち」の時だけにして、無限ループを防ぐ。"),
                new("fl_approval", Flow, "「開始して承認を待機」で部長に聞く。待てるのは 1 回の実行の上限の 30 日まで。結果をリストに書き戻し、Teams とメールで知らせる。"),
                new("fl_odata", Flow, "毎朝のリマインドは、SharePoint の取得で OData のフィルターを使い、サーバー側で絞る。担当者 {remind.owners} 人に 1 通ずつまとめて送る。"),
                new("fl_paging", Flow, "件数の集計は Power Apps から呼ぶ。でも Microsoft 365 プランはページングが 5,000 件まで。完了は {done.count} 件あるので、区切って数える。"),
                new("fl_ppr", Pico, "シミュレーターで 5 本のフローの 1 日分を数えると約 {ppr.day} 要求。公式の上限 {ppr.official} の内側に収まっている。"),
                new("fl_perm", Flow, "機密の行は「SharePoint に HTTP 要求を送信」で継承を切り、「アクセス権の付与」で関係者に権限を付ける。これは SharePoint コネクタの標準の操作だ。"),
            ],
            Quiz =
            [
                new("更新でフローがまた動く無限ループを防ぐのは？", ["トリガー条件", "並列処理", "変数"], 0, "条件に合う時だけトリガーを発火させる。"),
                new("Microsoft 365 プランの Apply to each の上限は？", ["5,000 件", "100,000 件", "500 件"], 0, "Low の性能プロファイル。ほかは 100,000。"),
                new("「SharePoint に HTTP 要求を送信」は？", ["標準 (SharePoint コネクタ)", "プレミアム", "E1 では使えない"], 0, "一般の HTTP コネクタはプレミアム。"),
            ],
            Terms =
            [
                new("トリガー条件", "トリガーを発火させる条件の式。無限ループや無駄な実行を防ぐ。", 9),
                new("開始して承認を待機", "承認を依頼し、結果が出るまで待つアクション。", 9),
                new("OData フィルター", "SharePoint から取るときにサーバー側で絞る条件。", 9),
                new("ページング", "多くの行を何回かに分けて取る設定。Low は 5,000 件まで。", 9),
                new("性能プロファイル", "フローの上限の区分。Microsoft 365 プランは Low。", 9),
            ],
        },
        new Stage
        {
            No = 10, Title = "連携と運用", MapName = "運用の港", Phase = Phase.Ops,
            Goal = "Forms・Teams・Planner とつなぎ、止まらない運用にする",
            Beats =
            [
                new("op_forms", Flow, "Forms の回答をきっかけに依頼リストへ登録し、Planner にタスク、Teams に投稿。Forms のコネクタはフロー側でだけ使える。"),
                new("op_teams", Pico, "Teams のあるライセンスなら、アプリを Teams のタブに置ける。承認や通知はアダプティブカードで届く。"),
                new("op_share", Pico, "共有の落とし穴。アプリを共有しても、SharePoint のリストの権限が無ければ中身は見えない。両方そろえて渡す。"),
                new("op_owner", Flow, "フローの所有者が退職すると止まる。運用のアカウントか共同所有者を付ける。90 日動かないフローは止められることもある。"),
                new("op_kit", Pico, "このゲームの工房から「構築キット」を書き出せる。リストを作る PowerShell・数式・フロー設計・手順書だ。実テナントでは未検証なので、まず検証用で試そう。"),
                new("op_end", Pico, "ライセンス → リスト → 数式 → 4 つのリスト → 委任 → デザイン → 保存 → 権限 → フロー → 運用。全行程クリアだ！"),
            ],
            Quiz =
            [
                new("アプリを共有したのに中身が見えないときに確かめるのは？", ["SharePoint のリストの権限", "画面の色", "データ行の制限"], 0, "アプリの共有とデータの権限は別。"),
                new("Forms のコネクタが使えるのは？", ["Power Automate", "Power Apps", "どちらも不可"], 0, "Power Apps からは使えない。"),
                new("フローが止まらないようにする工夫は？", ["共同所有者を付ける", "名前を短くする", "色を変える"], 0, "所有者が退職すると止まる。"),
            ],
            Terms =
            [
                new("Microsoft Forms", "アンケートや申込みのフォーム。回答をきっかけにフローを動かせる。", 10),
                new("Planner", "チームのタスク管理。フローからタスクを作れる。", 10),
                new("アダプティブカード", "Teams などに出す、ボタン付きのカード。", 10),
                new("共同所有者", "フローを一緒に管理する人。所有者がいなくなっても続けられる。", 10),
                new("構築キット", "このゲームが書き出す、リスト作成のスクリプト・数式・フロー設計・手順書。", 10),
            ],
        },
    ];
}
