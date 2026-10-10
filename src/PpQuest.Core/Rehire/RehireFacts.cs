namespace PpQuest.Core.Rehire;

/// <summary>判定。</summary>
public enum Verdict
{
    /// <summary>E1 の標準の範囲でそのまま作れる。</summary>
    Ok,

    /// <summary>仕様上そのままでは不可。別のやり方で同じ目的を満たす。</summary>
    Alternative,

    /// <summary>仕様上不可 (E1 の範囲では作れない)。</summary>
    No,

    /// <summary>一次情報で確かめきれていない。検証環境で確かめる。</summary>
    Verify,
}

/// <summary>仕様上の制約 1 つと、その扱い。</summary>
public sealed record Limitation(string Id, string Topic, Verdict Verdict, string Detail, string Instead, string Source);

/// <summary>
/// 再雇用支援シナリオのために 2026-10-10 に調べた事実 (出典は各 URL)。docs/調査メモ.md の「再雇用支援編」にも同じ内容を書いた。
/// </summary>
public static class RehireFacts
{
    public const string PermLevels = "https://learn.microsoft.com/en-us/sharepoint/understanding-permission-levels";
    public const string OneDrive = "https://learn.microsoft.com/en-us/connectors/onedriveforbusiness/";
    public const string Convert = "https://learn.microsoft.com/en-us/graph/api/driveitem-get-content-format";
    public const string PdfFunction = "https://learn.microsoft.com/en-us/power-platform/power-fx/reference/function-pdf";
    public const string WordOnline = "https://learn.microsoft.com/en-us/connectors/wordonlinebusiness/";
    public const string Outlook = "https://learn.microsoft.com/en-us/connectors/office365/";
    public const string Users = "https://learn.microsoft.com/en-us/connectors/office365users/";
    public const string ESign = "https://learn.microsoft.com/en-us/microsoft-365/syntex/esignature-overview";
    public const string Approvals = "https://learn.microsoft.com/en-us/connectors/approvals/";
    public const string SpConnector = "https://learn.microsoft.com/en-us/connectors/sharepointonline/";
    public const string RunOnly = "https://learn.microsoft.com/en-us/power-automate/create-team-flows";

    public const int ConvertMaxMb = 2;
    public const int OutlookCallsPerMinute = 300;
    public const int OneDriveCallsPerMinute = 100;

    public static readonly IReadOnlyList<Limitation> Limits =
    [
        new("colperm", "列 (項目) ごとの閲覧の権限", Verdict.Alternative,
            "SharePoint の権限の範囲はサイト → リスト → フォルダー → アイテム (行) まで。列ごとに読める人を変える仕組みは無い。行を読めればその行の全部の列を読める",
            "部署に見せてよい項目だけを別のリスト (部署向け申請情報) に写し、その写しの行にだけ部署の権限を付ける。元の申請リストは本人と働き方支援担当だけ", PermLevels),
        new("hide", "アプリの Visible で項目を隠す", Verdict.Alternative,
            "画面の見せ方を変えるだけ。リストを直接開く・検索・Excel へのエクスポート・別のアプリからは読める",
            "権限は SharePoint の行の権限で守り、Visible は使いやすさのためだけに使う", PermLevels),
        new("creator", "「作成者のみ読み取り」(リストの詳細設定・アイテムレベルのアクセス許可)", Verdict.Alternative,
            "フロー (フロー用アカウント) が作った行は作成者がフロー用アカウントになるので、本人が読めない。部署や働き方支援担当に全件を読ませるには、より強い権限が要る",
            "行ごとの固有の権限 (本人に閲覧) をフローで付ける", PermLevels),
        new("version", "写しの版の履歴", Verdict.Alternative,
            "閲覧 (Read) の権限レベルには「版の表示」が入っている。写しを上書きすると、非公開にした項目の値が過去の版に残り、部署が読める",
            "写しのリストは版の管理をオフにし、非公開にしたときは削除して作り直す。部署には「版の表示」を外した権限レベルを付ける", PermLevels),
        new("word", "Word のテンプレートへの差し込み (Populate a Microsoft Word template)", Verdict.No,
            "Word Online (Business) コネクタは Power Apps・Power Automate ともプレミアム",
            "HTML のひな形に差し込み → OneDrive for Business「ファイルの変換」で PDF にする (標準)", WordOnline),
        new("pdf", "Power Apps の PDF 関数", Verdict.No,
            "試験的な機能 (本番での利用は想定されていない)。ラテン文字以外の文字や太字が PDF に出ないことがある、と既知の制限に書かれている",
            "契約書はフローで作る。画面の印刷が要るなら Print 関数 (ブラウザーの印刷) を使う", PdfFunction),
        new("convert", "OneDrive の「ファイルの変換」(HTML → PDF)", Verdict.Ok,
            $"OneDrive for Business は標準コネクタ。変換元に htm・html・docx などがある。変換できるファイルは {ConvertMaxMb}MB まで。作成直後は失敗することがあるので待ちを入れる。接続したアカウント自身の OneDrive だけを扱える",
            "フロー用アカウントの OneDrive に作業フォルダを作る。画像を大きくしない", Convert),
        new("esign", "電子署名", Verdict.No,
            "SharePoint eSignature は従量課金 (Azure のサブスクリプションをつなぐ別契約) で、E1 の範囲外",
            "署名・押印は今の手段 (紙など) のまま。合意の証跡は Approvals の記録と合意履歴リストで残す", ESign),
        new("dataverse", "Dataverse の行・列のセキュリティ", Verdict.No,
            "Dataverse (通常の環境) はプレミアム。Dataverse for Teams は Teams の中でだけ",
            "SharePoint リスト + 写しのリスト + 行の固有の権限", "https://learn.microsoft.com/en-us/power-platform/admin/powerapps-licensing-faq"),
        new("teams", "Teams への通知・承認のカード", Verdict.Alternative,
            "コネクタ自体は標準だが、今は別のコミュニケーションツールを使っているので、構成から外す (E1 (no Teams) なら Teams 自体が無い)",
            "通知は Office 365 Outlook (共有メールボックスから送信)。承認はメールと承認センターで応答", Outlook),
        new("shared", "共有メールボックスからの送信", Verdict.Ok,
            $"Office 365 Outlook は標準。「Send an email from a shared mailbox (V2)」がある。送る人にメールボックスの権限が要り、権限の反映に 2 時間ほどかかることがある。1 接続 60 秒に {OutlookCallsPerMinute} 回まで",
            "送信元を「再雇用支援」の共有メールボックスにそろえる", Outlook),
        new("approvals", "合意・承認 (開始して承認を待機)", Verdict.Ok,
            "Approvals は標準。1 回の実行で待てるのは 30 日まで",
            "滞留の通知で 30 日より前に働きかける", Approvals),
        new("empid", "Office 365 Users で社員番号 (employeeId) を取る", Verdict.Verify,
            "コネクタの返す形 (GraphUser_V1) に employeeId が載っていない。Select fields で指定できるかは確かめていない",
            "人事システムから社員照合リストを取り込み、フローで突き合わせる", Users),
        new("runonly", "フローを呼んだ人の確かめ方 (実行のみのユーザーの接続)", Verdict.Verify,
            "Power Apps から呼ぶフローで、Office 365 Users の接続を「実行のみのユーザーが指定」にすると Get my profile は呼んだ人を返す。SharePoint の接続は所有者 (フロー用アカウント) のまま。考え方は Learn の共有の説明どおりだが、この構成そのものは実機で確かめていない",
            "検証環境で、役割の違う人で呼んで断られることを確かめる (テストの観点に入れてある)", RunOnly),
        new("selected", "リストの行から手でフローを動かす (選択したアイテムに対して)", Verdict.Ok,
            "SharePoint コネクタ (標準) のトリガー。リストの「自動化」メニューに出るのは既定の環境のフローだけ",
            "標準・ミニマム構成で、働き方支援担当が申請や調整台帳の行を選んで「部署へ提示」「条件の合意」を実行する。実行した人が働き方支援かはフローで確かめる", SpConnector),
        new("forms", "Microsoft Forms で申請・募集を受ける", Verdict.Ok,
            "Forms は E1 に入っている (FORMS_PLAN_E1)。Forms のコネクタは標準で、Power Automate だけで使える (Power Apps からは使えない)。回答者のメールを取るには組織内だけ・名前を記録する設定にする",
            "標準・ミニマム構成の申請画面と募集画面の代わり。規程パターンは選択肢、社員番号は必須の数値の質問。照合はフロー。フォームの所有者は働き方支援のグループにし、回答は取り込んだあと消す運用にする", "https://learn.microsoft.com/en-us/connectors/microsoftforms/"),
        new("mailbody", "通知メールの本文", Verdict.Ok,
            "メールは転送・印刷・別の端末での表示ができ、SharePoint の権限が効かない",
            "本文に機微の項目 (賃金・健康・家庭の事情・評価) を書かない。アプリへのリンクだけにする (模型の検査で 0 件を確かめる)", Outlook),
        new("runhistory", "フローの実行履歴に残る値", Verdict.Alternative,
            "フローの所有者・共同所有者は実行履歴で入力と出力を読める",
            "フローの所有者はフロー用アカウントと働き方支援担当だけにし、機微を扱う手順は「セキュリティで保護された入力 / 出力」をオンにする", "https://learn.microsoft.com/en-us/power-automate/limits-and-config"),
    ];

    public static Limitation Get(string id) => Limits.First(l => l.Id == id);

    public static string VerdictText(Verdict v) => v switch
    {
        Verdict.Ok => "E1 で可",
        Verdict.Alternative => "代替で可",
        Verdict.No => "不可",
        _ => "要確認",
    };
}
