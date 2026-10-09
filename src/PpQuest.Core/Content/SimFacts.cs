using PpQuest.Core.Fx;
using PpQuest.Core.Kit;
using PpQuest.Core.Knowledge;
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

    public SimFacts(SampleData data)
    {
        Data = data;
        Flows = FlowSim.Build(data);
        Views = data.Users.Select(u => RoleSim.View(data, u)).ToList();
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
        d["remind.owners"] = Flows.First(f => f.Id == "remind").Steps.First(s => s.Name.StartsWith("Apply", StringComparison.Ordinal)).Repeat.ToString();
        return d;
    }
}
