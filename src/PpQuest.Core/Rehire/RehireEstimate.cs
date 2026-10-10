using PpQuest.Core.Fx;
using PpQuest.Core.Sim;

namespace PpQuest.Core.Rehire;

/// <summary>作るもの 1 種類 (見積の明細の元)。Size は難しさの目安 (S・M・L)。</summary>
public sealed record Deliverable(string Category, string Item, int Count, string Unit, string Size, string Detail, string AskVendor);

/// <summary>現行のノーコードツールから移したとき、どう変わるか。</summary>
public sealed record Change(string Topic, string Current, string NewWay, string UserImpact, string EstimateImpact);

/// <summary>要件 1 つと、それを満たす画面・フロー・リスト。</summary>
public sealed record Requirement(int No, string Text, IReadOnlyList<string> Screens, IReadOnlyList<string> Flows, IReadOnlyList<string> Lists, Verdict Verdict, string Note);

/// <summary>テストの観点 1 つ。</summary>
public sealed record TestPoint(string Area, string Point, string Expect);

/// <summary>
/// 見積を取るための資料: 作るものの個数・現行からの変化・要件との対応・テストの観点。
/// 金額や人日は入れない (ベンダーの見積で決まる)。個数は、この設計を模型で組んだ実際の数。
/// </summary>
public static class RehireEstimate
{
    public static IReadOnlyList<Deliverable> Deliverables(RehireWorld w)
    {
        var lists = RehireSchema.Lists;
        var cols = lists.Sum(l => l.Columns.Count(c => c.Internal != "ID"));
        var indexed = lists.Sum(l => l.Columns.Count(c => c.Indexed));
        var formulas = FxParser.ParseFormulas(RehireDesign.AppFormulas);
        var udf = formulas.Count(b => b.Name.Contains('('));
        var flows = RehireFlows.Build(w);
        var steps = flows.Sum(f => f.Steps.Count);
        var mailKinds = w.Notices.Select(n => n.Event).Distinct().Count();
        var screens = RehireDesign.Screens;
        string Sizes() => $"S {screens.Count(s => s.Size == "S")}・M {screens.Count(s => s.Size == "M")}・L {screens.Count(s => s.Size == "L")}";
        var tests = TestPoints(w).Count;
        return
        [
            new("SharePoint", "サイト (再雇用支援専用)", 1, "サイト", "S", "ほかの社内サイトと分け、サイトの既定のメンバーに全社員を入れない", "サイトの作成と、所有者・管理者を誰にするか"),
            new("SharePoint", "リスト", lists.Count, "本", "M", $"列の合計 {cols} 列 (表示名は日本語・内部名は英数字)。参照列あり", "列の型・必須・選択肢の値を現行ツールから写す作業を含むか"),
            new("SharePoint", "ドキュメント ライブラリ", RehireSchema.Libraries.Count, "個", "S", "契約書 (PDF)・様式 (ひな形)", ""),
            new("SharePoint", "インデックス列", indexed, "列", "S", "絞り込みに使う列 (状態・申請ID・部署・日時など)", ""),
            new("SharePoint", "SharePoint グループ", RehireSchema.Groups.Count, "個", "S", "働き方支援 1 + 受入部署 (部署ごと)", "部署の数が増えたときの手順 (運用で行うか)"),
            new("SharePoint", "権限レベル (独自)", 1, "個", "S", "閲覧から「版の表示」を外したもの (写しのリスト用)", ""),
            new("SharePoint", "行の固有の権限を付けるリスト", RehireSecurity.UniqueScopes(w).Count, "リスト", "L", "フローが行ごとに継承を切り、本人・部署・働き方支援に付ける", "権限の付与の失敗時の再実行と、点検の方法"),
            new("Power Apps", "キャンバスアプリ", 1, "本", "L", $"役割で最初の画面と出す画面を変える ({RehireDesign.AppName})", "PC・スマートフォンの両方に合わせるか"),
            new("Power Apps", "画面", screens.Count, "画面", "L", $"大きさの目安 {Sizes()}", "画面ごとの項目と並び (現行の画面の写しでよいか)"),
            new("Power Apps", "名前付き数式", formulas.Count - udf, "本", "S", "役割・一覧 (委任できる形)", ""),
            new("Power Apps", "利用者定義関数", udf, "本", "S", "社員番号の形・週日数の範囲・状態の色・止まっている日数", ""),
            new("Power Apps", "コントロールの式", RehireDesign.Controls.Count, "本", "M", "構築キットに全部入れてある (模型で構文と委任を確認済み)", ""),
            new("Power Automate", "クラウドフロー", flows.Count, "本", "L", $"インスタント {flows.Count(f => f.Kind.StartsWith("インスタント", StringComparison.Ordinal))}・自動 {flows.Count(f => f.Kind == "自動化")}・スケジュール {flows.Count(f => f.Kind == "スケジュール")}。手順の合計 {steps}", "失敗時の通知・再実行・エラーの記録をどこまで作るか"),
            new("Power Automate", "承認 (2 段階)", 2, "段", "M", "本人の合意 → 働き方支援担当の承認", "30 日を超える調整の扱い"),
            new("帳票", "契約書のひな形 (HTML)", 1, "様式", "M", $"差し込み {RehireContract.Keys.Count} 項目。PDF に変換", "現行の契約書の体裁をどこまで再現するか (罫線・押印欄・改ページ)"),
            new("帳票", "通知メールの文面", mailKinds, "種類", "S", "本文に機微を書かない。アプリへのリンク", "文面を誰が決めるか"),
            new("アカウント", "フロー用アカウント", 1, "人", "S", "SharePoint の書き込み・権限の付与を行う。ライセンス (E1 など) が要る", "誰が管理し、パスワード・MFA をどう扱うか"),
            new("アカウント", "共有メールボックス", 1, "個", "S", "通知の送信元。ライセンス不要の共有メールボックス", ""),
            new("移行", "現行ツールから取り込むデータ", 5, "種類", "M", "規程パターン・社員照合・進行中の申請・募集・調整の状態 (CSV)", "履歴 (過去の経過・合意) を移すか、PDF で残すか"),
            new("テスト", "テストの観点", tests, "件", "L", "役割 × リスト × 読む / 書く、遷移 × 役割、入力の誤り、漏れの検査、メール本文", "受入れテストを誰が行うか (人事の実データは使わない)"),
            new("文書", "運用手順書", 1, "冊", "M", "公開項目の変更・年度の切替・担当者の異動・権限の点検", ""),
            new("文書", "利用者向けの操作説明", 3, "種類", "S", "希望者・受入部署・働き方支援担当", ""),
        ];
    }

    /// <summary>現行のノーコードツール (製品は問わない) から移したときの変化。現行側は一般的な製品の想定で、実際の機能は現行の画面で確かめる。</summary>
    public static readonly IReadOnlyList<Change> Changes =
    [
        new("データの持ち方", "1 つのアプリ (表) に全項目を持つ", "申請・部署向けの写し・調整台帳・雇用条件など 13 のリストに分ける", "変わらない (アプリから使う)", "リストとフローが増える"),
        new("項目ごとの閲覧の制限", "項目 (フィールド) ごとに見せる人を設定", "列単位の権限は無いので、見せてよい項目だけを写したリストを部署に見せる", "部署は「候補の写し」を見る。非公開の項目は画面に出ない (欄自体が無い)", "大きい (写しを作るフローと権限の付与)"),
        new("行ごとの閲覧の制限", "条件で自動 (作成者・部署など)", "フローが行ごとに継承を切って権限を付ける", "変わらない", "中 (失敗時の点検の仕組みも)"),
        new("入力のチェック", "必須・形式の設定", "アプリの式 (赤枠・ボタンを押せない) + フローで社員照合と重複の確認", "押せない理由が画面に出る。照合の誤りは送信後に返る", "小"),
        new("状態と作業者 (プロセス管理)", "製品のプロセス機能で状態と担当を管理", "状態の列 + フローが「誰が・どの状態から」を確かめて書く", "ボタン (承認・否認・合意) で操作する。直接の書き換えはできない", "中"),
        new("承認・合意", "製品内の承認ボタン", "Approvals (メールと承認センター) + 合意履歴リスト", "本人はメールか承認センターで「合意 / 否認」を押す", "中"),
        new("通知", "製品内の通知・メール", "共有メールボックスからのメール (Teams は使わない)", "メールのリンクからアプリを開く", "小"),
        new("帳票 (契約書)", "プラグインや印刷機能で Word / PDF", "HTML のひな形に差し込み → PDF に変換 (Word の差し込みはプレミアムで不可)", "契約書はライブラリの PDF を開く", "中 (体裁の作り込み)"),
        new("検索", "部分一致の全文検索", "前方一致 (StartsWith)。部分一致は件数が少ない一覧の中だけ", "氏名・社員番号は先頭から入れる", "小"),
        new("集計", "製品のグラフ・集計表", "進行中の件数など小さな集計はアプリで。大きな集計は別の手段", "進捗ボードで件数と止まっている日数を見る", "小"),
        new("変更の履歴", "製品の変更履歴", "監査ログリスト (フローが書く) + 申請リストの版の履歴", "働き方支援担当が「経過の記録」画面で見る", "小"),
        new("外部との連携", "製品の API・Webhook", "一般の HTTP コネクタはプレミアムで不可。SharePoint への HTTP 要求は可", "-", "人事システムとの連携は CSV の取り込み"),
        new("画面", "項目を並べると自動でできる", "13 画面を作り込む。役割で最初の画面が違う", "役割ごとに必要な画面だけが出る", "大きい"),
        new("ライセンス", "製品の利用者ごとの課金", "E1 の範囲 (Power Apps / Power Automate for Office 365)。使う全員に Office 365 のライセンスが要る", "-", "追加のライセンスは無し (プレミアムを使わない設計)"),
    ];

    public static readonly IReadOnlyList<Requirement> Requirements =
    [
        new(1, "再雇用希望者の申請画面 (社内規定パターンは選択・社員番号は入力必須)", ["scrApply"], ["apply"], ["規程パターン", "再雇用申請", "社員照合"], Verdict.Ok, "社員番号は形をアプリで、本人のものかをフローで確かめる"),
        new(2, "受入部署の応募 (募集) を登録する画面", ["scrOpening"], ["opening"], ["部署募集"], Verdict.Ok, "部署は呼び出した人の部署で決まる"),
        new(3, "申請は受入部署と働き方支援担当が見られる", ["scrCandidates", "scrApplications"], ["present"], ["部署向け申請情報", "再雇用申請"], Verdict.Alternative, "部署は提示された候補の写しを見る"),
        new(4, "受入部署に見せない項目を働き方支援担当が設定する", ["scrVisibility"], ["republish"], ["公開項目設定", "部署向け申請情報"], Verdict.Alternative, "列単位の権限は無い → 写しのリスト。機微は理由が必須"),
        new(5, "働き方支援担当は申請も応募もすべて参照できる", ["scrApplications", "scrBoard", "scrMatching"], [], ["再雇用申請", "部署募集", "調整台帳", "監査ログ"], Verdict.Ok, "全リストに閲覧"),
        new(6, "希望者は自分の申請だけを見られ、他人のものは一切見られない", ["scrMyStatus"], ["apply", "terms", "contract"], ["再雇用申請", "雇用条件", "合意履歴", "契約書"], Verdict.Ok, "行ごとの固有の権限 (表示を隠すのではなく、SharePoint で読めない)"),
        new(7, "申請と受入部署の承認・否認から、調整状況を働き方支援担当が確認する", ["scrBoard"], ["answer"], ["調整台帳", "再雇用申請"], Verdict.Ok, "申請ごとに状況・止まっている日数・次に動く人"),
        new(8, "申請の入力と募集の入力をマッチングする", ["scrMatching"], ["present"], ["再雇用申請", "部署募集", "調整台帳"], Verdict.Ok, "規程パターン (必須) と職種・勤務地・日数・スキルで点数"),
        new(9, "通知など、各関係者のアクションが分かる", ["scrHome", "scrHistory"], ["apply", "present", "answer", "terms", "contract", "reach"], ["監査ログ"], Verdict.Alternative, "通知はメール (Teams は外す)。ホームに「あなたの対応待ち」"),
        new(10, "成約のとき、雇用条件の合意を承認・否認でき、履歴を保存する", ["scrTerms", "scrMyStatus"], ["terms"], ["雇用条件", "合意履歴"], Verdict.Ok, "本人の合意 → 働き方支援担当の承認の 2 段。版と回答を消さずに残す"),
        new(11, "契約合意のとき、契約書を出力する", ["scrMyStatus", "scrTerms"], ["contract"], ["契約書", "様式"], Verdict.Alternative, "Word の差し込みは不可 → HTML → PDF。電子署名は E1 の範囲外"),
        new(12, "働き方支援担当が希望者・受入部署それぞれに働きかけ (連絡) をする", ["scrContact"], ["reach"], ["連絡履歴"], Verdict.Ok, "共有メールボックスから送って履歴に残す"),
        new(13, "働き方支援担当が進捗全体を確認する", ["scrBoard"], ["stall"], ["調整台帳", "再雇用申請"], Verdict.Ok, "毎朝、止まっている調整をまとめて知らせる"),
    ];

    /// <summary>テストの観点 (権限は役割 × リスト × 読む / 書く を全部、遷移は役割 × 操作を全部)。</summary>
    public static IReadOnlyList<TestPoint> TestPoints(RehireWorld w)
    {
        var list = new List<TestPoint>();
        foreach (var (name, perm) in RehireSchema.Permissions)
            foreach (var (role, p) in new[] { ("希望者", perm.Applicant), ("受入部署", perm.Dept), ("働き方支援", perm.Hr) })
            {
                var eff = p.StartsWith('(') ? perm.Everyone : p;
                list.Add(new("権限", $"{role} が「{name}」を直接開いて読む", eff == "-" ? "読めない" : eff));
                list.Add(new("権限", $"{role} が「{name}」を直接書き換える", name is "公開項目設定" or "様式" && role == "働き方支援" ? "書ける (変更は記録)" : "書けない"));
            }
        foreach (var t in RehireWorld.Transitions)
            foreach (var r in new[] { RRole.Applicant, RRole.Dept, RRole.Hr })
                list.Add(new("遷移", $"{RRoleText.Name(r)} が「{t.Action}」する", r == t.Actor ? "できる (自分の対象だけ)" : "断られる"));
        foreach (var c in RehireData.InputCases(RehireData.Build()))
            list.Add(new("入力", c.Title, c.ExpectOk ? "受け付ける" : "理由を出して受け付けない"));
        list.Add(new("漏れ", "全員 × 全リスト × 全行 × 全項目で、読めてはいけないものが 0 件", "0 件"));
        list.Add(new("漏れ", "非公開にした項目が写しの版の履歴に残らない", "残らない"));
        list.Add(new("漏れ", "通知メールの本文に機微の項目の値が無い", "無い"));
        list.Add(new("漏れ", "フローの実行履歴で機微の値が見えない (セキュリティで保護された入力 / 出力)", "見えない"));
        list.Add(new("網羅", "本来読めるはずの項目が読めない (足りない) 組が 0 件", "0 件"));
        list.Add(new("契約書", "差し込み項目がすべて埋まる・2MB 以内", "埋まる"));
        return list;
    }

    /// <summary>要件の表が参照する画面・フロー・リストが、設計の中に全部あるか (無い名前を返す)。</summary>
    public static IReadOnlyList<string> Dangling(RehireWorld w)
    {
        var screens = RehireDesign.Screens.Select(s => s.Id).ToHashSet();
        var flows = RehireFlows.Build(w).Select(f => f.Id).ToHashSet();
        var stores = RehireSchema.Lists.Select(l => l.Name).Concat(RehireSchema.Libraries.Select(l => l.Name)).ToHashSet();
        return Requirements.SelectMany(r => r.Screens.Where(s => !screens.Contains(s)).Concat(r.Flows.Where(f => !flows.Contains(f))).Concat(r.Lists.Where(l => !stores.Contains(l))))
            .Concat(RehireDesign.Screens.SelectMany(s => s.Lists.Where(l => !stores.Contains(l))))
            .Concat(RehireDesign.Screens.SelectMany(s => s.Flows.Where(f => RehireFlows.Build(w).All(x => x.Name != f))))
            .Distinct().ToList();
    }

    /// <summary>キットの式の確認 (構文・関数名・委任)。委任の判定は再雇用のリストで行う。</summary>
    public static IReadOnlyList<Kit.LintItem> Lint()
    {
        var items = new List<Kit.LintItem>();
        IReadOnlyList<FxBinding> bs;
        try { bs = FxParser.ParseFormulas(RehireDesign.AppFormulas); }
        catch (FxSyntaxException ex) { return [new Kit.LintItem("App.Formulas", RehireDesign.AppFormulas, ex.Message, [], [])]; }
        var udf = bs.Where(b => b.Name.Contains('(')).Select(b => b.Name[..b.Name.IndexOf('(')].Trim()).ToHashSet();
        Kit.LintItem Check(string where, string formula, FxNode node)
        {
            var unknown = FxParser.Functions(node).Where(f => !RehireDesign.KnownFunctions.Contains(f) && !udf.Contains(f) && !FxEvaluator.Supported.Contains(f) && !f.EndsWith(".Run", StringComparison.Ordinal)).Distinct().ToList();
            var rep = Delegation.AnalyzeSharePoint(node, RehireSchema.List);
            return new Kit.LintItem(where, formula, null, unknown, rep.Issues);
        }
        foreach (var b in bs) items.Add(Check("App.Formulas: " + b.Name, b.Source, b.Body));
        foreach (var c in RehireDesign.Controls)
        {
            try { items.Add(Check($"{c.Control}.{c.Property}", c.Formula, FxParser.Parse(c.Formula))); }
            catch (FxSyntaxException ex) { items.Add(new Kit.LintItem($"{c.Control}.{c.Property}", c.Formula, ex.Message, [], [])); }
        }
        return items;
    }
}
