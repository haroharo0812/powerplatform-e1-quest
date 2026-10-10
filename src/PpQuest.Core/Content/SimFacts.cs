using PpQuest.Core.Fx;
using PpQuest.Core.Kit;
using PpQuest.Core.Knowledge;
using PpQuest.Core.Rehire;
using PpQuest.Core.Sim;

namespace PpQuest.Core.Content;

/// <summary>
/// 台詞の {key} に入れる値。題材のサンプルデータを、このゲームのシミュレーター (委任・権限・フロー) で計算して作る。
/// 実際のテナントで測った値ではない (台詞でも「シミュレーターでは」と書く)。
/// </summary>
public sealed class SimFacts
{
    public SampleData Data { get; }
    public IReadOnlyList<FlowDesign> Flows { get; }
    public IReadOnlyList<RoleView> Views { get; }

    /// <summary>再雇用支援編の模型 (申請 48 件・募集 14 件)。</summary>
    public RehireWorld Rehire { get; }

    public SimFacts(SampleData data)
    {
        Data = data;
        Flows = FlowSim.Build(data);
        Views = data.Users.Select(u => RoleSim.View(data, u)).ToList();
        Rehire = RehireData.Build();
    }

    private IReadOnlyDictionary<string, string>? _cache;

    public IReadOnlyDictionary<string, string> Placeholders() => _cache ??= Build();

    public string Fill(string text)
    {
        if (!text.Contains('{')) return text;
        foreach (var (k, v) in Placeholders()) text = text.Replace("{" + k + "}", v);
        return text;
    }

    public QueryResult Preset(string id, bool fixedVersion = false, int rowLimit = E1Facts.DataRowLimitDefault)
    {
        var p = QueryLab.Presets.First(x => x.Id == id);
        return QueryLab.Run(fixedVersion && p.Fixed is not null ? p.Fixed : p.Formula, Data, Data.UserByRole("一般"), rowLimit, p);
    }

    private static string N(double v) => v.ToString("N0");

    private static int Count(object? v) => v is FxTable t ? t.Rows.Count : (int)FxEvaluator.Num(v);

    private Dictionary<string, string> Build()
    {
        var d = new Dictionary<string, string>();
        var lint = KitWriter.Lint(Data);
        d["plans.count"] = E1Facts.E1Plans.Count.ToString();
        d["parts.count"] = E1Facts.SolutionParts.Count.ToString();
        d["parts.ok"] = E1Facts.SolutionParts.All(id => E1Facts.Get(id).Tier == Tier.Standard) ? "すべて標準" : "要確認あり";
        d["premium.count"] = E1Facts.Components.Count(c => c.Tier is Tier.Premium or Tier.NotIncluded).ToString();
        d["lists.count"] = Data.Lists.Count().ToString();
        d["req.count"] = N(Data.Requests.Count);
        d["log.count"] = N(Data.WorkLogs.Count);
        d["cols.count"] = Data.Requests.Columns.Count.ToString();
        d["secret.count"] = N(RoleSim.UniquePermissionScopes(Data).SecretOnly);
        d["formulas.count"] = lint.Count.ToString();
        d["formulas.ok"] = lint.Count(l => l.Ok).ToString();

        var child = Preset("child");
        d["child.count"] = N(Count(child.Value));
        foreach (var (key, id) in new[] { ("search", "search"), ("count", "count"), ("not", "not"), ("in", "in"), ("due", "due") })
        {
            var r = Preset(id);
            d[key + ".got"] = N(Count(r.Value));
            d[key + ".true"] = N(Count(r.TrueValue));
        }
        var count2000 = Preset("count", rowLimit: E1Facts.DataRowLimitMax);
        d["count.got2000"] = N(Count(count2000.Value));

        var admin = Views.First(v => v.Role == "管理者");
        var general = Views.First(v => v.Role == "一般");
        d["role.admin"] = N(Count(admin.Items.Value));
        d["role.general"] = N(Count(general.Items.Value));
        d["role.general.name"] = general.User.DisplayName;
        d["sp.all"] = N(general.SpReadableUiOnly);
        d["sp.item"] = N(general.SpReadableItemLevel);

        var (total, official, transition) = FlowSim.Daily(Flows);
        d["ppr.day"] = N(total);
        d["ppr.official"] = N(official);
        d["ppr.transition"] = N(transition);
        var counter = Flows.First(f => f.Id == "count");
        d["done.count"] = N(Data.Requests.Items.Count(r => ((ChoiceValue)r["状態"]!).Value == "完了"));
        d["count.ppr"] = counter.PprPerRun.ToString();
        d["approve.ppr"] = Flows.First(f => f.Id == "approve").PprPerRun.ToString();
        AddRehire(d);
        d["remind.owners"] = Flows.First(f => f.Id == "remind").Steps.First(s => s.Name.StartsWith("Apply", StringComparison.Ordinal)).Repeat.ToString();
        return d;
    }

    private void AddRehire(Dictionary<string, string> d)
    {
        var w = Rehire;
        d["rh.reqs"] = RehireEstimate.Requirements.Count.ToString();
        d["rh.lists"] = RehireSchema.Lists.Count.ToString();
        d["rh.libs"] = RehireSchema.Libraries.Count.ToString();
        d["rh.screens"] = RehireDesign.Screens.Count.ToString();
        var flows = RehireFlows.Build(w);
        d["rh.flows"] = flows.Count.ToString();
        d["rh.apps"] = w.Applications.Count.ToString();
        d["rh.sens"] = RehireSchema.Fields.Count(f => f.Sens == Sensitivity.Sensitive).ToString();
        var probe = RehireData.Build();
        var inputs = RehireData.InputCases(probe);
        d["rh.input.count"] = inputs.Count.ToString();
        d["rh.input.ok"] = inputs.Count(c => probe.Validate(c.Caller, c.Values).Ok).ToString();
        foreach (var (key, design) in new[] { ("ui", SecurityDesign.UiOnly), ("creator", SecurityDesign.CreatorOnly), ("version", SecurityDesign.ProjectionWithVersions), ("rec", SecurityDesign.Recommended) })
            d["rh.leak." + key] = N(RehireSecurity.CheckAll(w, design).Sum(r => r.Leaks.Count));
        var board = w.Board();
        d["rh.board.dept"] = board.Count(p => p.Status == "部署回答待ち").ToString();
        d["rh.board.self"] = board.Count(p => p.Status == "本人回答待ち").ToString();
        d["rh.board.none"] = board.Count(p => p.Status == "未提示").ToString();
        d["rh.contacts"] = w.Contacts.Count.ToString();
        d["rh.notices"] = N(w.Notices.Count);
        d["rh.mailleak"] = RehireChecks.SensitiveMails(w).Count.ToString();
        d["rh.agreements"] = w.Agreements.Count.ToString();
        d["rh.keys"] = RehireContract.Keys.Count.ToString();
        d["rh.deliver"] = RehireEstimate.Deliverables(w).Count.ToString();
        var lint = RehireEstimate.Lint();
        d["rh.formulas"] = lint.Count.ToString();
        d["rh.formulas.ok"] = lint.Count(l => l.Ok).ToString();
        d["rh.tests"] = N(RehireEstimate.TestPoints(w).Count);
        d["rh.years"] = RehireSecurity.YearsToLimit(w, 80).ToString("0");
        var plans = RehirePlans.All(w);
        d["rh.full.hours"] = plans[0].ManualHoursPerYear.ToString("0");
        d["rh.min.hours"] = plans[2].ManualHoursPerYear.ToString("0");
        d["rh.full.screens"] = plans[0].Screens.Count.ToString();
        d["rh.min.flows"] = plans[2].Flows.Count.ToString();
    }
}
