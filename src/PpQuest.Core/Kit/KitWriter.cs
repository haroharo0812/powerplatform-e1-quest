using System.Net;
using System.Text;
using PpQuest.Core.Fx;
using PpQuest.Core.Knowledge;
using PpQuest.Core.Sim;

namespace PpQuest.Core.Kit;

/// <summary>式 1 つの確認結果。</summary>
public sealed record LintItem(string Where, string Formula, string? SyntaxError, IReadOnlyList<string> UnknownFunctions, IReadOnlyList<DelegationIssue> Delegation)
{
    public bool Ok => SyntaxError is null && UnknownFunctions.Count == 0 && Delegation.Count == 0;
}

/// <summary>
/// 「構築キット」を書き出す: SharePoint リストを作る PnP.PowerShell・App.Formulas・各コントロールの式・フロー設計・構築手順書 (HTML)。
/// どれも実際のテナントでは動かしていない (構文と委任はこのアプリの模型で確かめた)。
/// </summary>
public static class KitWriter
{
    public static IReadOnlyList<LintItem> Lint(SampleData d)
    {
        var list = new List<LintItem>();
        foreach (var b in SafeFormulas())
            list.Add(Check("App.Formulas: " + b.Name, b.Source, b.Body, d));
        foreach (var c in AppDesign.Controls)
        {
            FxNode? node = null;
            string? err = null;
            try { node = FxParser.Parse(c.Formula); }
            catch (FxSyntaxException ex) { err = ex.Message; }
            list.Add(node is null ? new LintItem($"{c.Control}.{c.Property}", c.Formula, err, [], []) : Check($"{c.Control}.{c.Property}", c.Formula, node, d));
        }
        return list;
    }

    private static IEnumerable<FxBinding> SafeFormulas()
    {
        IReadOnlyList<FxBinding> bs;
        try { bs = FxParser.ParseFormulas(AppDesign.AppFormulas); }
        catch (FxSyntaxException ex) { bs = [new FxBinding("(構文エラー)", new StrNode(ex.Message), ex.Message)]; }
        return bs;
    }

    private static LintItem Check(string where, string formula, FxNode node, SampleData d)
    {
        var known = AppDesign.KnownFunctions;
        var udf = SafeFormulas().Where(b => b.Name.Contains('(')).Select(b => b.Name[..b.Name.IndexOf('(')].Trim()).ToHashSet();
        var unknown = FxParser.Functions(node).Where(f => !known.Contains(f) && !udf.Contains(f) && !FxEvaluator.Supported.Contains(f) && !f.EndsWith(".Run", StringComparison.Ordinal)).Distinct().ToList();
        var rep = Delegation.AnalyzeSharePoint(node, d.List);
        return new LintItem(where, formula, null, unknown, rep.Issues);
    }

    public static IReadOnlyList<string> Write(string dir, SampleData d)
    {
        Directory.CreateDirectory(dir);
        var files = new List<(string Name, string Text, bool Bom)>
        {
            ("01_SharePointリスト作成.ps1", ListScript(d), true),
            ("02_App.Formulas.txt", AppDesign.AppFormulas.Replace("\n", "\r\n"), true),
            ("03_コントロールの式.txt", ControlsText(), true),
            ("04_フロー設計.md", FlowsMarkdown(d), false),
            ("05_構築手順書.html", GuideHtml(d), false),
        };
        var paths = new List<string>();
        // 再雇用支援シナリオのキット (11〜18) も同じフォルダに書く
        foreach (var f in Rehire.RehireKit.Files(Rehire.RehireData.Build())) files.Add(f);
        foreach (var (name, text, bom) in files)
        {
            var p = Path.Combine(dir, name);
            File.WriteAllText(p, text, new UTF8Encoding(bom));
            paths.Add(p);
        }
        return paths;
    }

    /*================================================================ 01 PnP.PowerShell */

    private static string PnpType(SpType t) => t switch
    {
        SpType.Text => "Text",
        SpType.Note => "Note",
        SpType.Number => "Number",
        SpType.Currency => "Currency",
        SpType.DateTime => "DateTime",
        SpType.Boolean => "Boolean",
        SpType.Choice => "Choice",
        SpType.Person => "User",
        _ => "Text",
    };

    private static string Ps(string s) => "'" + s.Replace("'", "''") + "'";

    public static string ListScript(SampleData d)
    {
        var sb = new StringBuilder();
        sb.AppendLine("#requires -Modules PnP.PowerShell");
        sb.AppendLine("<#");
        sb.AppendLine("  社内依頼ポータル の SharePoint リストを作る (PnP.PowerShell)。");
        sb.AppendLine("  ・PnP.PowerShell で接続するには、自分のテナントに登録したアプリ (Microsoft Entra ID) の ClientId が要る。");
        sb.AppendLine("  ・列は英数字の内部名で作り、表示名を日本語にする (内部名が文字化けした長い名前になるのを避ける)。");
        sb.AppendLine("  ・このスクリプトは作者の PC では実行していない (PowerShell の構文だけ確かめた)。まず検証用のサイトで試すこと。");
        sb.AppendLine("#>");
        sb.AppendLine("param(");
        sb.AppendLine("    [Parameter(Mandatory)] [string] $SiteUrl,");
        sb.AppendLine("    [Parameter(Mandatory)] [string] $ClientId");
        sb.AppendLine(")");
        sb.AppendLine("$ErrorActionPreference = 'Stop'");
        sb.AppendLine("Connect-PnPOnline -Url $SiteUrl -Interactive -ClientId $ClientId");
        sb.AppendLine();
        sb.AppendLine("function New-QuestList([string] $Title, [string] $Url, [string] $TitleDisplay) {");
        sb.AppendLine("    $list = Get-PnPList -Identity \"Lists/$Url\" -ErrorAction SilentlyContinue");
        sb.AppendLine("    if (-not $list) { $list = New-PnPList -Title $Title -Url \"Lists/$Url\" -Template GenericList -OnQuickLaunch }");
        sb.AppendLine("    Set-PnPField -List $list -Identity 'Title' -Values @{ Title = $TitleDisplay } | Out-Null");
        sb.AppendLine("    return $list");
        sb.AppendLine("}");
        sb.AppendLine();
        var order = new[] { d.Departments, d.AppRoles, d.Requests, d.WorkLogs, d.AuditLog, d.Settings };
        foreach (var l in order)
        {
            var v = "$" + l.InternalName;
            var title = l.Columns.First(c => c.Internal == "Title");
            sb.AppendLine($"# ---- {l.Name} ({l.Purpose})");
            sb.AppendLine($"{v} = New-QuestList -Title {Ps(l.Name)} -Url {Ps(l.InternalName)} -TitleDisplay {Ps(title.Name)}");
            foreach (var c in l.Columns.Where(c => c.Internal is not ("ID" or "Title" or "Created")))
            {
                if (c.Type == SpType.Lookup)
                {
                    var target = order.First(o => o.Name == c.LookupList);
                    sb.AppendLine($"$xml = \"<Field Type='Lookup' DisplayName='{c.Name}' Name='{c.Internal}' StaticName='{c.Internal}' List='{{$(${target.InternalName}.Id)}}' ShowField='Title' />\"");
                    sb.AppendLine($"Add-PnPFieldFromXml -List {v} -FieldXml $xml | Out-Null");
                }
                else if (c.Type == SpType.Choice)
                {
                    sb.AppendLine($"Add-PnPField -List {v} -DisplayName {Ps(c.Name)} -InternalName {Ps(c.Internal)} -Type Choice -Choices {string.Join(",", c.Choices!.Select(Ps))} -AddToDefaultView | Out-Null");
                }
                else
                {
                    sb.AppendLine($"Add-PnPField -List {v} -DisplayName {Ps(c.Name)} -InternalName {Ps(c.Internal)} -Type {PnpType(c.Type)} -AddToDefaultView | Out-Null");
                }
            }
            foreach (var c in l.Columns.Where(c => c.Indexed))
                sb.AppendLine($"Set-PnPField -List {v} -Identity {Ps(c.Internal)} -Values @{{ Indexed = $true }} | Out-Null");
            sb.AppendLine();
        }
        sb.AppendLine("# 依頼は版の履歴を残す (フローで「変更前後」を比べるため)");
        sb.AppendLine("Set-PnPList -Identity $Requests -EnableVersioning $true | Out-Null");
        sb.AppendLine();
        sb.AppendLine("# ---- 初期データ (部署・設定)。ユーザー列 (部長) は自分のテナントの人で後から入れる");
        foreach (var r in d.Departments.Items)
            sb.AppendLine($"Add-PnPListItem -List $Departments -Values @{{ Title = {Ps((string)r["部署名"]!)}; Site = {Ps(((ChoiceValue)r["拠点"]!).Value)} }} | Out-Null");
        foreach (var r in d.Settings.Items)
            sb.AppendLine($"Add-PnPListItem -List $AppSettings -Values @{{ Title = {Ps((string)r["キー"]!)}; Value = {Ps((string)r["値"]!)} }} | Out-Null");
        sb.AppendLine();
        sb.AppendLine("# 権限リストは自分のテナントの人で入れる (例)");
        sb.AppendLine("# Add-PnPListItem -List $AppRoles -Values @{ Title = '佐藤 一郎'; Mail = 'sato@contoso.example'; Role = '管理者'; Dept = 6 }");
        sb.AppendLine("Write-Host '完了: 6 つのリストを作りました' -ForegroundColor Green");
        return sb.ToString().Replace("\n", "\r\n").Replace("\r\r\n", "\r\n");
    }

    /*================================================================ 03 コントロール */

    public static string ControlsText()
    {
        var sb = new StringBuilder();
        sb.AppendLine("// 社内依頼ポータル: 画面ごとのコントロールの式 (コントロール名.プロパティ: 式)");
        foreach (var g in AppDesign.Controls.GroupBy(c => c.Screen))
        {
            sb.AppendLine();
            sb.AppendLine($"// ===== {g.Key} =====");
            foreach (var c in g)
            {
                sb.AppendLine($"// {c.Type}: {c.Why}");
                sb.AppendLine($"{c.Control}.{c.Property}: {c.Formula}");
            }
        }
        return sb.ToString().Replace("\n", "\r\n").Replace("\r\r\n", "\r\n");
    }

    /*================================================================ 04 フロー */

    public static string FlowsMarkdown(SampleData d)
    {
        var flows = FlowSim.Build(d);
        var sb = new StringBuilder();
        sb.AppendLine("# 社内依頼ポータル: フロー設計");
        sb.AppendLine();
        sb.AppendLine("すべて標準コネクタだけ (E1 の Power Automate for Office 365 の範囲)。要求数はこのアプリのシミュレーターで数えた見込みで、実測ではない。");
        sb.AppendLine();
        var (total, official, transition) = FlowSim.Daily(flows);
        sb.AppendLine($"- 1 日の見込み: {total:N0} 要求 (公式の上限 {official:N0} / 人・24 時間、移行期間中の適用 {transition:N0} / フロー)");
        sb.AppendLine();
        foreach (var f in flows)
        {
            sb.AppendLine($"## {f.Name} ({f.Kind})");
            sb.AppendLine();
            sb.AppendLine($"- トリガー: {f.Trigger}");
            sb.AppendLine($"- 目的: {f.Purpose}");
            sb.AppendLine($"- 1 回あたり {f.PprPerRun} 要求 × 1 日 {f.RunsPerDay:0.#} 回");
            sb.AppendLine();
            sb.AppendLine("| # | 手順 | コネクタ | 内容 | 回数 |");
            sb.AppendLine("| --- | --- | --- | --- | --- |");
            var i = 1;
            foreach (var s in f.Steps)
                sb.AppendLine($"| {i++} | {new string('　', s.Depth)}{s.Name} | {s.Connector} | {s.Detail.Replace("|", "\\|")} | {s.Repeat} |");
            sb.AppendLine();
            foreach (var p in f.Points) sb.AppendLine($"- {p}");
            foreach (var w in f.Warnings) sb.AppendLine($"- **注意**: {w}");
            sb.AppendLine();
        }
        return sb.ToString();
    }

    /*================================================================ 05 手順書 */

    private static string H(string s) => WebUtility.HtmlEncode(s);

    private static string A(string url, string text) => $"<a href=\"{H(url)}\" target=\"_blank\" rel=\"noopener\">{H(text)}</a>";

    public static string GuideHtml(SampleData d)
    {
        var sb = new StringBuilder();
        sb.Append("""
            <!DOCTYPE html>
            <html lang="ja"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
            <title>社内依頼ポータル 構築手順書 (E1)</title>
            <style>
            body{font-family:"Yu Gothic UI","Meiryo",sans-serif;margin:0;background:#f5f5f5;color:#222;line-height:1.7}
            main{max-width:980px;margin:0 auto;padding:24px 16px;background:#fff}
            h1{color:#0f6cbd;border-bottom:3px solid #0f6cbd;padding-bottom:6px}
            h2{color:#0f6cbd;border-left:6px solid #0f6cbd;padding-left:8px;margin-top:32px}
            table{border-collapse:collapse;width:100%;font-size:14px;margin:8px 0}
            th,td{border:1px solid #ccc;padding:4px 6px;vertical-align:top}
            th{background:#eef4fb}
            pre{background:#1e1e1e;color:#eee;padding:10px;overflow-x:auto;font-size:13px;border-radius:4px}
            .ok{color:#107c10;font-weight:bold}.ng{color:#a4262c;font-weight:bold}.warn{color:#ca5010;font-weight:bold}
            .note{background:#fff8e1;border-left:4px solid #ca5010;padding:6px 10px}
            </style></head><body><main>
            <h1>社内依頼ポータル 構築手順書 (Office 365 E1 の範囲)</h1>
            <p>Power Apps (キャンバスアプリ)・Power Automate (クラウドフロー)・SharePoint リストだけで、1 画面に 4 つのリスト、役割による表示切替、独自のデザイン、承認・通知・集計のフローを持つアプリを作る手順です。
            すべて標準コネクタで、Office 365 E1 に含まれる Power Apps for Office 365 / Power Automate for Office 365 で動く構成にしています。</p>
            <p class="note">この手順書とキットの式・スクリプトは、作者の PC の模型 (Power Fx の一部を解釈するシミュレーター) で構文と委任を確かめたもので、実際のテナントでは動かしていません。まず検証用のサイト・環境で試してください。</p>

            """);
        sb.Append("<h2>1. ライセンスの確認 (E1 で使えるか)</h2><table><tr><th>部品</th><th>判定</th><th>メモ</th><th>出典</th></tr>");
        foreach (var c in E1Facts.Components)
        {
            var (cls, label) = c.Tier switch
            {
                Tier.Standard => ("ok", "E1 で可"),
                Tier.TeamsOnly => ("warn", "Teams の中だけ"),
                Tier.Unverified => ("warn", "要確認"),
                _ => ("ng", "E1 では不可"),
            };
            var used = E1Facts.SolutionParts.Contains(c.Id) ? " (この構成で使用)" : "";
            sb.Append($"<tr><td>{H(c.Name)}{H(used)}</td><td class=\"{cls}\">{label}</td><td>{H(c.Note)}</td><td>{A(c.Source, "Learn")}</td></tr>");
        }
        sb.Append("</table>");

        sb.Append("<h2>2. SharePoint リストを作る</h2><p>付属の <code>01_SharePointリスト作成.ps1</code> を PnP.PowerShell で実行するか、同じ列を手で作ります。</p>");
        foreach (var l in d.Lists)
        {
            sb.Append($"<h3>{H(l.Name)} (Lists/{H(l.InternalName)}) — {H(l.Purpose)}</h3><table><tr><th>表示名</th><th>内部名</th><th>種類</th><th>インデックス</th></tr>");
            foreach (var c in l.Columns)
                sb.Append($"<tr><td>{H(c.Name)}</td><td>{H(c.Internal)}</td><td>{H(c.TypeName)}</td><td>{(c.Indexed ? "あり" : "")}</td></tr>");
            sb.Append("</table>");
        }
        sb.Append($"<p>依頼は増え続けるので、絞り込みに使う列 (状態・期限・登録日時・メール) にインデックスを付けます。1 つのビューが {E1Facts.ListViewThreshold:N0} 件を超えるとリストビューのしきい値に当たります ({A(E1Facts.LargeLists, "大きなリストの管理")})。</p>");

        sb.Append("<h2>3. アプリを作る (Power Apps Studio)</h2><ol>");
        foreach (var step in new[]
        {
            "make.powerapps.com で「空のアプリ」→「空のキャンバスアプリ」(タブレット) を作る。",
            "データ → データの追加 → SharePoint → サイトを選び、6 つのリストを全部つなぐ。",
            "設定 → 全般 → データ行の制限を 2,000 にする (委任されない式の安全幅。ただし委任される式を書くのが基本)。",
            "ツリービューで App を選び、Formulas に 02_App.Formulas.txt を貼る (名前付き数式と利用者定義関数)。",
            "画面 scrHome / scrEdit / scrReport / scrAdmin を作り、03_コントロールの式.txt の式を各コントロールに入れる。",
            "共通のヘッダーとサイドメニューはコンポーネント (cmpNav) にする。色は ThemePrimary などの名前付き数式だけを参照する。",
            "保存して発行し、役割の違う 4 人 (管理者・承認者・担当者・一般) で表示を確かめる。",
        })
            sb.Append($"<li>{H(step)}</li>");
        sb.Append("</ol>");
        sb.Append("<h3>App.Formulas</h3><pre>" + H(AppDesign.AppFormulas) + "</pre>");

        sb.Append("<h2>4. 委任 (2,000 件を超えても正しい結果にする)</h2><table><tr><th>やりたいこと</th><th>委任されない書き方</th><th>委任される書き方</th></tr>");
        foreach (var p in QueryLab.Presets.Where(p => p.Fixed is not null))
            sb.Append($"<tr><td>{H(p.Title)}</td><td><code>{H(p.Formula)}</code></td><td><code>{H(p.Fixed!)}</code><br>{H(p.Point)}</td></tr>");
        sb.Append($"</table><p>根拠: {A(E1Facts.SpDelegation, "SharePoint の委任できる関数と操作")}・{A(E1Facts.Delegation, "キャンバスアプリの委任")}</p>");

        sb.Append("<h2>5. 役割で表示を切り替える (と、その限界)</h2>");
        sb.Append("<table><tr><th>コントロール</th><th>プロパティ</th><th>式</th></tr>");
        foreach (var r in RoleSim.Rules) sb.Append($"<tr><td>{H(r.Label)} ({H(r.Control)})</td><td>{H(r.Property)}</td><td><code>{H(r.Formula)}</code></td></tr>");
        sb.Append("</table>");
        var (all, secret) = RoleSim.UniquePermissionScopes(d);
        sb.Append($"<p class=\"note\">表示を隠すのは見せ方で、セキュリティではありません。リストを直接開けば読めます。機密の行はフロー「機密の権限設定」で継承を切り、関係者だけに権限を付けます。全行に付けると {all:N0} 件で推奨の {E1Facts.UniquePermsRecommended:N0} を超えるので、機密の行 ({secret:N0} 件) だけにします ({A(E1Facts.SpLimits, "SharePoint の制限")})。</p>");

        sb.Append("<h2>6. フローを作る (Power Automate)</h2><p>04_フロー設計.md の手順どおりに作ります。</p><table><tr><th>フロー</th><th>種類</th><th>トリガー</th><th>1 回の要求</th><th>1 日</th></tr>");
        var flows = FlowSim.Build(d);
        foreach (var f in flows) sb.Append($"<tr><td>{H(f.Name)}</td><td>{H(f.Kind)}</td><td>{H(f.Trigger)}</td><td>{f.PprPerRun}</td><td>{f.PprPerDay:N0}</td></tr>");
        var (total, official, transition) = FlowSim.Daily(flows);
        sb.Append($"</table><p>1 日の見込み {total:N0} 要求。Office 365 ライセンスの上限は 1 人 24 時間 {official:N0} (移行期間中は 1 フロー {transition:N0} を適用) ({A(E1Facts.Requests, "要求の制限")})。Apply to each とページングは Low で {E1Facts.ApplyToEachLow:N0} 件まで ({A(E1Facts.FlowLimits, "フローの制限")})。</p>");

        sb.Append("<h2>7. 共有と運用</h2><ul>");
        foreach (var s in new[]
        {
            "アプリを共有するときは、SharePoint サイトの権限 (閲覧・投稿) も合わせて付ける。アプリの共有だけではリストを読めない。",
            "フローの所有者は個人でなく、運用のアカウントか共同所有者を付ける。所有者が退職すると止まる・性能が Low に戻る。",
            $"{E1Facts.IdleTurnOffDays} 日動かないフローは止められることがある (Microsoft 365 ライセンスの所有者の場合)。",
            $"承認を含むフローの 1 回の実行は最長 {E1Facts.RunDurationDays} 日。",
            "Teams のあるライセンスなら、アプリを Teams のタブに置ける。Dataverse for Teams を使うアプリは Teams の中でだけ動く。",
        })
            sb.Append($"<li>{H(s)}</li>");
        sb.Append("</ul><h2>出典</h2><ul>");
        foreach (var (u, t) in new[]
        {
            (E1Facts.PlansCsv, "Microsoft: ライセンスのサービスプラン一覧 (CSV)"), (E1Facts.PaFaq, "Power Automate licensing FAQ"), (E1Facts.AppsFaq, "Power Apps licensing FAQs"),
            (E1Facts.Requests, "Requests limits and allocations"), (E1Facts.FlowLimits, "Limits of automated, scheduled, and instant flows"),
            (E1Facts.SpDelegation, "Connect to SharePoint from a canvas app"), (E1Facts.Delegation, "Understand delegation in a canvas app"), (E1Facts.AppObject, "App object (Formulas・StartScreen)"),
            (E1Facts.SpLimits, "SharePoint limits"), (E1Facts.SpConnector, "SharePoint connector"), (E1Facts.GroupsConnector, "Office 365 Groups connector"),
        })
            sb.Append($"<li>{A(u, t)}</li>");
        sb.Append("</ul></main></body></html>");
        return sb.ToString();
    }
}
