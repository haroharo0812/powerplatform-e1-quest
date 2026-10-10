using PpQuest.Core.Content;
using PpQuest.Core.Fx;
using PpQuest.Core.Game;
using PpQuest.Core.Kit;
using PpQuest.Core.Knowledge;
using PpQuest.Core.Pixel;
using PpQuest.Core.Sim;

namespace PpQuest.Tests;

internal static class Shared
{
    public static readonly SampleData Data = SampleData.Build();
    public static readonly SimFacts Facts = new(Data);
}

public static class CatalogTests
{
    [Test]
    public static void ステージは1から16まで連番()
    {
        Assert.Equal(16, StageCatalog.All.Count);
        for (var i = 0; i < 16; i++) Assert.Equal(i + 1, StageCatalog.All[i].No);
        Assert.Equal(55, StageCatalog.All.Where(s => s.No <= 10).Sum(s => s.Beats.Count));
        Assert.Equal(36, StageCatalog.All.Where(s => s.No >= StageCatalog.RehireFirst).Sum(s => s.Beats.Count));
    }

    [Test]
    public static void 地方はライセンスから運用へ順に進む()
    {
        var phases = StageCatalog.All.Select(s => (int)s.Phase).ToList();
        for (var i = 1; i < phases.Count; i++) Assert.True(phases[i] >= phases[i - 1], $"STAGE {i + 1}");
        Assert.Equal(Phase.License, StageCatalog.All[0].Phase);
        Assert.Equal(Phase.Ops, StageCatalog.Get(10).Phase);
        Assert.True(StageCatalog.All.Where(s => s.No >= StageCatalog.RehireFirst).All(s => s.Phase == Phase.Rehire), "11 以降は再雇用支援編");
    }

    [Test]
    public static void 各ステージに5コマ以上とクイズ3問と用語がある()
    {
        foreach (var s in StageCatalog.All)
        {
            Assert.True(s.Beats.Count >= 5, $"STAGE {s.No}");
            Assert.Equal(3, s.Quiz.Count);
            Assert.True(s.Terms.Count >= 4, $"STAGE {s.No}");
            Assert.True(s.Terms.All(t => t.Stage == s.No));
        }
    }

    [Test]
    public static void クイズの正解と選択肢と用語と場面に重複がない()
    {
        foreach (var q in StageCatalog.All.SelectMany(s => s.Quiz))
        {
            Assert.True(q.Answer >= 0 && q.Answer < q.Choices.Length, q.Question);
            Assert.Equal(q.Choices.Length, q.Choices.Distinct().Count());
        }
        var words = StageCatalog.All.SelectMany(s => s.Terms).Select(t => t.Word).ToList();
        Assert.Equal(words.Count, words.Distinct().Count());
        var scenes = StageCatalog.All.SelectMany(s => s.Beats).Select(b => b.Scene).ToList();
        Assert.Equal(scenes.Count, scenes.Distinct().Count());
    }

    [Test]
    public static void 話し手は決まった顔ぶれ()
    {
        string[] speakers = ["ピコ", "SharePoint", "Power Apps", "Power Automate"];
        foreach (var b in StageCatalog.All.SelectMany(s => s.Beats)) Assert.True(speakers.Contains(b.Speaker), b.Speaker);
    }

    [Test]
    public static void 差し込みがすべて解決される()
    {
        foreach (var b in StageCatalog.All.SelectMany(s => s.Beats))
        {
            var text = Shared.Facts.Fill(b.Text);
            Assert.False(text.Contains('{') || text.Contains('}'), text);
        }
    }

    [Test]
    public static void 差し込みの値は計算結果と合う()
    {
        var f = Shared.Facts.Placeholders();
        Assert.Equal("すべて標準", f["parts.ok"]);
        Assert.Equal("6", f["lists.count"]);
        Assert.Equal("6,000", f["req.count"]);
        Assert.Equal(f["formulas.count"], f["formulas.ok"]);
        // 委任されない式は本当の答えより少ない
        foreach (var k in new[] { "search", "count", "not", "in" })
            Assert.True(int.Parse(f[k + ".got"].Replace(",", "")) < int.Parse(f[k + ".true"].Replace(",", "")), k);
        Assert.Equal(f["count.true"], f["done.count"]);
    }
}

public static class SampleDataTests
{
    [Test]
    public static void サンプルデータは毎回同じ()
    {
        var a = SampleData.Build();
        var b = SampleData.Build();
        Assert.Equal(a.Requests.Count, b.Requests.Count);
        for (var i = 0; i < 50; i++)
            Assert.Equal(FxEvaluator.Str(a.Requests.Items[i * 100]["件名"]), FxEvaluator.Str(b.Requests.Items[i * 100]["件名"]));
    }

    [Test]
    public static void リストの形()
    {
        var d = Shared.Data;
        Assert.Equal(6, d.Lists.Count());
        Assert.Equal(6000, d.Requests.Count);
        Assert.True(d.WorkLogs.Count > 400);
        Assert.Equal(8, d.Users.Count);
        Assert.Equal(4, d.Users.Select(u => u.Role).Distinct().Count());
        foreach (var l in d.Lists)
        {
            Assert.True(l.Columns.Any(c => c.Internal == "Title"), $"{l.Name} に Title がない");
            Assert.Equal(l.Columns.Count, l.Columns.Select(c => c.Internal).Distinct().Count());
            Assert.True(l.Columns.All(c => c.Internal.All(ch => char.IsAsciiLetterOrDigit(ch))), $"{l.Name} の内部名が英数字でない");
        }
        // 参照列の行き先が存在する
        foreach (var c in d.Lists.SelectMany(l => l.Columns).Where(c => c.Type == SpType.Lookup)) Assert.NotNull(d.List(c.LookupList!), c.Name);
        Assert.True(d.Requests.Items.All(r => (int)r["ID"]! >= 1));
        Assert.True(d.Requests.Items.Any(r => r["金額"] is null), "金額が空の行も必要 (Blank の例)");
    }
}

public static class FxSyntaxTests
{
    [Test]
    public static void 基本の式を解析する()
    {
        var n = FxParser.Parse("Filter(依頼, 状態.Value = \"受付\" && 金額 >= 100000)");
        var c = (CallNode)n;
        Assert.Equal("Filter", c.Name);
        Assert.Equal(2, c.Args.Count);
        Assert.True(c.Args[1] is BinaryNode { Op: "&&" });
        Assert.True(FxParser.Parse("'登録日時' >= DateAdd(Today(), -14)") is BinaryNode { Op: ">=" });
        Assert.True(FxParser.Parse("!機密") is UnaryNode);
        Assert.True(FxParser.Parse("{a: 1, b: \"x\"}") is RecordNode { Fields.Count: 2 });
        Assert.True(FxParser.Parse("[\"修理\", \"IT\"]") is TableNode { Items.Count: 2 });
        Assert.True(FxParser.Parse("a in [1, 2]") is BinaryNode { Op: "in" });
        Assert.True(FxParser.Parse("Office365Groups.ListGroupMembers(\"x\").value") is DotNode { Target: CallNode { Name: "Office365Groups.ListGroupMembers" } });
        Assert.True(FxParser.Parse("Set(a, 1); Navigate(scr)") is BinaryNode { Op: ";" });
        Assert.True(FxParser.Parse("ForAll(t As r, r.Value)") is CallNode { Args: [BinaryNode { Op: "as" }, _] });
        Assert.True(FxParser.Parse("\"a\"\"b\"") is StrNode { Value: "a\"b" });
    }

    [Test]
    public static void 構文エラーは位置つき()
    {
        var ex = Assert.Throws<FxSyntaxException>(() => FxParser.Parse("Filter(依頼, "));
        Assert.True(ex.Message.Length > 0);
        Assert.Throws<FxSyntaxException>(() => FxParser.Parse("\"閉じない"));
        Assert.Throws<FxSyntaxException>(() => FxParser.Parse("a = = b"));
        Assert.Throws<FxSyntaxException>(() => FxParser.Parse("Sum(1, 2) )"));
    }

    [Test]
    public static void 名前付き数式と利用者定義関数を解析する()
    {
        var bs = FxParser.ParseFormulas(AppDesign.AppFormulas);
        Assert.True(bs.Any(b => b.Name == "CurrentRole"));
        Assert.True(bs.Any(b => b.Name.StartsWith("StatusColor(", StringComparison.Ordinal)));
        Assert.True(bs.All(b => !b.Name.Contains("//")), "コメントが名前に混ざった");
        var two = FxParser.ParseFormulas("A = 1;\n// メモ\nB(x: Number): Number = x + A;");
        Assert.Equal(2, two.Count);
        Assert.Equal("B(x: Number): Number", two[1].Name);
    }
}

public static class FxEvalTests
{
    private static object? Eval(string f, string role = "一般")
    {
        var ev = QueryLab.NewEvaluator(Shared.Data, Shared.Data.UserByRole(role), int.MaxValue);
        return ev.Eval(FxParser.Parse(f));
    }

    [Test]
    public static void 計算()
    {
        Assert.Equal(7.0, Eval("1 + 2 * 3"));
        Assert.Equal("ab", Eval("\"a\" & \"b\""));
        Assert.Equal(true, Eval("StartsWith(\"VPN に入れない\", \"vpn\")"));
        Assert.Equal("高", Eval("Switch(2, 1, \"低\", 2, \"高\", \"?\")"));
        Assert.Equal(new DateTime(2026, 10, 13), Eval("DateAdd(Today(), 3)"));
        Assert.Equal(3.0, Eval("DateDiff(Today(), DateAdd(Today(), 3))"));
        Assert.Equal(null, Eval("If(false, 1)"));
        Assert.Equal("x", Eval("Coalesce(Blank(), \"\", \"x\")"));
        Assert.Equal(2.0, Eval("CountRows([1, 2])"));
        Assert.Equal(true, Eval("\"IT\" in [\"修理\", \"IT\"]"));
        Assert.Equal(5.0, Eval("With({a: 2, b: 3}, a + b)"));
        Assert.Throws<FxEvalException>(() => Eval("1 / 0"));
        Assert.Throws<FxEvalException>(() => Eval("NoSuchFunction(1)"));
    }

    [Test]
    public static void リストを引く()
    {
        Assert.Equal(6.0, Eval("CountRows(部署マスタ)"));
        Assert.Equal("一般", Eval(RoleSim.RoleFormula));
        Assert.Equal("管理者", Eval(RoleSim.RoleFormula, "管理者"));
        Assert.Equal("営業部", Eval(RoleSim.DeptFormula));
        var mine = (FxTable)Eval("Filter(依頼, 依頼者.Email = User().Email)")!;
        Assert.True(mine.Rows.All(r => ((PersonValue)r["依頼者"]!).Email == Shared.Data.UserByRole("一般").Email));
        var sorted = (FxTable)Eval("SortByColumns(Filter(依頼, 状態.Value = \"受付\"), \"期限\", SortOrder.Descending)")!;
        for (var i = 1; i < sorted.Rows.Count; i++) Assert.True((DateTime)sorted.Rows[i - 1]["期限"]! >= (DateTime)sorted.Rows[i]["期限"]!);
        Assert.Equal("情報システム部", Eval("LookUp(部署マスタ, 部署名 = \"情報システム部\").部署名"));
    }

    [Test]
    public static void 上限で打ち切る()
    {
        var node = FxParser.Parse("CountRows(Filter(依頼, !機密))");
        var ev = QueryLab.NewEvaluator(Shared.Data, Shared.Data.Users[0], 500);
        foreach (var t in Delegation.AnalyzeSharePoint(node, Shared.Data.List).Truncate) ev.Truncate.Add(t);
        var n = (double)ev.Eval(node)!;
        Assert.True(n <= 500, n.ToString());
        Assert.Equal(500, ev.RowsRead);
    }
}

public static class DelegationTests
{
    private static DelegationReport A(string f) => Delegation.AnalyzeSharePoint(FxParser.Parse(f), Shared.Data.List);

    [Test]
    public static void 委任されるもの()
    {
        foreach (var f in new[]
        {
            "Filter(依頼, 状態.Value = \"受付\")",
            "Filter(依頼, 金額 >= 100000 && 期限 <= DateAdd(Today(), 3))",
            "Filter(依頼, 依頼者.Email = User().Email)",
            "Filter(依頼, 依頼者.DisplayName = \"佐藤 一郎\")",
            "Filter(依頼, StartsWith(件名, \"VPN\"))",
            "Filter(依頼, ID = 10)",
            "Filter(依頼, 金額 = Blank())",
            "Filter(依頼, 機密)",
            "Filter(依頼, 機密 = false || 状態.Value = \"完了\")",
            "Filter(作業記録, 対象依頼.Id = 5980)",
            "Sort(依頼, 期限, SortOrder.Descending)",
            "SortByColumns(依頼, \"金額\")",
            "LookUp(権限, メール = User().Email).役割.Value",
            "Filter(依頼, 部署.Value = LookUp(権限, メール = User().Email).部署.Value)",
            "First(Filter(依頼, 状態.Value = \"受付\"))",
        })
            Assert.True(A(f).Delegable, $"{f}: {string.Join(" / ", A(f).Issues.Select(i => i.Reason))}");
    }

    [Test]
    public static void 委任されないもの()
    {
        (string Formula, string Expect)[] cases =
        [
            ("Search(依頼, \"VPN\", \"件名\")", "Search"),
            ("CountRows(依頼)", "集計"),
            ("Sum(依頼, 金額)", "集計"),
            ("Filter(依頼, 件名 <> \"x\")", "テキスト"),
            ("Filter(依頼, 機密 <> true)", "真偽"),
            ("Filter(依頼, !機密)", "Not"),
            ("Filter(依頼, Not(機密))", "Not"),
            ("Filter(依頼, IsBlank(金額))", "IsBlank"),
            ("Filter(依頼, ID > 5)", "ID"),
            ("Filter(依頼, 依頼者.Department = \"営業部\")", "Department"),
            ("Filter(依頼, 種別.Value in [\"修理\"])", "in"),
            ("Filter(依頼, StartsWith(種別.Value, \"修\"))", "StartsWith"),
            ("Filter(依頼, Len(件名) > 3)", "計算"),
            ("Filter(依頼, 期限 > 登録日時)", "列と列"),
            ("Filter(依頼, 状態 = \"受付\")", ".Value"),
            ("Sort(依頼, 部署)", "Sort"),
            ("AddColumns(依頼, x, 1)", "AddColumns"),
            ("Filter(依頼, EndsWith(件名, \"1\"))", "EndsWith"),
        ];
        foreach (var (f, expect) in cases)
        {
            var r = A(f);
            Assert.False(r.Delegable, f);
            Assert.True(r.Issues.Any(i => i.Reason.Contains(expect, StringComparison.Ordinal)), $"{f}: {string.Join(" / ", r.Issues.Select(i => i.Reason))}");
            Assert.True(r.Truncate.Count == 1, f);
        }
    }

    [Test]
    public static void 条件の中の別の問い合わせは別に判定する()
    {
        // 外側は委任できる。内側の Search だけが委任されない → 打ち切るのは内側のデータソースだけ
        var r = A("Filter(依頼, 部署.Value = First(Search(部署マスタ, \"総務\", \"部署名\")).部署名)");
        Assert.False(r.Delegable);
        Assert.Equal(1, r.Truncate.Count);
        Assert.Equal("部署マスタ", ((IdentNode)r.Truncate.First()).Name);
    }

    [Test]
    public static void 見本の式はすべて直すと委任できる()
    {
        foreach (var p in QueryLab.Presets)
        {
            var target = p.Fixed ?? p.Formula;
            var r = QueryLab.Run(target, Shared.Data, Shared.Data.Users[0], 500, p);
            Assert.True(r.Error is null, $"{p.Id}: {r.Error}");
            if (p.Id == "count") continue; // 件数はフローで数える (アプリの式では直せない)
            Assert.True(r.Report.Delegable, $"{p.Id}: {target}");
            Assert.False(r.Wrong, $"{p.Id}: 直した式で答えがずれた");
        }
    }

    [Test]
    public static void 委任されない見本は答えがずれるものがある()
    {
        var wrong = QueryLab.Presets.Where(p => p.Fixed is not null || p.Id == "count")
            .Select(p => QueryLab.Run(p.Formula, Shared.Data, Shared.Data.Users[0], 500, p)).Count(r => r.Wrong);
        Assert.True(wrong >= 7, wrong.ToString());
    }
}

public static class RoleTests
{
    [Test]
    public static void 役割ごとの見え方()
    {
        var views = Shared.Facts.Views;
        var admin = views.First(v => v.Role == "管理者");
        var general = views.First(v => v.Role == "一般");
        string Ui(RoleView v, string c) => v.Ui.First(u => u.Rule.Control == c).Value;
        Assert.Equal("true", Ui(admin, "btnAdmin"));
        Assert.Equal("false", Ui(general, "btnAdmin"));
        Assert.Equal("false", Ui(general, "colAmount"));
        Assert.Equal("View", Ui(general, "cmbAssignee"));
        Assert.Equal("Edit", Ui(views.First(v => v.Role == "承認者"), "cmbAssignee"));
        Assert.True(views.All(v => Ui(v, "btnNew") == "true"));
        Assert.True(views.All(v => v.Items.Report.Delegable), "役割ごとの一覧は全部委任できるはず");
        Assert.True(((FxTable)admin.Items.Value!).Rows.Count > ((FxTable)general.Items.Value!).Rows.Count);
        var g = (FxTable)general.Items.Value!;
        Assert.True(g.Rows.All(r => ((PersonValue)r["依頼者"]!).Email == general.User.Email));
    }

    [Test]
    public static void 隠すだけでは全件読める_機密を絞ると減る()
    {
        foreach (var v in Shared.Facts.Views)
        {
            Assert.Equal(6000, v.SpReadableUiOnly);
            if (v.Role == "管理者") Assert.Equal(6000, v.SpReadableItemLevel);
            else Assert.True(v.SpReadableItemLevel < 6000, v.User.DisplayName);
        }
        var (all, secret) = RoleSim.UniquePermissionScopes(Shared.Data);
        Assert.True(all > E1Facts.UniquePermsRecommended, "全件に付けると推奨を超える");
        Assert.True(secret < E1Facts.UniquePermsRecommended, "機密だけなら推奨の内側");
    }
}

public static class FlowTests
{
    [Test]
    public static void 五本のフローと要求数()
    {
        var flows = Shared.Facts.Flows;
        Assert.Equal(5, flows.Count);
        foreach (var f in flows)
        {
            Assert.True(f.PprPerRun >= f.Steps.Count, f.Name);
            Assert.True(f.Steps.All(s => s.Repeat >= 1));
            Assert.True(f.Steps.Count <= E1Facts.ActionsPerFlow);
            Assert.True(f.Steps.Max(s => s.Depth) < E1Facts.NestingDepth);
        }
        var (total, official, _) = FlowSim.Daily(flows);
        Assert.True(total > 0 && total < official, total.ToString());
        Assert.True(FlowSim.ConnectorTiers(flows).All(c => c.Tier == Tier.Standard), "標準コネクタだけのはず");
        var count = flows.First(f => f.Id == "count");
        Assert.True(count.Warnings.Count == 1, "完了が 5,000 件を超えるのでページングの注意が出る");
    }
}

public static class KnowledgeTests
{
    [Test]
    public static void E1の部品と上限()
    {
        Assert.True(E1Facts.E1Plans.Any(p => p.Plan == "POWERAPPS_O365_P1" && p.InNoTeams));
        Assert.True(E1Facts.E1Plans.Any(p => p.Plan == "FLOW_O365_P1" && p.InNoTeams));
        Assert.False(E1Facts.E1Plans.First(p => p.Plan == "TEAMS1").InNoTeams);
        Assert.Equal(Tier.Standard, E1Facts.Get("sp").Tier);
        Assert.Equal(Tier.Premium, E1Facts.Get("http").Tier);
        Assert.Equal(Tier.Premium, E1Facts.Get("dataverse").Tier);
        Assert.Equal(Tier.TeamsOnly, E1Facts.Get("dvteams").Tier);
        Assert.True(E1Facts.Components.All(c => c.Source.StartsWith("https://", StringComparison.Ordinal)));
        Assert.Equal(E1Facts.Components.Count, E1Facts.Components.Select(c => c.Id).Distinct().Count());
        Assert.Equal(6000, E1Facts.PprOfficialPerUser);
        Assert.Equal(5000, E1Facts.ApplyToEachLow);
        Assert.Equal(2000, E1Facts.DataRowLimitMax);
    }
}

public static class KitTests
{
    [Test]
    public static void キットの式はすべて確認を通る()
    {
        var lint = KitWriter.Lint(Shared.Data);
        Assert.True(lint.Count >= 40, lint.Count.ToString());
        foreach (var l in lint)
            Assert.True(l.Ok, $"{l.Where}: {l.SyntaxError} {string.Join(",", l.UnknownFunctions)} {string.Join(";", l.Delegation.Select(d => d.Reason))}");
    }

    [Test]
    public static void キットを書き出す()
    {
        var dir = Path.Combine(Path.GetTempPath(), "ppq_kit_" + Guid.NewGuid().ToString("N")[..8]);
        var files = KitWriter.Write(dir, Shared.Data);
        Assert.Equal(13, files.Count);
        foreach (var f in files) Assert.True(new FileInfo(f).Length > 500, f);
        foreach (var h in files.Where(f => f.EndsWith(".html", StringComparison.Ordinal)))
        {
            var html = File.ReadAllText(h);
            var hrefs = System.Text.RegularExpressions.Regex.Matches(html, "<a href=").Count;
            var blank = System.Text.RegularExpressions.Regex.Matches(html, "target=\"_blank\" rel=\"noopener\"").Count;
            Assert.Equal(hrefs, blank, Path.GetFileName(h) + ": 外部リンクは新しいタブで");
        }
        var md = File.ReadAllText(files.First(f => f.EndsWith(".md", StringComparison.Ordinal)));
        Assert.True(md.Contains("## 依頼の承認"));
        Directory.Delete(dir, true);
    }

    [Test]
    public static void リスト作成スクリプトはPowerShellの構文として正しい()
    {
        var dir = Path.Combine(Path.GetTempPath(), "ppq_ps_" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(dir);
        var ps1 = Path.Combine(dir, "lists.ps1");
        File.WriteAllText(ps1, KitWriter.ListScript(Shared.Data), new System.Text.UTF8Encoding(true));
        var script = "$e = $null; $t = $null; [void][System.Management.Automation.Language.Parser]::ParseFile('" + ps1.Replace("'", "''") + "', [ref]$t, [ref]$e); $e.Count";
        var psi = new System.Diagnostics.ProcessStartInfo("powershell.exe", ["-NoProfile", "-NonInteractive", "-Command", script]) { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true };
        using var p = System.Diagnostics.Process.Start(psi)!;
        var output = p.StandardOutput.ReadToEnd().Trim();
        p.WaitForExit();
        Directory.Delete(dir, true);
        Assert.Equal("0", output);
        var text = KitWriter.ListScript(Shared.Data);
        Assert.True(text.Contains("Connect-PnPOnline -Url $SiteUrl -Interactive -ClientId $ClientId"));
        Assert.Equal(6, System.Text.RegularExpressions.Regex.Matches(text, "New-QuestList -Title").Count);
        Assert.False(text.Contains("Remove-PnP"), "消す操作は入れない");
    }
}

public static class ProgressTests
{
    [Test]
    public static void 採点と星と解放()
    {
        Assert.Equal(450, GameProgress.Score([1, 1, 1]));
        Assert.Equal(3, GameProgress.Stars(3, 3));
        var p = new GameProgress();
        Assert.False(p.IsUnlocked(2));
        p.Record(1, 300, 2);
        Assert.True(p.IsUnlocked(2));
        Assert.True(p.IsUnlocked(StageCatalog.RehireFirst), "再雇用支援編は最初から選べる");
        Assert.False(p.IsUnlocked(StageCatalog.RehireFirst + 1));
    }

    [Test]
    public static void ドット絵はすべて読める()
    {
        foreach (var name in new[] { "robot", "app", "db", "box", "key", "lock", "gear", "star", "tree", "file", "person", "hakase", "ghost", "pc", "shield" })
            Assert.True(SpriteBank.All.ContainsKey(name), name);
        foreach (var s in SpriteBank.All.Values) Assert.True(s.Pixels.Any(p => p >= 0), s.Name);
    }
}
