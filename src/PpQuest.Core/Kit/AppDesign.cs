namespace PpQuest.Core.Kit;

/// <summary>コントロールの 1 つのプロパティに書く式。</summary>
public sealed record ControlFormula(string Screen, string Control, string Type, string Property, string Formula, string Why);

/// <summary>
/// 題材「社内依頼ポータル」のキャンバスアプリの設計 (名前付き数式・利用者定義関数・各画面の式)。
/// すべて標準コネクタ (SharePoint・Office 365 Users・Office 365 Groups) とフローの呼び出しだけで、E1 の範囲で動く想定。
/// 式はこのアプリの Power Fx 模型で構文を確かめているが、実際のテナントで動かしてはいない。
/// </summary>
public static class AppDesign
{
    public const string AppFormulas = """
        // ===== テーマ (設定リストから読む。無ければ既定の色) =====
        ThemePrimary = ColorValue(Coalesce(LookUp(設定, キー = "主色").値, "#0F6CBD"));
        ThemeAccent = ColorValue(Coalesce(LookUp(設定, キー = "強調色").値, "#C239B3"));
        ThemeBg = ColorValue(Coalesce(LookUp(設定, キー = "背景色").値, "#F5F5F5"));
        AppTitle = Coalesce(LookUp(設定, キー = "アプリ名").値, "社内依頼ポータル");

        // ===== ログインした人と役割 (権限リストのメール列はインデックス付き) =====
        CurrentUserEmail = Lower(User().Email);
        CurrentRole = Coalesce(LookUp(権限, メール = CurrentUserEmail).役割.Value, "一般");
        CurrentDept = LookUp(権限, メール = CurrentUserEmail).部署.Value;
        IsApprover = CurrentRole = "承認者" || CurrentRole = "管理者";
        IsAdmin = CurrentRole = "管理者";

        // ===== 一覧 (どれも SharePoint に委任できる形。直近 30 日に絞る) =====
        Since = DateAdd(Today(), -30);
        VisibleRequests = Switch(CurrentRole,
            "管理者", Filter(依頼, 登録日時 >= Since),
            "承認者", Filter(依頼, 部署.Value = CurrentDept, 登録日時 >= Since),
            "担当者", Filter(依頼, 担当者.Email = CurrentUserEmail, 登録日時 >= Since),
            Filter(依頼, 依頼者.Email = CurrentUserEmail, 登録日時 >= Since));

        // ===== 利用者定義関数 =====
        StatusColor(s: Text): Color = Switch(s, "受付", ColorValue("#0F6CBD"), "対応中", ColorValue("#CA5010"), "承認待ち", ColorValue("#8764B8"), "完了", ColorValue("#107C10"), ColorValue("#A4262C"));
        DueLabel(d: Date): Text = If(IsBlank(d), "", d < Today(), "期限切れ", DateDiff(Today(), d) & " 日後");
        CanEdit(r: Text): Boolean = IsAdmin || r = CurrentUserEmail;
        """;

    public static readonly IReadOnlyList<ControlFormula> Controls =
    [
        // ---- アプリ
        new("App", "App", "App", "StartScreen", "If(IsAdmin, scrAdmin, scrHome)", "役割で最初の画面を変える (OnStart の Navigate は使わない)"),
        new("App", "App", "App", "OnError", "Trace(\"error: \" & FirstError.Message); Error(FirstError)", "エラーを記録してから既定の帯を出す"),

        // ---- ホーム画面 (1 画面に 4 つのリスト)
        new("scrHome", "conHeader", "コンテナー (横)", "Fill", "ThemePrimary", "色は名前付き数式から (直書きしない)"),
        new("scrHome", "lblTitle", "テキストラベル", "Text", "AppTitle & \"  \" & User().FullName & \" (\" & CurrentRole & \")\"", "誰としてログインしているかを見せる"),
        new("scrHome", "cmpNav", "コンポーネント (サイドメニュー)", "Items", "Table({名前: \"依頼\", 画面: \"scrHome\"}, {名前: \"集計\", 画面: \"scrReport\"}, {名前: \"管理\", 画面: \"scrAdmin\"})", "共通の部品はコンポーネントにして全画面で使い回す"),
        new("scrHome", "txtSearch", "テキスト入力", "Default", "\"\"", "検索語"),
        new("scrHome", "galRequests", "ギャラリー (縦)", "Items", "If(IsBlank(txtSearch.Text), VisibleRequests, Filter(VisibleRequests, StartsWith(件名, txtSearch.Text)))", "リスト 1: 依頼。Search ではなく StartsWith (委任のため)"),
        new("scrHome", "recStatus", "四角形 (ギャラリー内)", "Fill", "StatusColor(ThisItem.状態.Value)", "状態の色を関数に"),
        new("scrHome", "lblDue", "テキストラベル (ギャラリー内)", "Text", "DueLabel(ThisItem.期限)", "期限の表示を関数に"),
        new("scrHome", "lblAmount", "テキストラベル (ギャラリー内)", "Visible", "CurrentRole <> \"一般\"", "役割で列を隠す (見せ方だけ。権限ではない)"),
        new("scrHome", "icoSecret", "アイコン (ギャラリー内)", "Visible", "ThisItem.機密 && IsApprover", "機密の印"),
        new("scrHome", "galLogs", "ギャラリー (縦)", "Items", "Filter(作業記録, 対象依頼.Id = galRequests.Selected.ID)", "リスト 2: 作業記録。選んだ依頼で子を絞る"),
        new("scrHome", "galDept", "ギャラリー (横)", "Items", "Sort(部署マスタ, 部署名, SortOrder.Ascending)", "リスト 3: 部署マスタ"),
        new("scrHome", "lblMyRole", "テキストラベル", "Text", "\"役割: \" & CurrentRole & \" / 部署: \" & CurrentDept", "リスト 4: 権限 (名前付き数式経由)"),
        new("scrHome", "btnApprove", "ボタン", "Visible", "IsApprover && galRequests.Selected.状態.Value = \"承認待ち\"", "承認者にだけ、承認待ちの時だけ出す"),
        new("scrHome", "btnApprove", "ボタン", "OnSelect",
            "IfError(Patch(依頼, galRequests.Selected, {状態: {Value: \"対応中\"}}), Notify(\"更新できませんでした: \" & FirstError.Message, NotificationType.Error), Notify(\"承認しました\", NotificationType.Success))",
            "Patch の失敗を IfError で受ける"),
        new("scrHome", "btnNew", "ボタン", "OnSelect", "NewForm(frmRequest); Navigate(scrEdit, ScreenTransition.Cover)", "新規作成画面へ"),
        new("scrHome", "btnCount", "ボタン", "OnSelect", "Set(varDone, 完了件数の集計.Run(\"完了\").count)", "委任できない件数はフローで数える"),

        // ---- 編集画面
        new("scrEdit", "frmRequest", "編集フォーム", "DataSource", "依頼", "フォームは SharePoint の列に合わせて自動で入力欄を作る"),
        new("scrEdit", "frmRequest", "編集フォーム", "Item", "galRequests.Selected", "選んだ行"),
        new("scrEdit", "dcAssignee", "データカード (担当者)", "DisplayMode", "If(IsApprover, DisplayMode.Edit, DisplayMode.View)", "役割で編集できる項目を変える"),
        new("scrEdit", "dcAmount", "データカード (金額)", "Visible", "CurrentRole <> \"一般\"", "一般の人には金額欄を出さない"),
        new("scrEdit", "btnSave", "ボタン", "OnSelect", "SubmitForm(frmRequest)", "保存"),
        new("scrEdit", "frmRequest", "編集フォーム", "OnSuccess", "Notify(\"保存しました\", NotificationType.Success); Back()", "成功したら戻る"),
        new("scrEdit", "frmRequest", "編集フォーム", "OnFailure", "Notify(\"保存できませんでした: \" & frmRequest.Error, NotificationType.Error)", "失敗の理由を見せる"),

        // ---- 一括処理 (管理者)
        new("scrAdmin", "btnCloseOld", "ボタン", "OnSelect",
            "ForAll(Filter(依頼, 状態.Value = \"対応中\", 期限 < DateAdd(Today(), -60)) As r, Patch(依頼, r, {状態: {Value: \"差戻し\"}}))",
            "条件に合う行をまとめて更新 (ForAll + Patch。件数が多いとき 2,000 件の上限に注意)"),
        new("scrAdmin", "galRoles", "ギャラリー (縦)", "Items", "Sort(権限, 氏名, SortOrder.Ascending)", "権限リストの管理"),
        new("scrAdmin", "lblGroup", "テキストラベル", "Text", "\"管理者グループの人数: \" & CountRows(Office365Groups.ListGroupMembers(\"<グループの ID>\").value)", "Entra のグループで役割を決める方法 (Office 365 Groups は標準コネクタ)"),

        // ---- 集計画面
        new("scrReport", "lblDone", "テキストラベル", "Text", "\"完了: \" & Text(varDone, \"#,##0\") & \" 件\"", "フローが返した件数"),
        new("scrReport", "galByKind", "ギャラリー", "Items", "ForAll([\"修理\", \"購入\", \"IT\", \"総務\"] As k, {種別: k.Value})", "種別ごとの行を作る (件数はフローで)"),
    ];

    /// <summary>このアプリの式で使う関数のうち、Power Fx の正式な関数・コネクタ呼び出し (構文確認のための一覧)。</summary>
    public static readonly IReadOnlySet<string> KnownFunctions = new HashSet<string>
    {
        "ColorValue", "Coalesce", "LookUp", "Lower", "User", "Filter", "DateAdd", "Today", "Switch", "If", "IsBlank", "DateDiff", "StartsWith",
        "Sort", "Table", "Trace", "Error", "IfError", "Patch", "Notify", "NewForm", "Navigate", "Set", "SubmitForm", "Back", "ForAll", "CountRows",
        "Text", "Office365Groups.ListGroupMembers", "完了件数の集計.Run",
    };
}
