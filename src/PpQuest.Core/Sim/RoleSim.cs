using PpQuest.Core.Fx;
using PpQuest.Core.Knowledge;

namespace PpQuest.Core.Sim;

/// <summary>役割で表示を切り替える規則 1 つ (コントロール.プロパティ = 式)。</summary>
public sealed record UiRule(string Control, string Label, string Property, string Formula);

/// <summary>ある人がアプリを開いたときの見え方。</summary>
public sealed record RoleView(
    AppUser User,
    string Role,
    IReadOnlyList<(UiRule Rule, string Value)> Ui,
    string ItemsFormula,
    QueryResult Items,
    int SpReadableUiOnly,
    int SpReadableItemLevel);

/// <summary>
/// ログインユーザーの役割で、画面の部品とギャラリーの中身を切り替える。
/// 役割は「権限」リストを User().Email で引いて決める (名前付き数式 CurrentRole)。
/// 大事な点: 表示を隠すのは「見せ方」で、セキュリティではない。SharePoint の権限で読めるものは、
/// 別の手段 (リストを直接開く・別のアプリ) で読めてしまう。だから機密の行は SharePoint 側でも権限を絞る。
/// </summary>
public static class RoleSim
{
    public const string RoleFormula = "Coalesce(LookUp(権限, メール = User().Email).役割.Value, \"一般\")";
    public const string DeptFormula = "LookUp(権限, メール = User().Email).部署.Value";

    public static readonly IReadOnlyList<UiRule> Rules =
    [
        new("btnNew", "新規依頼ボタン", "Visible", "true"),
        new("btnApprove", "承認ボタン", "Visible", "CurrentRole = \"承認者\" || CurrentRole = \"管理者\""),
        new("colAmount", "金額の列", "Visible", "CurrentRole <> \"一般\""),
        new("cmbAssignee", "担当者の選択", "DisplayMode", "If(CurrentRole = \"管理者\" || CurrentRole = \"承認者\", \"Edit\", \"View\")"),
        new("icoSecret", "機密の印", "Visible", "CurrentRole = \"管理者\" || CurrentRole = \"承認者\""),
        new("tabReport", "集計タブ", "Visible", "CurrentRole in [\"管理者\", \"承認者\"]"),
        new("btnAdmin", "管理画面へ", "Visible", "CurrentRole = \"管理者\""),
    ];

    /// <summary>役割ごとのギャラリーの Items (全部委任できる形)。直近 30 日に絞って 2,000 件を超えにくくする。</summary>
    public static string ItemsFormula(string role) => role switch
    {
        "管理者" => "Filter(依頼, 登録日時 >= DateAdd(Today(), -30))",
        "承認者" => "Filter(依頼, 部署.Value = CurrentDept, 登録日時 >= DateAdd(Today(), -30))",
        "担当者" => "Filter(依頼, 担当者.Email = User().Email, 登録日時 >= DateAdd(Today(), -30))",
        _ => "Filter(依頼, 依頼者.Email = User().Email, 登録日時 >= DateAdd(Today(), -30))",
    };

    /// <summary>名前付き数式と同じ値を、シミュレーターの全体変数に入れる。</summary>
    public static (string Role, string Dept) Resolve(SampleData d, AppUser u)
    {
        var ev = QueryLab.NewEvaluator(d, u, int.MaxValue);
        var role = FxEvaluator.Str(ev.Eval(FxParser.Parse(RoleFormula)));
        var dept = FxEvaluator.Str(ev.Eval(FxParser.Parse(DeptFormula)));
        return (role, dept);
    }

    public static RoleView View(SampleData d, AppUser u, int rowLimit = E1Facts.DataRowLimitDefault)
    {
        var (role, dept) = Resolve(d, u);
        var ev = QueryLab.NewEvaluator(d, u, rowLimit);
        ev.Globals["CurrentRole"] = role;
        ev.Globals["CurrentDept"] = dept;
        var ui = Rules.Select(r => (r, FxEvaluator.Str(ev.Eval(FxParser.Parse(r.Formula))))).ToList();
        var formula = ItemsFormula(role);
        var items = RunItems(d, u, formula, rowLimit, role, dept);
        return new RoleView(u, role, ui, formula, items, d.Requests.Count, ReadableItemLevel(d, u, role));
    }

    private static QueryResult RunItems(SampleData d, AppUser u, string formula, int rowLimit, string role, string dept)
    {
        var node = FxParser.Parse(formula);
        var report = Delegation.AnalyzeSharePoint(node, d.List);
        var ev = QueryLab.NewEvaluator(d, u, rowLimit);
        var truth = QueryLab.NewEvaluator(d, u, int.MaxValue);
        foreach (var e in new[] { ev, truth })
        {
            e.Globals["CurrentRole"] = role;
            e.Globals["CurrentDept"] = dept;
        }
        foreach (var t in report.Truncate) ev.Truncate.Add(t);
        return new QueryResult(null, formula, report, ev.Eval(node), truth.Eval(node), rowLimit, ev.RowsRead, null);
    }

    /// <summary>機密の行だけに固有の権限を付けた設計で、この人が SharePoint で読める件数。</summary>
    public static int ReadableItemLevel(SampleData d, AppUser u, string role) =>
        d.Requests.Items.Count(r => !(bool)r["機密"]! || CanReadSecret(r, u, role));

    public static bool CanReadSecret(Dictionary<string, object?> r, AppUser u, string role) =>
        role == "管理者"
        || ((PersonValue)r["依頼者"]!).Email == u.Email
        || ((PersonValue)r["担当者"]!).Email == u.Email
        || role == "承認者" && ((LookupValue)r["部署"]!).Value == u.Department;

    /// <summary>固有の権限を持つ行の数 (全部に付けた場合と、機密だけに付けた場合)。</summary>
    public static (int All, int SecretOnly) UniquePermissionScopes(SampleData d) =>
        (d.Requests.Count, d.Requests.Items.Count(r => (bool)r["機密"]!));
}
