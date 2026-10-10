using PpQuest.Core.Kit;

namespace PpQuest.Core.Rehire;

/// <summary>アプリの画面 1 つ。Lists / Flows はその画面が使うリストとフロー (網羅性の確認に使う)。</summary>
public sealed record RScreen(string Id, string Name, string For, string Purpose, IReadOnlyList<string> Lists, IReadOnlyList<string> Flows, string Size);

/// <summary>
/// 再雇用支援ポータル (キャンバスアプリ 1 本) の設計。役割で最初の画面と出す画面を変える。
/// アプリはリストを「読む」だけで、書き込み (Patch・SubmitForm) は使わない。保存はすべてフローを呼ぶ (フローが役割を確かめてから書く)。
/// 例外は働き方支援担当だけが投稿できる「公開項目設定」で、ここは Patch で直接書く (変更はフローが検知して写しを作り直す)。
/// 式はこのアプリの Power Fx 模型で構文と委任を確かめたもので、実際のテナントで動かしてはいない。
/// </summary>
public static class RehireDesign
{
    public const string AppName = "再雇用支援ポータル";

    public static readonly IReadOnlyList<RScreen> Screens =
    [
        new("scrHome", "ホーム (対応待ち)", "全員", "役割ごとのタイルと「あなたの対応待ち」", ["再雇用役割", "調整台帳", "雇用条件"], [], "S"),
        new("scrApply", "再雇用の申請", "希望者", "規程パターンを選び、社員番号 (必須) と希望を入れて申請する", ["規程パターン", "部署マスタ"], ["申請の受付"], "M"),
        new("scrMyStatus", "自分の申請と条件", "希望者", "自分の申請・状況・提示された雇用条件・契約書だけを見る", ["再雇用申請", "雇用条件", "合意履歴", "契約書"], [], "M"),
        new("scrOpening", "募集の登録", "受入部署", "自部署の募集 (職種・勤務地・受入れ可能な規程パターン・日数・スキル) を登録する", ["部署募集", "規程パターン", "部署マスタ"], ["募集の登録"], "M"),
        new("scrCandidates", "提示された候補と回答", "受入部署", "自部署に提示された候補 (公開項目だけ) を見て承認・否認する", ["部署向け申請情報", "調整台帳"], ["部署の回答"], "M"),
        new("scrBoard", "進捗ボード", "働き方支援", "申請ごとの調整状況・止まっている日数・次に動く人を一覧する", ["再雇用申請", "調整台帳"], ["滞留の通知"], "L"),
        new("scrApplications", "申請の一覧と詳細", "働き方支援", "全項目を見る。照合の結果・経過も見る", ["再雇用申請", "社員照合", "監査ログ"], [], "M"),
        new("scrMatching", "マッチング", "働き方支援", "申請と募集を突き合わせて点数を出し、部署へ提示する", ["再雇用申請", "部署募集", "調整台帳"], ["部署へ提示"], "L"),
        new("scrVisibility", "公開項目の設定", "働き方支援", "項目ごと・申請ごとに部署へ出すかを決める (機微は理由が必須)", ["公開項目設定"], ["公開項目の再反映"], "M"),
        new("scrTerms", "雇用条件と合意", "働き方支援", "雇用条件の版を作って提示し、本人の合意と支援担当の承認の履歴を見る", ["雇用条件", "合意履歴", "調整台帳"], ["条件の提示と合意", "契約書の作成"], "L"),
        new("scrContact", "働きかけ", "働き方支援", "本人または受入部署へ連絡 (回答のお願い・面談の調整など) を送り、履歴を残す", ["連絡履歴", "調整台帳"], ["働きかけの送信"], "M"),
        new("scrHistory", "経過の記録", "働き方支援", "状態の遷移・権限の付与・公開項目の変更の記録", ["監査ログ", "合意履歴", "連絡履歴"], [], "S"),
        new("scrMaster", "規程パターン・役割の管理", "働き方支援", "規程パターンの有効・無効、受入部署の担当者の登録 (変更はフロー経由)", ["規程パターン", "再雇用役割"], [], "S"),
    ];

    public const string AppFormulas = """
        // ===== ログインした人と役割 (再雇用役割リストに載っていない人は希望者) =====
        CurrentUserEmail = Lower(User().Email);
        MyRole = Coalesce(LookUp(再雇用役割, メール = CurrentUserEmail).役割.Value, "希望者");
        MyDept = LookUp(再雇用役割, メール = CurrentUserEmail).部署.Value;
        IsHr = MyRole = "働き方支援";
        IsDept = MyRole = "受入部署";
        IsApplicant = MyRole = "希望者";

        // ===== 一覧 (どれも委任できる形。SharePoint の権限で、そもそも読める行しか返らない) =====
        ActivePatterns = Sort(Filter(規程パターン, 有効 = true), コード, SortOrder.Ascending);
        MyApplications = Filter(再雇用申請, 申請者.Email = CurrentUserEmail);
        MyTerms = Filter(雇用条件, 本人.Email = CurrentUserEmail, 最新 = true);
        DeptOpenings = Filter(部署募集, 部署.Value = MyDept);
        DeptCandidates = Filter(部署向け申請情報, 公開先部署.Value = MyDept);
        DeptInbox = Filter(調整台帳, 部署.Value = MyDept, 状態.Value = "部署回答待ち");
        OpenCases = Filter(調整台帳, 完了 = false);
        StalledCases = Filter(調整台帳, 完了 = false, 最終更新 < DateAdd(Now(), -5));
        HiddenFields = Filter(公開項目設定, 部署に公開 = false, 対象の申請 = 0);

        // ===== 利用者定義関数 =====
        EmpNoOk(s: Text): Boolean = IsMatch(s, "^[0-9]{6}$");
        DaysOk(code: Text, d: Number): Boolean = With({p: LookUp(規程パターン, コード = code)}, !IsBlank(p) && d >= p.週日数の下限 && d <= p.週日数の上限);
        StateColor(s: Text): Color = Switch(s, "部署回答待ち", ColorValue("#CA5010"), "本人確認中", ColorValue("#8764B8"), "最終確認中", ColorValue("#0F6CBD"), "成約", ColorValue("#107C10"), "契約書発行済", ColorValue("#107C10"), "部署否認", ColorValue("#A4262C"), ColorValue("#616161"));
        StaleLabel(d: Date): Text = If(DateDiff(d, Today()) >= 5, "止まって " & DateDiff(d, Today()) & " 日", "");
        """;

    public static readonly IReadOnlyList<ControlFormula> Controls =
    [
        // ---- アプリ
        new("App", "App", "App", "StartScreen", "If(IsHr, scrBoard, IsDept, scrCandidates, scrHome)", "役割で最初の画面を変える"),
        new("App", "App", "App", "OnError", "Trace(\"error: \" & FirstError.Message); Error(FirstError)", "エラーを記録してから既定の帯を出す"),

        // ---- ホーム
        new("scrHome", "galInbox", "ギャラリー (縦)", "Items", "If(IsDept, DeptInbox, IsApplicant, MyTerms, OpenCases)", "あなたの対応待ち (役割で中身が変わる)"),
        new("scrHome", "btnToApply", "ボタン", "Visible", "IsApplicant && IsEmpty(MyApplications)", "まだ申請していない希望者にだけ出す"),

        // ---- 申請 (希望者)
        new("scrApply", "drpPattern", "ドロップダウン", "Items", "ActivePatterns", "規程パターンは選択式 (有効なものだけ)"),
        new("scrApply", "txtEmpNo", "テキスト入力", "BorderColor", "If(EmpNoOk(txtEmpNo.Text), ColorValue(\"#8A8886\"), ColorValue(\"#A4262C\"))", "社員番号は必須・6 桁。違えば枠を赤に"),
        new("scrApply", "lblEmpNoErr", "テキストラベル", "Visible", "!EmpNoOk(txtEmpNo.Text)", "形の誤りをその場で知らせる (照合はフローが行う)"),
        new("scrApply", "sldDays", "スライダー", "Min", "drpPattern.Selected.週日数の下限", "週日数は選んだ規程パターンの範囲だけ"),
        new("scrApply", "sldDays", "スライダー", "Max", "drpPattern.Selected.週日数の上限", ""),
        new("scrApply", "btnSubmit", "ボタン", "DisplayMode", "If(EmpNoOk(txtEmpNo.Text) && !IsBlank(drpPattern.Selected) && DaysOk(drpPattern.Selected.コード, sldDays.Value) && chkConsent.Value, DisplayMode.Edit, DisplayMode.Disabled)", "必須がそろうまで押せない"),
        new("scrApply", "btnSubmit", "ボタン", "OnSelect",
            "Set(varResult, 申請の受付.Run(txtEmpNo.Text, drpPattern.Selected.コード, drpJob.Selected.Value, drpSite.Selected.Value, sldDays.Value, txtSkills.Text, txtPr.Text, txtWage.Text, txtHealth.Text, txtFamily.Text)); If(varResult.ok = \"true\", Notify(\"申請を受け付けました\", NotificationType.Success); Navigate(scrMyStatus), Notify(varResult.message, NotificationType.Error))",
            "保存はフロー (照合・重複の確認・権限の付与まで)。アプリは Patch しない"),

        // ---- 自分の申請 (希望者)
        new("scrMyStatus", "galMine", "ギャラリー (縦)", "Items", "MyApplications", "自分の申請だけ (SharePoint の行の権限でも自分の行しか読めない)"),
        new("scrMyStatus", "galMyTerms", "ギャラリー (縦)", "Items", "Sort(Filter(雇用条件, 本人.Email = CurrentUserEmail), 版, SortOrder.Descending)", "提示された条件の版の履歴"),
        new("scrMyStatus", "galMyAgreements", "ギャラリー (縦)", "Items", "Filter(合意履歴, 調整ID = galMyTerms.Selected.調整ID)", "自分の合意・否認の履歴"),

        // ---- 募集 (受入部署)
        new("scrOpening", "galOpenings", "ギャラリー (縦)", "Items", "Sort(DeptOpenings, 受入開始日, SortOrder.Descending)", "自部署の募集だけ"),
        new("scrOpening", "cmbPatterns", "コンボボックス (複数選択)", "Items", "ActivePatterns", "受入れ可能な規程パターン"),
        new("scrOpening", "btnRegister", "ボタン", "OnSelect",
            "Set(varResult, 募集の登録.Run(drpJob.Selected.Value, txtWork.Text, drpSite.Selected.Value, Concat(cmbPatterns.SelectedItems, コード, \",\"), sldMin.Value, sldMax.Value, txtSkillsNeed.Text, sldHead.Value, dteStart.SelectedDate)); Notify(varResult.message, If(varResult.ok = \"true\", NotificationType.Success, NotificationType.Error))",
            "部署はフローが呼び出した人の部署で決める (画面で部署を選ばせない)"),

        // ---- 提示された候補 (受入部署)
        new("scrCandidates", "galCandidates", "ギャラリー (縦)", "Items", "DeptCandidates", "写し (公開項目だけ) を見る。元の申請リストは部署からは読めない"),
        new("scrCandidates", "lblName", "テキストラベル (ギャラリー内)", "Text", "ThisItem.表示名", "氏名を公開していないときは「候補者 #番号」"),
        new("scrCandidates", "galCaseOfCandidate", "ギャラリー (縦)", "Items", "Filter(調整台帳, 申請ID = galCandidates.Selected.申請ID, 部署.Value = MyDept)", "その候補の調整の状態"),
        new("scrCandidates", "btnApprove", "ボタン", "Visible", "IsDept && galCaseOfCandidate.Selected.状態.Value = \"部署回答待ち\"", "回答待ちのときだけ出す"),
        new("scrCandidates", "btnApprove", "ボタン", "OnSelect", "Set(varResult, 部署の回答.Run(galCaseOfCandidate.Selected.ID, \"承認\", txtComment.Text)); Notify(varResult.message, If(varResult.ok = \"true\", NotificationType.Success, NotificationType.Error))", "承認"),
        new("scrCandidates", "btnReject", "ボタン", "DisplayMode", "If(Len(Trim(txtComment.Text)) > 0, DisplayMode.Edit, DisplayMode.Disabled)", "否認は理由が必須"),
        new("scrCandidates", "btnReject", "ボタン", "OnSelect", "Set(varResult, 部署の回答.Run(galCaseOfCandidate.Selected.ID, \"否認\", txtComment.Text)); Notify(varResult.message, If(varResult.ok = \"true\", NotificationType.Success, NotificationType.Error))", "否認"),

        // ---- 進捗ボード (働き方支援)
        new("scrBoard", "galBoard", "ギャラリー (縦)", "Items", "Sort(OpenCases, 最終更新, SortOrder.Ascending)", "止まっている順 (古い順)"),
        new("scrBoard", "recState", "四角形 (ギャラリー内)", "Fill", "StateColor(ThisItem.状態.Value)", "状態の色"),
        new("scrBoard", "lblStale", "テキストラベル (ギャラリー内)", "Text", "StaleLabel(DateValue(Text(ThisItem.最終更新)))", "止まっている日数"),
        new("scrBoard", "galStalled", "ギャラリー (縦)", "Items", "StalledCases", "5 日以上止まっている調整 (働きかけの候補)"),
        new("scrBoard", "galUnpresented", "ギャラリー (縦)", "Items", "Filter(再雇用申請, 状態.Value = \"受付\", 申請日 < DateAdd(Today(), -7))", "申請から 7 日たって未提示のもの"),

        // ---- 申請一覧 (働き方支援)
        new("scrApplications", "galApps", "ギャラリー (縦)", "Items", "If(IsBlank(txtFind.Text), Sort(再雇用申請, 申請日, SortOrder.Descending), Filter(再雇用申請, StartsWith(氏名, txtFind.Text) || StartsWith(社員番号, txtFind.Text)))", "検索は StartsWith (委任のため)"),
        new("scrApplications", "galAudit", "ギャラリー (縦)", "Items", "Sort(Filter(監査ログ, 申請ID = galApps.Selected.ID), 日時, SortOrder.Descending)", "その申請の経過"),

        // ---- マッチング (働き方支援)
        new("scrMatching", "galOpen", "ギャラリー (縦)", "Items", "Filter(部署募集, 募集状態.Value = \"募集中\")", "募集中の募集 (数十件の想定)"),
        new("scrMatching", "galScore", "ギャラリー (縦)", "Items",
            "Sort(AddColumns(Filter(galOpen.AllItems, galApps.Selected.規程パターン.Value in 受入れ可能なパターン), 点数, If(職種.Value = galApps.Selected.希望職種.Value, 30, 0) + If(勤務地.Value = galApps.Selected.希望勤務地.Value, 25, 0) + If(galApps.Selected.希望勤務日数 >= 週日数の下限 && galApps.Selected.希望勤務日数 <= 週日数の上限, 20, 0)), 点数, SortOrder.Descending)",
            "手元に取った募集に点数を足す (AddColumns はギャラリーの中身に対して使う)"),
        new("scrMatching", "btnPresent", "ボタン", "OnSelect", "Set(varResult, 部署へ提示.Run(galApps.Selected.ID, galScore.Selected.ID)); Notify(varResult.message, If(varResult.ok = \"true\", NotificationType.Success, NotificationType.Error))", "写しの作成・権限の付与・部署への通知はフロー"),

        // ---- 公開項目 (働き方支援)
        new("scrVisibility", "galFields", "ギャラリー (縦)", "Items", "Sort(Filter(公開項目設定, 対象の申請 = 0), 項目, SortOrder.Ascending)", "項目ごとの公開の設定"),
        new("scrVisibility", "tglPublish", "トグル (ギャラリー内)", "OnChange",
            "If(ThisItem.区分.Value = \"機微\" && Self.Value && IsBlank(txtReason.Text), Notify(\"機微の項目を公開するには理由が必要です\", NotificationType.Error); Reset(Self), Patch(公開項目設定, ThisItem, {部署に公開: Self.Value, 理由: txtReason.Text}))",
            "機微は理由がないと公開できない。変更はフロー「公開項目の再反映」が写しに反映"),

        // ---- 雇用条件 (働き方支援)
        new("scrTerms", "galVersions", "ギャラリー (縦)", "Items", "Sort(Filter(雇用条件, 調整ID = galBoard.Selected.ID), 版, SortOrder.Descending)", "条件の版の履歴 (消さない)"),
        new("scrTerms", "galAgreements", "ギャラリー (縦)", "Items", "Sort(Filter(合意履歴, 調整ID = galBoard.Selected.ID), 日時, SortOrder.Descending)", "本人の合意・支援担当の承認の履歴"),
        new("scrTerms", "btnOffer", "ボタン", "OnSelect", "Set(varResult, 条件の提示と合意.Run(galBoard.Selected.ID, sldTermDays.Value, sldHours.Value, Value(txtWageOffer.Text), sldMonths.Value, txtWorkOffer.Text, drpSiteOffer.Selected.Value, dteStartOffer.SelectedDate)); Notify(varResult.message, If(varResult.ok = \"true\", NotificationType.Success, NotificationType.Error))", "条件を提示すると、本人に承認の依頼が届く"),

        // ---- 働きかけ (働き方支援)
        new("scrContact", "rdoTo", "ラジオ", "Items", "[\"本人\", \"受入部署\"]", "宛先の区分"),
        new("scrContact", "btnSend", "ボタン", "OnSelect", "Set(varResult, 働きかけの送信.Run(galBoard.Selected.ID, rdoTo.Selected.Value, drpKind.Selected.Value, txtMessage.Text)); Notify(varResult.message, If(varResult.ok = \"true\", NotificationType.Success, NotificationType.Error))", "共有メールボックスから送り、連絡履歴に残す"),
        new("scrContact", "galContacts", "ギャラリー (縦)", "Items", "Sort(Filter(連絡履歴, 調整ID = galBoard.Selected.ID), 日時, SortOrder.Descending)", "その調整への連絡の履歴"),

        // ---- 経過の記録 (働き方支援)
        new("scrHistory", "galLog", "ギャラリー (縦)", "Items", "Sort(Filter(監査ログ, 日時 >= DateAdd(Today(), -30)), 日時, SortOrder.Descending)", "直近 30 日の記録"),
        new("scrMaster", "galRoles", "ギャラリー (縦)", "Items", "Sort(再雇用役割, 氏名, SortOrder.Ascending)", "受入部署の担当者と働き方支援担当"),
    ];

    public static readonly IReadOnlySet<string> KnownFunctions = new HashSet<string>(AppDesign.KnownFunctions)
    {
        "IsMatch", "Reset", "Trim", "DateValue", "Concat", "Len", "Value", "Now", "AddColumns", "With",
    };
}
