using PpQuest.Core.Sim;

namespace PpQuest.Core.Fx;

/// <summary>委任シミュレーターで試す式 1 つ (Fixed があれば「直した式」)。</summary>
public sealed record QueryPreset(string Id, string Title, string Formula, string? Fixed, string Point);

/// <summary>式を 1 回計算した結果 (データ行数の上限あり) と、上限なしで計算した「本当の答え」。</summary>
public sealed record QueryResult(QueryPreset? Preset, string Formula, DelegationReport Report, object? Value, object? TrueValue, int RowLimit, int RowsRead, string? Error)
{
    /// <summary>上限のせいで答えが変わったか。</summary>
    public bool Wrong => Error is null && QueryLab.Describe(Value) != QueryLab.Describe(TrueValue);

    public string Summary => Error ?? QueryLab.Describe(Value);
    public string TrueSummary => QueryLab.Describe(TrueValue);
}

public static class QueryLab
{
    /// <summary>画面の検索ボックスなどに入っている値 (シミュレーター上の仮の値)。</summary>
    public static Dictionary<string, object?> Controls() => new()
    {
        ["txtSearch"] = new Dictionary<string, object?> { ["Text"] = "VPN" },
        ["galRequests"] = new Dictionary<string, object?> { ["Selected"] = new Dictionary<string, object?> { ["ID"] = 5980.0 } },
    };

    public static readonly IReadOnlyList<QueryPreset> Presets =
    [
        new("state", "受付中の依頼", "Filter(依頼, 状態.Value = \"受付\")", null, "選択肢は .Value を = で比べれば委任される"),
        new("due", "期限が 3 日以内で未完了", "Filter(依頼, 期限 <= DateAdd(Today(), 3), 状態.Value <> \"完了\")",
            "Filter(依頼, 期限 <= DateAdd(Today(), 3), 状態.Value = \"受付\" || 状態.Value = \"対応中\" || 状態.Value = \"承認待ち\")",
            "テキストに <> は委任されない。残したい値を = で並べる"),
        new("search", "件名で検索", "Search(依頼, txtSearch.Text, \"件名\")", "Filter(依頼, StartsWith(件名, txtSearch.Text))",
            "SharePoint では Search が委任されない。StartsWith (前方一致) に変える"),
        new("mine", "自分が出した依頼", "Filter(依頼, 依頼者.Email = User().Email)", null, "ユーザー列は Email / DisplayName なら委任される"),
        new("dept", "依頼者の部署で絞る", "Filter(依頼, 依頼者.Department = \"営業部\")", "Filter(依頼, 部署.Value = \"営業部\")",
            "ユーザー列の Department は委任されない。部署は参照列に持つ"),
        new("count", "完了の件数", "CountRows(Filter(依頼, 状態.Value = \"完了\"))", null,
            "集計は SharePoint に委任されない。2,000 件を超えると数が合わない → フローで数える"),
        new("blank", "金額が空の依頼", "Filter(依頼, IsBlank(金額))", "Filter(依頼, 金額 = Blank())", "IsBlank は委任されない。= Blank() なら委任される"),
        new("idrange", "ID が 5900 より大きい", "Filter(依頼, ID > 5900)", "Filter(依頼, 登録日時 >= DateAdd(Today(), -14))", "ID は = だけ。範囲は日付や数値の列で"),
        new("amount", "金額が 10 万円以上", "Filter(依頼, 金額 >= 100000)", null, "通貨は数値なので >= も委任される"),
        new("not", "機密でない依頼", "Filter(依頼, !機密)", "Filter(依頼, 機密 = false)", "Not は委任されない。= false と書く"),
        new("in", "種別が修理か IT", "Filter(依頼, 種別.Value in [\"修理\", \"IT\"])", "Filter(依頼, 種別.Value = \"修理\" || 種別.Value = \"IT\")", "in は SharePoint では委任されない。Or で並べる"),
        new("sort", "受付中を期限順に", "SortByColumns(Filter(依頼, 状態.Value = \"受付\"), \"期限\", SortOrder.Ascending)", null, "日付の列の並べ替えは委任される"),
        new("sortdept", "部署 (参照列) で並べ替え", "Sort(依頼, 部署, SortOrder.Ascending)", "Sort(依頼, 登録日時, SortOrder.Descending)", "参照・選択肢・ユーザーの列では並べ替えが委任されない"),
        new("role", "ログインした人の役割", "LookUp(権限, メール = User().Email).役割.Value", null, "権限リストを引いて表示を切り替える (メール列にインデックス)"),
        new("child", "選んだ依頼の作業記録", "Filter(作業記録, 対象依頼.Id = galRequests.Selected.ID)", null, "1 画面に 2 つのリスト: 親の選択で子を絞る (参照列の .Id)"),
        new("join", "部署名の列を足す", "AddColumns(Filter(依頼, 状態.Value = \"受付\"), 部署名, 部署.Value)", "Filter(依頼, 状態.Value = \"受付\")",
            "AddColumns はデータソースには委任されない。ギャラリーの中で ThisItem.部署.Value を表示すれば足りる"),
    ];

    public static QueryResult Run(string formula, SampleData data, AppUser user, int rowLimit, QueryPreset? preset = null)
    {
        DelegationReport report;
        FxNode node;
        try
        {
            node = FxParser.Parse(formula);
        }
        catch (FxSyntaxException ex)
        {
            report = new DelegationReport([], [], new HashSet<FxNode>(), []);
            return new QueryResult(preset, formula, report, null, null, rowLimit, 0, $"構文エラー: {ex.Message}");
        }
        report = Delegation.AnalyzeSharePoint(node, data.List);
        var ev = NewEvaluator(data, user, rowLimit);
        foreach (var t in report.Truncate) ev.Truncate.Add(t);
        var truth = NewEvaluator(data, user, int.MaxValue);
        try
        {
            var v = ev.Eval(node);
            var tv = truth.Eval(node);
            return new QueryResult(preset, formula, report, v, tv, rowLimit, ev.RowsRead, null);
        }
        catch (Exception ex) when (ex is FxEvalException || ex.InnerException is FxEvalException)
        {
            if (ex.InnerException is FxEvalException inner) ex = inner;
            return new QueryResult(preset, formula, report, null, null, rowLimit, ev.RowsRead, "計算エラー: " + ex.Message);
        }
    }

    public static FxEvaluator NewEvaluator(SampleData data, AppUser user, int rowLimit)
    {
        var ev = new FxEvaluator(data.Lists) { RowLimit = rowLimit, CurrentUser = user };
        foreach (var (k, v) in Controls()) ev.Globals[k] = v;
        return ev;
    }

    /// <summary>結果を 1 行で (表なら件数と先頭の件名)。</summary>
    public static string Describe(object? v) => v switch
    {
        null => "(空)",
        FxTable t => $"{t.Rows.Count:N0} 件" + (t.Rows.Count > 0 ? $" (先頭: {Label(t.Rows[0])})" : ""),
        Dictionary<string, object?> r => Label(r),
        double d => d.ToString("N0"),
        _ => FxEvaluator.Str(v),
    };

    private static string Label(Dictionary<string, object?> r) =>
        r.TryGetValue("件名", out var s) ? $"#{FxEvaluator.Str(r.GetValueOrDefault("ID"))} {FxEvaluator.Str(s)}" :
        r.TryGetValue("内容", out var c) ? FxEvaluator.Str(c) :
        r.TryGetValue("氏名", out var n) ? FxEvaluator.Str(n) : string.Join(",", r.Values.Take(2).Select(FxEvaluator.Str));
}
