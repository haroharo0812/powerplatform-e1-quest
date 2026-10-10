using System.Net;
using System.Text.RegularExpressions;

namespace PpQuest.Core.Rehire;

/// <summary>
/// 契約書の出力。E1 の範囲では Word のテンプレートへの差し込み (Word Online (Business)) はプレミアムで使えないので、
/// HTML のひな形に差し込み → OneDrive for Business の「ファイルの作成」→「ファイルの変換」(PDF) → 契約書ライブラリへ保存、の形にする。
/// 変換は 1 ファイル 2MB まで (Microsoft Graph の変換の上限)。
/// </summary>
public static class RehireContract
{
    /// <summary>ひな形 (様式ライブラリに置く)。{{項目}} を差し込む。文言は例で、実際の契約書は社内の様式と法務の確認に合わせる。</summary>
    public const string Template = """
        <!DOCTYPE html>
        <html lang="ja"><head><meta charset="utf-8"><title>再雇用契約書 {{氏名}}</title>
        <style>
        body{font-family:"Yu Mincho","MS Mincho",serif;margin:40px;line-height:1.9;color:#000}
        h1{text-align:center;font-size:22px;letter-spacing:8px}
        table{border-collapse:collapse;width:100%;margin:16px 0}
        th,td{border:1px solid #000;padding:6px 8px;text-align:left;vertical-align:top}
        th{width:28%;background:#f2f2f2}
        .sign{margin-top:48px;display:flex;justify-content:space-between}
        .small{font-size:12px;color:#333}
        </style></head><body>
        <h1>再雇用契約書</h1>
        <p>{{会社名}} (以下「会社」という) と {{氏名}} (以下「本人」という) は、定年後の再雇用について、次のとおり契約を結ぶ。</p>
        <table>
        <tr><th>社員番号</th><td>{{社員番号}}</td></tr>
        <tr><th>適用する規程パターン</th><td>{{規程パターン}}</td></tr>
        <tr><th>契約期間</th><td>{{開始日}} から {{終了日}} まで ({{契約期間}} か月)</td></tr>
        <tr><th>就業の場所</th><td>{{勤務地}}</td></tr>
        <tr><th>所属・業務の内容</th><td>{{所属}} / {{業務内容}}</td></tr>
        <tr><th>勤務日数・時間</th><td>週 {{週日数}} 日、1 日 {{時間}} 時間</td></tr>
        <tr><th>賃金</th><td>月額 {{月額}} 円 ({{賃金の形}})</td></tr>
        <tr><th>契約の更新</th><td>更新することがある。更新の上限は {{上限年齢}} 歳に達する日の属する月の末日まで</td></tr>
        <tr><th>条件の版</th><td>第 {{版}} 版 (合意日 {{合意日}}・承認日 {{承認日}})</td></tr>
        </table>
        <p class="small">この契約書に定めのない事項は、就業規則および再雇用規程による。</p>
        <div class="sign"><div>会社: {{会社名}}<br>代表者 _______________ 印</div><div>本人: {{氏名}}<br>_______________ 印</div></div>
        <p class="small">作成日 {{作成日}} / 調整 #{{調整ID}} / この書面は再雇用支援ポータルのフローが作成しました。</p>
        </body></html>
        """;

    public const string CompanyName = "コントソ株式会社 (架空)";

    private static readonly Regex Placeholder = new(@"\{\{([^{}]+)\}\}");

    public static IReadOnlyList<string> Keys => Placeholder.Matches(Template).Select(m => m.Groups[1].Value).Distinct().ToList();

    public sealed record Rendered(string Html, IReadOnlyList<string> Unresolved, IReadOnlyDictionary<string, string> Values);

    public static IReadOnlyDictionary<string, string> Values(RehireWorld w, MatchCase c)
    {
        var t = c.Latest;
        var p = RehireSchema.Pattern(c.App.Pattern);
        var agreed = w.Agreements.LastOrDefault(a => a.CaseId == c.Id && a.Step == "本人の合意" && a.Approved && a.Version == t?.Version);
        var approved = w.Agreements.LastOrDefault(a => a.CaseId == c.Id && a.Step == "働き方支援の承認" && a.Approved && a.Version == t?.Version);
        var d = new Dictionary<string, string>
        {
            ["会社名"] = CompanyName,
            ["氏名"] = c.App.Get("氏名"),
            ["社員番号"] = c.App.Get("社員番号"),
            ["規程パターン"] = p.Label,
            ["所属"] = c.Opening.Dept,
            ["賃金の形"] = p.Wage,
            ["上限年齢"] = p.UpperAge.ToString(),
            ["作成日"] = w.Now.ToString("yyyy年M月d日"),
            ["調整ID"] = c.Id.ToString(),
        };
        if (t is not null)
        {
            d["開始日"] = t.Start.ToString("yyyy年M月d日");
            d["終了日"] = t.Start.AddMonths(t.ContractMonths).AddDays(-1).ToString("yyyy年M月d日");
            d["契約期間"] = t.ContractMonths.ToString();
            d["勤務地"] = t.Site;
            d["業務内容"] = t.Work;
            d["週日数"] = t.Days.ToString();
            d["時間"] = t.Hours.ToString("0.#");
            d["月額"] = t.MonthlyWage.ToString("N0");
            d["版"] = t.Version.ToString();
        }
        if (agreed is not null) d["合意日"] = agreed.At.ToString("yyyy年M月d日");
        if (approved is not null) d["承認日"] = approved.At.ToString("yyyy年M月d日");
        return d.Where(kv => kv.Value.Length > 0).ToDictionary();
    }

    /// <summary>差し込んだ HTML と、埋まらなかった項目 (あれば発行しない)。</summary>
    public static Rendered Render(RehireWorld w, MatchCase c)
    {
        var v = Values(w, c);
        var missing = new List<string>();
        var html = Placeholder.Replace(Template, m =>
        {
            var k = m.Groups[1].Value;
            if (v.TryGetValue(k, out var s)) return WebUtility.HtmlEncode(s);
            missing.Add(k);
            return m.Value;
        });
        return new Rendered(html, missing.Distinct().ToList(), v);
    }

    /// <summary>契約書のファイル名 (SharePoint で使えない文字を避ける)。</summary>
    public static string FileName(MatchCase c) => $"再雇用契約書_{c.App.Get("社員番号")}_v{c.Latest?.Version ?? 0}_{c.Id}.pdf";
}
