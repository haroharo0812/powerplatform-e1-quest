using System.Net;
using System.Text;
using PpQuest.Core.Knowledge;
using PpQuest.Core.Sim;

namespace PpQuest.Core.Rehire;

/// <summary>
/// 再雇用支援の「構築キット」と「見積用の資料」を書き出す。
/// 実際のテナントでは動かしていない (式は模型で構文と委任を、PowerShell は構文だけを確かめた)。
/// </summary>
public static class RehireKit
{
    public static IReadOnlyList<(string Name, string Text, bool Bom)> Files(RehireWorld w) =>
    [
        ("11_再雇用_SharePointリスト作成.ps1", ListScript(), true),
        ("12_再雇用_App.Formulas.txt", RehireDesign.AppFormulas.Replace("\n", "\r\n"), true),
        ("13_再雇用_コントロールの式.txt", ControlsText(), true),
        ("14_再雇用_フロー設計.md", FlowsMarkdown(w), false),
        ("15_再雇用_権限設計書.html", PermissionHtml(w), false),
        ("16_再雇用_契約書ひな形.html", RehireContract.Template, false),
        ("17_再雇用_移行と見積の資料.html", EstimateHtml(w), false),
        ("18_再雇用_テスト観点.csv", TestCsv(w), true),
        ("19_再雇用_構成案の比較.html", PlansHtml(w), false),
    ];

    public static IReadOnlyList<string> Write(string dir, RehireWorld w)
    {
        Directory.CreateDirectory(dir);
        var paths = new List<string>();
        foreach (var (name, text, bom) in Files(w))
        {
            var p = Path.Combine(dir, name);
            File.WriteAllText(p, text, new UTF8Encoding(bom));
            paths.Add(p);
        }
        return paths;
    }

    private static string Crlf(StringBuilder sb) => sb.ToString().Replace("\r\n", "\n").Replace("\n", "\r\n");

    /*================================================================ PnP.PowerShell */

    private static string Ps(string s) => "'" + s.Replace("'", "''") + "'";

    private static string PnpType(SpType t) => t switch
    {
        SpType.Note => "Note",
        SpType.Number => "Number",
        SpType.Currency => "Currency",
        SpType.DateTime => "DateTime",
        SpType.Boolean => "Boolean",
        SpType.Choice => "Choice",
        SpType.Person => "User",
        _ => "Text",
    };

    private static string Var(SpList l) => "$" + l.InternalName;

    public static string ListScript()
    {
        var sb = new StringBuilder();
        sb.AppendLine("#requires -Modules PnP.PowerShell");
        sb.AppendLine("<#");
        sb.AppendLine("  再雇用支援ポータル の SharePoint (リスト 13・ライブラリ 2・グループ・権限) を作る (PnP.PowerShell)。");
        sb.AppendLine("  ・再雇用支援専用のサイトに作る。サイトの所有者 (フル コントロール) は働き方支援の管理者とフロー用アカウントだけにする。");
        sb.AppendLine("  ・リストは継承を切ってから、決めたグループにだけ権限を付ける (サイトのメンバー・閲覧者のグループは外す)。");
        sb.AppendLine("  ・行ごとの権限 (本人の行・自部署の行) はフローが付ける。このスクリプトでは付けない。");
        sb.AppendLine("  ・列は英数字の内部名で作り、表示名を日本語にする。");
        sb.AppendLine("  ・作者の PC では実行していない (PowerShell の構文だけ確かめた)。まず検証用のサイトで試すこと。");
        sb.AppendLine("#>");
        sb.AppendLine("param(");
        sb.AppendLine("    [Parameter(Mandatory)] [string] $SiteUrl,");
        sb.AppendLine("    [Parameter(Mandatory)] [string] $ClientId");
        sb.AppendLine(")");
        sb.AppendLine("$ErrorActionPreference = 'Stop'");
        sb.AppendLine("Connect-PnPOnline -Url $SiteUrl -Interactive -ClientId $ClientId");
        sb.AppendLine();
        sb.AppendLine("function New-RehireList([string] $Title, [string] $Url, [string] $TitleDisplay, [string] $Template = 'GenericList') {");
        sb.AppendLine("    $path = if ($Template -eq 'GenericList') { \"Lists/$Url\" } else { $Url }");
        sb.AppendLine("    $list = Get-PnPList -Identity $path -ErrorAction SilentlyContinue");
        sb.AppendLine("    if (-not $list) { $list = New-PnPList -Title $Title -Url $path -Template $Template }");
        sb.AppendLine("    if ($TitleDisplay) { Set-PnPField -List $list -Identity 'Title' -Values @{ Title = $TitleDisplay } | Out-Null }");
        sb.AppendLine("    return $list");
        sb.AppendLine("}");
        sb.AppendLine();
        var lists = RehireSchema.Lists;
        foreach (var l in lists)
        {
            var title = l.Columns.FirstOrDefault(c => c.Internal == "Title");
            sb.AppendLine($"# ---- {l.Name} ({l.Purpose})");
            sb.AppendLine($"{Var(l)} = New-RehireList -Title {Ps(l.Name)} -Url {Ps(l.InternalName)} -TitleDisplay {Ps(title?.Name ?? "タイトル")}");
            foreach (var c in l.Columns.Where(c => c.Internal is not ("ID" or "Title")))
            {
                if (c.Type == SpType.Lookup)
                {
                    var target = lists.First(o => o.Name == c.LookupList);
                    sb.AppendLine($"$xml = \"<Field Type='Lookup' DisplayName='{c.Name}' Name='{c.Internal}' StaticName='{c.Internal}' List='{{$({Var(target)}.Id)}}' ShowField='Title' />\"");
                    sb.AppendLine($"Add-PnPFieldFromXml -List {Var(l)} -FieldXml $xml | Out-Null");
                }
                else if (c.Type == SpType.Choice)
                    sb.AppendLine($"Add-PnPField -List {Var(l)} -DisplayName {Ps(c.Name)} -InternalName {Ps(c.Internal)} -Type Choice -Choices {string.Join(",", c.Choices!.Select(Ps))} -AddToDefaultView | Out-Null");
                else
                    sb.AppendLine($"Add-PnPField -List {Var(l)} -DisplayName {Ps(c.Name)} -InternalName {Ps(c.Internal)} -Type {PnpType(c.Type)} -AddToDefaultView | Out-Null");
            }
            foreach (var c in l.Columns.Where(c => c.Indexed))
                sb.AppendLine($"Set-PnPField -List {Var(l)} -Identity {Ps(c.Internal)} -Values @{{ Indexed = $true }} | Out-Null");
            foreach (var f in RehireSchema.Fields.Where(f => f.Required && l.Name == "再雇用申請"))
                sb.AppendLine($"Set-PnPField -List {Var(l)} -Identity {Ps(f.Internal)} -Values @{{ Required = $true }} | Out-Null");
            sb.AppendLine();
        }
        foreach (var (name, intern, purpose) in RehireSchema.Libraries)
        {
            sb.AppendLine($"# ---- {name} (ライブラリ: {purpose})");
            sb.AppendLine($"${intern} = New-RehireList -Title {Ps(name)} -Url {Ps(intern)} -TitleDisplay '' -Template DocumentLibrary");
        }
        sb.AppendLine();
        sb.AppendLine("# ---- 版の履歴: 申請は残す (変更前後を確かめる)。部署向けの写しは取らない (非公開にした項目が過去の版に残らないように)");
        sb.AppendLine("Set-PnPList -Identity $RehireApplications -EnableVersioning $true | Out-Null");
        sb.AppendLine("Set-PnPList -Identity $DeptCandidateViews -EnableVersioning $false | Out-Null");
        sb.AppendLine();
        sb.AppendLine("# ---- 権限レベル: 閲覧から「版の表示」を外したもの (写しのリストで部署に付ける)");
        sb.AppendLine("$noVersionRole = '閲覧 (版の表示なし)'");
        sb.AppendLine("if (-not (Get-PnPRoleDefinition -Identity $noVersionRole -ErrorAction SilentlyContinue)) {");
        sb.AppendLine("    Add-PnPRoleDefinition -RoleName $noVersionRole -Clone 'Read' -Exclude ViewVersions | Out-Null");
        sb.AppendLine("}");
        sb.AppendLine();
        sb.AppendLine("# ---- SharePoint グループ");
        foreach (var (g, members) in RehireSchema.Groups)
            sb.AppendLine($"if (-not (Get-PnPGroup -Identity {Ps(g)} -ErrorAction SilentlyContinue)) {{ New-PnPGroup -Title {Ps(g)} -Description {Ps(members)} | Out-Null }}");
        sb.AppendLine();
        sb.AppendLine("# ---- リストの権限 (継承を切り、メンバー・閲覧者のグループを外してから付ける)");
        sb.AppendLine("$members = Get-PnPGroup -AssociatedMemberGroup");
        sb.AppendLine("$visitors = Get-PnPGroup -AssociatedVisitorGroup");
        sb.AppendLine("function Set-RehirePermission($List, [string[]] $ReadGroups, [string[]] $ContributeGroups, [string] $ReadRole = 'Read') {");
        sb.AppendLine("    Set-PnPList -Identity $List -BreakRoleInheritance -CopyRoleAssignments | Out-Null");
        sb.AppendLine("    foreach ($g in @($members, $visitors)) { if ($g) { Set-PnPListPermission -Identity $List -Group $g.Title -RemoveRole 'Edit' -ErrorAction SilentlyContinue; Set-PnPListPermission -Identity $List -Group $g.Title -RemoveRole 'Read' -ErrorAction SilentlyContinue } }");
        sb.AppendLine("    foreach ($g in $ReadGroups) { Set-PnPListPermission -Identity $List -Group $g -AddRole $ReadRole | Out-Null }");
        sb.AppendLine("    foreach ($g in $ContributeGroups) { Set-PnPListPermission -Identity $List -Group $g -AddRole 'Contribute' | Out-Null }");
        sb.AppendLine("}");
        var dept = string.Join(", ", RehireSchema.Depts.Select(d => Ps(RehireSchema.GroupDept(d))));
        var hr = Ps(RehireSchema.GroupHr);
        foreach (var l in lists.Select(l => (l.Name, Var: Var(l))).Concat(RehireSchema.Libraries.Select(x => (x.Name, Var: "$" + x.Internal))))
        {
            var p = RehireSchema.Permissions[l.Name];
            if (p.Everyone == "閲覧")
            {
                sb.AppendLine($"# {l.Name}: 全社員が閲覧 (サイトの権限のまま。全社員をサイトの閲覧者に入れる)");
                continue;
            }
            var contribute = p.Hr == "投稿" ? hr : "";
            var read = p.Hr == "閲覧" ? hr : "";
            if (p.Dept.Contains("閲覧"))
                sb.AppendLine($"# {l.Name}: 部署のグループには、リストではなく行ごとに権限を付ける (フロー)。ここでは働き方支援だけ");
            sb.AppendLine($"Set-RehirePermission -List {l.Var} -ReadGroups @({read}) -ContributeGroups @({contribute})");
        }
        sb.AppendLine($"# 部署のグループ ({dept}) は、行ごとの権限 (フローが付ける) でだけ使う。写しのリストでは $noVersionRole を付ける");
        sb.AppendLine();
        sb.AppendLine("# ---- 初期データ (部署・規程パターン)");
        foreach (var d in RehireSchema.Depts)
            sb.AppendLine($"Add-PnPListItem -List $RehireDepts -Values @{{ Title = {Ps(d)}; Site = {Ps(d == "製造部" ? "工場" : d == "営業部" ? "支店" : "本社")} }} | Out-Null");
        foreach (var p in RehireSchema.Patterns)
            sb.AppendLine($"Add-PnPListItem -List $RehirePatterns -Values @{{ Title = {Ps(p.Name)}; Code = {Ps(p.Code)}; DaysMin = {p.DaysMin}; DaysMax = {p.DaysMax}; Hours = {p.HoursPerDay:0.0}; Months = {p.ContractMonths}; UpperAge = {p.UpperAge}; WageType = {Ps(p.Wage)}; Active = ${(p.Active ? "true" : "false")} }} | Out-Null");
        sb.AppendLine();
        sb.AppendLine("# 公開項目設定の初期値 (働き方支援担当があとで変える)");
        foreach (var f in RehireSchema.Fields)
            sb.AppendLine($"Add-PnPListItem -List $FieldVisibility -Values @{{ Title = {Ps(f.Name)}; Publish = ${(f.DefaultPublish ? "true" : "false")}; Sens = {Ps(f.SensName)}; AppId = 0 }} | Out-Null");
        sb.AppendLine();
        sb.AppendLine($"Write-Host '完了: リスト {lists.Count}・ライブラリ {RehireSchema.Libraries.Count}・グループ {RehireSchema.Groups.Count} を作りました。グループのメンバーとサイトの所有者を設定してください' -ForegroundColor Green");
        return Crlf(sb);
    }

    /*================================================================ 式 */

    public static string ControlsText()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"// {RehireDesign.AppName}: 画面ごとのコントロールの式 (コントロール名.プロパティ: 式)");
        sb.AppendLine("// アプリはリストを読むだけ。保存はフロー (○○.Run) を呼ぶ。");
        foreach (var g in RehireDesign.Controls.GroupBy(c => c.Screen))
        {
            var s = RehireDesign.Screens.FirstOrDefault(x => x.Id == g.Key);
            sb.AppendLine();
            sb.AppendLine($"// ===== {g.Key}{(s is null ? "" : $" {s.Name} ({s.For})")} =====");
            foreach (var c in g)
            {
                sb.AppendLine($"// {c.Type}: {c.Why}");
                sb.AppendLine($"{c.Control}.{c.Property}: {c.Formula}");
            }
        }
        return Crlf(sb);
    }

    public static string FlowsMarkdown(RehireWorld w)
    {
        var flows = RehireFlows.Build(w);
        var sb = new StringBuilder();
        sb.AppendLine($"# {RehireDesign.AppName}: フロー設計 ({flows.Count} 本)");
        sb.AppendLine();
        sb.AppendLine("すべて標準コネクタだけ (E1 の Power Automate for Office 365 の範囲)。要求数はこのアプリのシミュレーターで数えた見込みで、実測ではない。");
        sb.AppendLine();
        sb.AppendLine("- Power Apps から呼ぶフローは「実行のみのユーザー」の設定で、SharePoint はフロー用アカウントの接続、Office 365 Users は呼び出した人の接続にする。");
        sb.AppendLine("- 呼び出した人の役割を「再雇用役割」リストで確かめてから書く。役割が合わなければ断り、理由をアプリに返す。");
        sb.AppendLine("- 機微の値を扱う手順は「セキュリティで保護された入力 / 出力」をオンにする。フローの所有者はフロー用アカウントと働き方支援担当だけ。");
        sb.AppendLine();
        var total = flows.Sum(f => f.PprPerDay);
        sb.AppendLine($"- 1 日の見込み: {total:N0} 要求 (公式の上限 {E1Facts.PprOfficialPerUser:N0} / 人・24 時間)");
        sb.AppendLine();
        foreach (var f in flows)
        {
            sb.AppendLine($"## {f.Name} ({f.Kind})");
            sb.AppendLine();
            sb.AppendLine($"- トリガー: {f.Trigger}");
            sb.AppendLine($"- 目的: {f.Purpose}");
            sb.AppendLine($"- 1 回あたり {f.PprPerRun} 要求 × 1 日 {f.RunsPerDay:0.##} 回");
            sb.AppendLine();
            sb.AppendLine("| # | 手順 | コネクタ | 内容 | 回数 |");
            sb.AppendLine("| --- | --- | --- | --- | --- |");
            var i = 1;
            foreach (var s in f.Steps)
                sb.AppendLine($"| {i++} | {new string('　', s.Depth)}{s.Name} | {s.Connector} | {s.Detail.Replace("|", "\\|")} | {s.Repeat} |");
            sb.AppendLine();
            foreach (var p in f.Points) sb.AppendLine($"- {p}");
            foreach (var x in f.Warnings) sb.AppendLine($"- **注意**: {x}");
            sb.AppendLine();
        }
        return sb.ToString();
    }

    /*================================================================ HTML */

    private static string H(string s) => WebUtility.HtmlEncode(s);

    private static string A(string url, string text) => $"<a href=\"{H(url)}\" target=\"_blank\" rel=\"noopener\">{H(text)}</a>";

    private static string Head(string title) => $$"""
        <!DOCTYPE html>
        <html lang="ja"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
        <title>{{H(title)}}</title>
        <style>
        body{font-family:"Yu Gothic UI","Meiryo",sans-serif;margin:0;background:#f5f5f5;color:#222;line-height:1.7}
        main{max-width:1100px;margin:0 auto;padding:24px 16px;background:#fff}
        h1{color:#0f6cbd;border-bottom:3px solid #0f6cbd;padding-bottom:6px}
        h2{color:#0f6cbd;border-left:6px solid #0f6cbd;padding-left:8px;margin-top:32px}
        table{border-collapse:collapse;width:100%;font-size:14px;margin:8px 0}
        th,td{border:1px solid #ccc;padding:4px 6px;vertical-align:top}
        th{background:#eef4fb;text-align:left}
        .ok{color:#107c10;font-weight:bold}.ng{color:#a4262c;font-weight:bold}.warn{color:#ca5010;font-weight:bold}
        .note{background:#fff8e1;border-left:4px solid #ca5010;padding:6px 10px}
        .num{text-align:right}
        code{background:#f3f2f1;padding:0 3px}
        </style></head><body><main>
        <h1>{{H(title)}}</h1>

        """;

    private static string VerdictCell(Verdict v) => v switch
    {
        Verdict.Ok => "<td class=\"ok\">E1 で可</td>",
        Verdict.Alternative => "<td class=\"warn\">代替で可</td>",
        Verdict.No => "<td class=\"ng\">不可</td>",
        _ => "<td class=\"warn\">要確認</td>",
    };

    private static void LimitsTable(StringBuilder sb)
    {
        sb.Append("<table><tr><th>事柄</th><th>判定</th><th>仕様</th><th>この設計での扱い</th><th>出典</th></tr>");
        foreach (var l in RehireFacts.Limits)
            sb.Append($"<tr><td>{H(l.Topic)}</td>{VerdictCell(l.Verdict)}<td>{H(l.Detail)}</td><td>{H(l.Instead)}</td><td>{A(l.Source, "Learn")}</td></tr>");
        sb.Append("</table>");
    }

    public static string PermissionHtml(RehireWorld w)
    {
        var sb = new StringBuilder(Head($"{RehireDesign.AppName} 権限設計書 (E1)"));
        sb.Append("<p>人事の情報を扱うため、権限は「アプリで隠す」ではなく SharePoint の権限で守ります。SharePoint には列ごとの権限が無いので、部署に見せてよい項目だけを写したリストを作り、その行にだけ部署の権限を付けます。書き込みはすべてフロー (フロー用アカウント) が、呼び出した人の役割を確かめてから行います。</p>");
        sb.Append("<p class=\"note\">この設計書の件数は、作者の PC の模型 (題材の申請 " + w.Applications.Count + " 件) で数えたもので、実際のテナントで測ったものではありません。</p>");

        sb.Append("<h2>1. 役割</h2><table><tr><th>役割</th><th>見られるもの</th><th>できること</th></tr>");
        sb.Append("<tr><td>働き方支援担当</td><td>すべて (申請の全項目・募集・調整・条件・合意・連絡・監査)</td><td>提示・条件の提示・最終承認・公開項目の設定・働きかけ</td></tr>");
        sb.Append("<tr><td>受入部署の担当者</td><td>自部署の募集と、自部署に提示された候補の写し (公開項目だけ)・その調整の状態</td><td>募集の登録・候補への承認 / 否認 (理由は必須)</td></tr>");
        sb.Append("<tr><td>再雇用希望者</td><td>自分の申請・提示された雇用条件・合意の履歴・契約書だけ。他人のものは一切読めない</td><td>申請・雇用条件への合意 / 否認</td></tr></table>");

        sb.Append("<h2>2. リストごとの権限 (推奨の設計)</h2><table><tr><th>リスト</th><th>全社員</th><th>希望者</th><th>受入部署</th><th>働き方支援</th><th>メモ</th></tr>");
        foreach (var (name, p) in RehireSchema.Permissions)
            sb.Append($"<tr><td>{H(name)}</td><td>{H(p.Everyone)}</td><td>{H(p.Applicant)}</td><td>{H(p.Dept)}</td><td>{H(p.Hr)}</td><td>{H(p.Note)}</td></tr>");
        sb.Append("</table><p>書き込み: どの役割もリストへの直接の書き込みはできません (働き方支援担当の公開項目設定と様式を除く)。保存はアプリ → フロー → フロー用アカウントの順で行います。</p>");

        sb.Append("<h2>3. SharePoint グループと権限レベル</h2><ul>");
        foreach (var (g, m) in RehireSchema.Groups) sb.Append($"<li><b>{H(g)}</b>: {H(m)}</li>");
        sb.Append("<li><b>閲覧 (版の表示なし)</b>: 閲覧から「版の表示」を外した独自の権限レベル。写しのリストで部署に付ける</li>");
        sb.Append($"<li><b>{H(RehireSchema.ServiceAccount)}</b>: サイトの所有者。フローの SharePoint の接続に使う</li></ul>");

        sb.Append("<h2>4. 設計の比べ方 (模型で全員 × 全リスト × 全行 × 全項目を調べた結果)</h2>");
        sb.Append("<p>「漏れ」= 本来読めてはいけないのに、リストを直接開けば読めてしまう (申請・項目) の組の数。</p><table><tr><th>設計</th><th>内容</th><th class=\"num\">希望者</th><th class=\"num\">受入部署</th><th class=\"num\">働き方支援</th><th class=\"num\">合計</th></tr>");
        foreach (var d in Enum.GetValues<SecurityDesign>())
        {
            var all = RehireSecurity.CheckAll(w, d);
            int Sum(RRole r) => all.Where(a => a.User.Role == r).Sum(a => a.Leaks.Count);
            var total = all.Sum(a => a.Leaks.Count);
            sb.Append($"<tr><td>{H(RehireSecurity.DesignName(d))}</td><td>{H(RehireSecurity.DesignNote(d))}</td><td class=\"num\">{Sum(RRole.Applicant):N0}</td><td class=\"num\">{Sum(RRole.Dept):N0}</td><td class=\"num\">{Sum(RRole.Hr):N0}</td><td class=\"num {(total == 0 ? "ok" : "ng")}\">{total:N0}</td></tr>");
        }
        var missing = w.Users.Sum(u => RehireSecurity.Missing(w, u).Count);
        sb.Append($"</table><p>推奨の設計で、本来読めるはずなのに読めない組 (足りない権限): <b>{missing}</b> 件。</p>");

        sb.Append("<h2>5. 行ごとの固有の権限の数</h2><table><tr><th>リスト</th><th class=\"num\">今の件数</th></tr>");
        foreach (var (l, n) in RehireSecurity.UniqueScopes(w)) sb.Append($"<tr><td>{H(l)}</td><td class=\"num\">{n:N0}</td></tr>");
        sb.Append($"</table><p>1 リストあたり推奨 {E1Facts.UniquePermsRecommended:N0} まで (サポートは {E1Facts.UniquePermsSupported:N0} まで)。年 80 件の申請なら届くのは約 {RehireSecurity.YearsToLimit(w, 80):0} 年後で当面は内側ですが、権限の点検と一覧の件数を小さく保つため、完了した年度の行は年度のリストへ移す (アーカイブ) 運用を入れます ({A(E1Facts.SpLimits, "SharePoint の制限")})。</p>");

        sb.Append("<h2>6. 項目と部署への公開 (初期値)</h2><table><tr><th>項目</th><th>区分</th><th>必須</th><th>部署へ公開</th><th>メモ</th></tr>");
        foreach (var f in RehireSchema.Fields)
            sb.Append($"<tr><td>{H(f.Name)}</td><td>{H(f.SensName)}</td><td>{(f.Required ? "必須" : "")}</td><td class=\"{(f.DefaultPublish ? "ok" : "ng")}\">{(f.DefaultPublish ? "公開" : "非公開")}</td><td>{H(f.Note)}</td></tr>");
        sb.Append("</table><p>機微の項目を公開するときは理由 (本人の同意など) が必須で、変更は監査ログに残ります。申請ごとに追加で非公開にもできます。</p>");

        sb.Append("<h2>7. 状態の遷移と、できる人</h2><table><tr><th>操作</th><th>前の状態</th><th>後の状態</th><th>できる人</th></tr>");
        foreach (var t in RehireWorld.Transitions)
            sb.Append($"<tr><td>{H(t.Action)}</td><td>{H(string.Join("・", t.From))}</td><td>{H(t.To)}</td><td>{H(RRoleText.Name(t.Actor))}{(t.Actor == RRole.Hr ? "" : " (自分の対象だけ)")}</td></tr>");
        sb.Append("</table>");

        sb.Append("<h2>8. 仕様上できないこと・注意</h2>");
        LimitsTable(sb);
        sb.Append("</main></body></html>");
        return sb.ToString();
    }

    public static string EstimateHtml(RehireWorld w)
    {
        var sb = new StringBuilder(Head($"{RehireDesign.AppName} 移行と見積の資料 (E1)"));
        sb.Append("<p>今は別のノーコードツールで動いている再雇用支援の業務を、Office 365 E1 の範囲 (Power Apps・Power Automate・SharePoint リスト) に移すときに、何をいくつ作るのか・使い方がどう変わるのかをまとめた資料です。開発は専門のベンダーに頼む前提で、見積を取るときのイメージを持つために使います。</p>");
        sb.Append("<p class=\"note\">金額・人日は入れていません (ベンダーの見積で決まります)。個数はこの設計を作者の PC の模型で組んだ数で、実際のテナントでは動かしていません。現行ツールの機能は製品によって違うので、「現行」の欄は一般的な想定です。</p>");

        sb.Append("<h2>1. 前提と制約</h2><ul>");
        foreach (var s in new[]
        {
            "E1 のライセンスの範囲内だけで作る (プレミアムのコネクタ・Dataverse・AI Builder は使わない)。",
            "使う部品は Power Apps (キャンバスアプリ)・Power Automate (クラウドフロー)・SharePoint リストの 3 つ。補助に Office 365 Outlook・Office 365 Users・Approvals・OneDrive for Business (いずれも標準)。",
            "Teams は活用を検討したが、今は別のコミュニケーションツールを使っているので構成から外す (通知はメール)。導入が進んだら、承認と通知を Teams に足せる (コネクタは標準)。",
            "人事の情報なので、権限は SharePoint の権限で守り、アプリで隠すことには頼らない。",
        })
            sb.Append($"<li>{H(s)}</li>");
        sb.Append("</ul>");

        sb.Append("<h2>2. 作るものと個数</h2><table><tr><th>区分</th><th>作るもの</th><th class=\"num\">個数</th><th>難しさ</th><th>内容</th><th>見積で確かめること</th></tr>");
        foreach (var d in RehireEstimate.Deliverables(w))
            sb.Append($"<tr><td>{H(d.Category)}</td><td>{H(d.Item)}</td><td class=\"num\">{d.Count} {H(d.Unit)}</td><td>{H(d.Size)}</td><td>{H(d.Detail)}</td><td>{H(d.AskVendor)}</td></tr>");
        sb.Append("</table><p>難しさ: S = 設定や短い式が中心、M = 画面やフローの作り込みがある、L = 権限・状態の遷移・複数のリストにまたがる処理がある。</p>");

        sb.Append("<h2>3. 画面</h2><table><tr><th>画面</th><th>使う人</th><th>内容</th><th>リスト</th><th>フロー</th><th>難しさ</th></tr>");
        foreach (var s in RehireDesign.Screens)
            sb.Append($"<tr><td>{H(s.Name)} <code>{H(s.Id)}</code></td><td>{H(s.For)}</td><td>{H(s.Purpose)}</td><td>{H(string.Join("・", s.Lists))}</td><td>{H(string.Join("・", s.Flows))}</td><td>{H(s.Size)}</td></tr>");
        sb.Append("</table>");

        var flows = RehireFlows.Build(w);
        sb.Append("<h2>4. フロー</h2><table><tr><th>フロー</th><th>種類</th><th>トリガー</th><th class=\"num\">手順</th><th class=\"num\">1 回の要求</th><th class=\"num\">1 日</th></tr>");
        foreach (var f in flows)
            sb.Append($"<tr><td>{H(f.Name)}</td><td>{H(f.Kind)}</td><td>{H(f.Trigger)}</td><td class=\"num\">{f.Steps.Count}</td><td class=\"num\">{f.PprPerRun}</td><td class=\"num\">{f.PprPerDay:N0}</td></tr>");
        sb.Append($"</table><p>1 日の見込みの合計 {flows.Sum(f => f.PprPerDay):N0} 要求。Office 365 ライセンスの上限は 1 人 24 時間 {E1Facts.PprOfficialPerUser:N0} です ({A(E1Facts.Requests, "要求の制限")})。定年の到達が年度末に集まる場合でも、件数は数十倍にはならない見込みです。</p>");

        sb.Append("<h2>5. 現行ツールから何が変わるか</h2><table><tr><th>観点</th><th>現行 (一般的な想定)</th><th>E1 での形</th><th>利用者の使い方の変化</th><th>見積への影響</th></tr>");
        foreach (var c in RehireEstimate.Changes)
            sb.Append($"<tr><td>{H(c.Topic)}</td><td>{H(c.Current)}</td><td>{H(c.NewWay)}</td><td>{H(c.UserImpact)}</td><td>{H(c.EstimateImpact)}</td></tr>");
        sb.Append("</table>");

        sb.Append("<h2>6. 要件との対応 (網羅の確認)</h2><table><tr><th>#</th><th>要件</th><th>判定</th><th>画面</th><th>フロー</th><th>リスト</th><th>メモ</th></tr>");
        var flowName = flows.ToDictionary(f => f.Id, f => f.Name);
        var screenName = RehireDesign.Screens.ToDictionary(s => s.Id, s => s.Name);
        foreach (var r in RehireEstimate.Requirements)
            sb.Append($"<tr><td>{r.No}</td><td>{H(r.Text)}</td>{VerdictCell(r.Verdict)}<td>{H(string.Join("・", r.Screens.Select(s => screenName[s])))}</td><td>{H(string.Join("・", r.Flows.Select(f => flowName[f])))}</td><td>{H(string.Join("・", r.Lists))}</td><td>{H(r.Note)}</td></tr>");
        var dangling = RehireEstimate.Dangling(w);
        sb.Append($"</table><p>要件の表が指す画面・フロー・リストが設計の中に無いもの: <b>{dangling.Count}</b> 件。</p>");

        sb.Append("<h2>7. 仕様上できないこと・代わりのやり方</h2>");
        LimitsTable(sb);

        var tests = RehireEstimate.TestPoints(w);
        sb.Append("<h2>8. テストの観点 (件数)</h2><table><tr><th>区分</th><th class=\"num\">件数</th><th>例</th></tr>");
        foreach (var g in tests.GroupBy(t => t.Area))
            sb.Append($"<tr><td>{H(g.Key)}</td><td class=\"num\">{g.Count()}</td><td>{H(g.First().Point)} → {H(g.First().Expect)}</td></tr>");
        sb.Append("</table><p>一覧は <code>18_再雇用_テスト観点.csv</code> にあります。</p>");

        sb.Append("<p class=\"note\">作るものを減らして手作業で補う「標準」「ミニマム」の構成案は <code>19_再雇用_構成案の比較.html</code> にあります。見積が高くなりすぎる場合は、ミニマムから始めて段階的に足す進め方も選べます。</p>");
        sb.Append("<h2>9. 見積を頼むときに伝えること・確かめること</h2><ul>");
        foreach (var s in new[]
        {
            "この資料の「作るもの」の表と、権限設計書 (15_再雇用_権限設計書.html) を渡す。",
            "現行ツールの画面の写しと、項目の一覧 (型・必須・選択肢) を渡す。",
            "移すデータの件数と、履歴 (過去の経過・合意) を移すかどうか。",
            "契約書の様式 (今の書面) と、どこまで同じ体裁にするか。",
            "検証用のサイト・環境の用意を誰が行うか (テナントの管理者の作業を含む)。",
            "受入れテストに使うデータ (人事の実データは使わず、架空のデータで行うか)。",
            "リリース後の運用 (公開項目の変更・年度の切替・担当者の異動・権限の点検) を誰が行うか。",
        })
            sb.Append($"<li>{H(s)}</li>");
        sb.Append("</ul><h2>出典</h2><ul>");
        foreach (var (u, t) in new[]
        {
            (E1Facts.PlansCsv, "Microsoft: ライセンスのサービスプラン一覧 (CSV)"), (E1Facts.PaFaq, "Power Automate licensing FAQ"), (E1Facts.AppsFaq, "Power Apps licensing FAQs"),
            (E1Facts.Requests, "Requests limits and allocations"), (E1Facts.FlowLimits, "Limits of automated, scheduled, and instant flows"),
            (E1Facts.SpDelegation, "Connect to SharePoint from a canvas app"), (RehireFacts.PermLevels, "Understanding permission levels in SharePoint"),
            (RehireFacts.OneDrive, "OneDrive for Business connector"), (RehireFacts.Convert, "Convert to other formats (Microsoft Graph)"), (RehireFacts.WordOnline, "Word Online (Business) connector"),
            (RehireFacts.PdfFunction, "PDF function (experimental)"), (RehireFacts.Outlook, "Office 365 Outlook connector"), (RehireFacts.Users, "Office 365 Users connector"),
            (RehireFacts.ESign, "Overview of SharePoint eSignature"), (E1Facts.SpLimits, "SharePoint limits"),
        })
            sb.Append($"<li>{A(u, t)}</li>");
        sb.Append("</ul></main></body></html>");
        return sb.ToString();
    }

    public static string PlansHtml(RehireWorld w, int appsPerYear = 80)
    {
        var plans = RehirePlans.All(w, appsPerYear);
        var sb = new StringBuilder(Head($"{RehireDesign.AppName} 構成案の比較 (推奨・標準・ミニマム)"));
        sb.Append("<p>見積が高くなりすぎて導入そのものが見送られないよう、作るものを減らし、その分を働き方支援担当の手作業で補う構成案を並べました。開発を頼む範囲と、社内で手で回す範囲の分け方を決めるための資料です。</p>");
        sb.Append($"<p class=\"note\">どの案でも<b>権限の守り方は変えません</b> (列単位の権限は無い → 写し・行の固有の権限・書き込みはフロー)。手作業に「人が権限を付ける」作業は入れません (付け忘れ・付け間違いがそのまま漏れになるため)。手作業の分数は目安の仮定で、年 {appsPerYear} 件の申請として数えています。金額・人日は入れていません。</p>");

        sb.Append("<h2>1. 3 つの案</h2><table><tr><th>案</th><th>内容</th><th>守り方 (模型の漏れ)</th></tr>");
        foreach (var p in plans)
        {
            var leaks = RehireSecurity.CheckAll(w, p.Security).Sum(r => r.Leaks.Count);
            sb.Append($"<tr><td><b>{H(p.Name)}</b></td><td>{H(p.Summary)}</td><td class=\"{(leaks == 0 ? "ok" : "ng")}\">{H(RehireSecurity.DesignName(p.Security))}: 漏れ {leaks}</td></tr>");
        }
        sb.Append("</table>");

        sb.Append("<h2>2. 作るものの個数</h2><table><tr><th>作るもの</th>");
        foreach (var p in plans) sb.Append($"<th class=\"num\">{H(p.Name)}</th>");
        sb.Append("</tr>");
        foreach (var (item, unit, counts) in RehirePlans.Compare(w, appsPerYear))
        {
            sb.Append($"<tr><td>{H(item)}</td>");
            foreach (var n in counts) sb.Append($"<td class=\"num\">{n} {H(unit)}</td>");
            sb.Append("</tr>");
        }
        sb.Append("<tr><td><b>働き方支援担当の手作業 (年・目安)</b></td>");
        foreach (var p in plans) sb.Append($"<td class=\"num\"><b>約 {p.ManualHoursPerYear:0} 時間</b></td>");
        sb.Append("</tr></table>");

        sb.Append("<h2>3. 要件ごとの満たし方</h2><table><tr><th>#</th><th>要件</th>");
        foreach (var p in plans) sb.Append($"<th>{H(p.Name)}</th>");
        sb.Append("</tr>");
        foreach (var r in RehireEstimate.Requirements)
        {
            sb.Append($"<tr><td>{r.No}</td><td>{H(r.Text)}</td>");
            foreach (var p in plans)
            {
                var pr = p.Requirements.First(x => x.No == r.No);
                var cls = pr.Verdict switch { Verdict.Ok => "ok", Verdict.No => "ng", _ => "warn" };
                sb.Append($"<td><span class=\"{cls}\">{H(RehireFacts.VerdictText(pr.Verdict))}</span><br>{H(pr.How)}</td>");
            }
            sb.Append("</tr>");
        }
        sb.Append("</table><p>どの案も「不可」になる要件はありません。標準・ミニマムの「代替で可」は、Forms・承認のメール・リストのビュー・手作業で同じ目的を満たすものです。</p>");

        foreach (var p in plans.Where(p => p.Kind != PlanKind.Full))
        {
            sb.Append($"<h2>4-{(int)p.Kind}. {H(p.Name)}: 手作業</h2><table><tr><th>作業</th><th>やり方</th><th class=\"num\">1 回 (目安)</th><th class=\"num\">年の回数</th><th class=\"num\">年の時間</th><th>起きやすいこと</th><th>防ぎ方</th></tr>");
            foreach (var m in p.Manual)
                sb.Append($"<tr><td>{H(m.Name)}</td><td>{H(m.How)}</td><td class=\"num\">{m.Minutes:0} 分</td><td class=\"num\">{m.PerYear:0}</td><td class=\"num\">{m.HoursPerYear:0.0}</td><td>{H(m.Risk)}</td><td>{H(m.Guard)}</td></tr>");
            sb.Append($"<tr><td colspan=\"4\"><b>合計</b></td><td class=\"num\"><b>{p.ManualHoursPerYear:0.0}</b></td><td colspan=\"2\"></td></tr></table>");
            var extra = new List<string>();
            if (p.Forms.Count > 0) extra.Add("Forms: " + string.Join("・", p.Forms));
            if (p.Views.Count > 0) extra.Add("リストのビュー: " + string.Join(" / ", p.Views));
            if (p.Screens.Count > 0) extra.Add("アプリの画面: " + string.Join("・", p.Screens.Select(id => RehireDesign.Screens.First(x => x.Id == id).Name)));
            sb.Append($"<p>{H(string.Join("。", extra))}。</p><p>気をつけること:</p><ul>");
            foreach (var r in p.Risks) sb.Append($"<li>{H(r)}</li>");
            sb.Append("</ul>");
        }

        sb.Append("<h2>5. 標準・ミニマムのフロー</h2>");
        foreach (var f in plans.Where(p => p.Kind != PlanKind.Full).SelectMany(p => p.Flows).DistinctBy(f => f.Id + f.Name))
        {
            var used = string.Join("・", plans.Where(p => p.Flows.Any(x => x.Id == f.Id && x.Name == f.Name)).Select(p => p.Name));
            sb.Append($"<h3>{H(f.Name)} ({H(f.Kind)}) — {H(used)}</h3><p>{H(f.Trigger)}。{H(f.Purpose)}</p><table><tr><th>#</th><th>手順</th><th>コネクタ</th><th>内容</th></tr>");
            var i = 1;
            foreach (var st in f.Steps) sb.Append($"<tr><td>{i++}</td><td>{H(st.Name)}</td><td>{H(st.Connector)}</td><td>{H(st.Detail)}</td></tr>");
            sb.Append("</table><ul>");
            foreach (var pt in f.Points) sb.Append($"<li>{H(pt)}</li>");
            sb.Append("</ul>");
        }
        var std = plans.All(p => RehireFlows.ConnectorTiers(p.Flows).All(c => c.Tier == Tier.Standard));
        sb.Append($"<p>コネクタ: どの案も標準だけ ({(std ? "確認済み" : "要確認あり")})。Forms のコネクタは Power Automate だけで使えます。</p>");

        sb.Append("<h2>6. 段階的に足す進め方</h2><p>リストの形と権限の設計は 3 案で共通です。ミニマムから始めても、標準・推奨へ足すときにリストを作り直す必要はありません (見積を段階ごとに分けて頼めます)。</p><table><tr><th>段階</th><th>足すもの</th></tr>");
        foreach (var (step, add) in RehirePlans.Upgrade) sb.Append($"<tr><td>{H(step)}</td><td>{H(add)}</td></tr>");
        sb.Append("</table>");

        sb.Append("<h2>7. 判断の目安</h2><ul>");
        foreach (var x in new[]
        {
            "見積がミニマムの範囲で収まるか → 収まるなら、まずミニマムで始めて運用を固める。",
            "手作業の時間 (年) を、働き方支援担当の人数と繁忙期 (定年の到達が集まる時期) で受け止められるか。",
            "希望者・受入部署に「アプリで状況を見たい」という要望がどれだけ強いか (強ければ推奨の画面を足す)。",
            "契約書の手作業 (転記) の誤りを 2 人で確かめる体制が取れるか (取れなければ標準の契約書フローを足す)。",
        })
            sb.Append($"<li>{H(x)}</li>");
        sb.Append($"</ul><h2>出典</h2><ul><li>{A(RehireFacts.SpConnector, "SharePoint connector (For a selected item)")}</li><li>{A(RehirePlans.FormsSource, "Microsoft Forms connector")}</li><li>{A(RehireFacts.Approvals, "Approvals connector")}</li><li>{A(RehireFacts.PermLevels, "Understanding permission levels in SharePoint")}</li><li>{A(E1Facts.PlansCsv, "ライセンスのサービスプラン一覧 (CSV)")}</li></ul>");
        sb.Append("</main></body></html>");
        return sb.ToString();
    }

    public static string TestCsv(RehireWorld w)
    {
        var sb = new StringBuilder();
        sb.AppendLine("番号,区分,観点,期待する結果,結果,確かめた人,日付");
        var i = 1;
        static string Q(string s) => "\"" + s.Replace("\"", "\"\"") + "\"";
        foreach (var t in RehireEstimate.TestPoints(w))
            sb.AppendLine($"{i++},{Q(t.Area)},{Q(t.Point)},{Q(t.Expect)},,,");
        return Crlf(sb);
    }
}
