using PpQuest.Core.Sim;

namespace PpQuest.Core.Fx;

/// <summary>委任できない理由 1 つ。Rule は根拠 (Microsoft Learn のどの記述か)。</summary>
public sealed record DelegationIssue(string Where, string Reason, string Fix, string Rule);

public sealed record DelegationReport(IReadOnlyList<DelegationIssue> Issues, IReadOnlyList<string> Notes, IReadOnlySet<FxNode> Truncate, IReadOnlyList<string> Sources)
{
    public bool Delegable => Issues.Count == 0;
}

/// <summary>
/// SharePoint を相手にしたときの委任の判定。根拠は Microsoft Learn
/// 「Connect to SharePoint from a canvas app」の委任表 (2025-03-14 版) と「Understand delegation in a canvas app」(2026-01-13 版)。
/// ・Filter / LookUp / Sort / SortByColumns は委任できる。Search・集計 (CountRows・Sum など) は SharePoint の表に無い。
/// ・比較 &lt; &lt;= &lt;&gt; &gt; &gt;=: 数値と日付は可、テキストと真偽は不可。= はすべての型で可。
/// ・StartsWith はテキストで可 (選択肢・参照の項目では不可)。IsBlank は不可 (= Blank() なら可)。Not は不可。And/Or は可。
/// ・ID 列は = だけ。ユーザー列で委任できるのは Email と DisplayName だけ。
/// </summary>
public static class Delegation
{
    public const string RuleSp = "Learn「SharePoint の委任できる関数と操作」の表";
    public const string RuleGeneral = "Learn「キャンバスアプリの委任」";
    public const string RuleShaping = "Learn「AddColumns / ShowColumns」(データソースでは委任されない)";

    private static readonly HashSet<string> TableArgFns =
    [
        "Filter", "LookUp", "Search", "Sort", "SortByColumns", "CountRows", "CountIf", "Sum", "Average", "Max", "Min",
        "First", "Last", "FirstN", "AddColumns", "ShowColumns", "Distinct", "Concat",
    ];

    public static DelegationReport AnalyzeSharePoint(FxNode root, Func<string, SpList?> source)
    {
        var issues = new List<DelegationIssue>();
        var notes = new List<string>();
        var trunc = new HashSet<FxNode>(ReferenceEqualityComparer.Instance);
        var sources = new List<string>();
        var done = new HashSet<FxNode>(ReferenceEqualityComparer.Instance);
        var pending = new List<FxNode>();
        Walk(root);
        return new DelegationReport(issues, notes.Distinct().ToList(), trunc, sources.Distinct().ToList());

        void Walk(FxNode n)
        {
            if (done.Contains(n)) return;
            if (n is CallNode c && TableArgFns.Contains(c.Name) && c.Args.Count > 0 && Base(c, source) is { } bs)
            {
                AnalyzeChain(c, bs.Ident, bs.List);
                return;
            }
            foreach (var child in Children(n)) Walk(child);
        }

        void AnalyzeChain(CallNode outer, IdentNode baseIdent, SpList list)
        {
            sources.Add(list.Name);
            var before = issues.Count;
            var chain = new List<CallNode>();
            FxNode cur = outer;
            while (cur is CallNode cc && TableArgFns.Contains(cc.Name)) { chain.Add(cc); done.Add(cc); cur = cc.Args[0]; }
            foreach (var call in chain)
            {
                var where = call.Name;
                switch (call.Name)
                {
                    case "Filter":
                        foreach (var p in call.Args.Skip(1)) Pred(p, list, where);
                        break;
                    case "LookUp":
                        Pred(call.Args[1], list, where);
                        if (call.Args.Count == 3) WalkInner(call.Args[2]);
                        break;
                    case "First":
                        notes.Add("First は一般の委任一覧に入っている (先頭 1 件だけを頼む)");
                        break;
                    case "Sort":
                        if (call.Args.Count > 1)
                        {
                            if (ColRef(call.Args[1], list) is not { } sc || sc.Sub is not null)
                                issues.Add(new(where, "Sort の並べ替えのキーが列 1 つではない", "列名 1 つだけで並べ替える (式は使わない)", RuleGeneral));
                            else if (sc.Col.Kind == FxKind.Complex)
                                issues.Add(new(where, $"{sc.Col.TypeName}の列「{sc.Col.Name}」は Sort で委任されない", "テキスト・数値・日付の列で並べ替える", RuleSp));
                        }
                        break;
                    case "SortByColumns":
                        if (call.Args.Count > 1 && call.Args[1] is StrNode sn)
                        {
                            var col = list.Column(sn.Value);
                            if (col is null) issues.Add(new(where, $"列「{sn.Value}」がリストに無い", "列名を確かめる", RuleSp));
                            else if (col.Kind == FxKind.Complex) issues.Add(new(where, $"{col.TypeName}の列「{col.Name}」は SortByColumns で委任されない", "テキスト・数値・日付の列で並べ替える", RuleSp));
                        }
                        break;
                    case "Search":
                        issues.Add(new(where, "Search は SharePoint の委任表に無い (先頭の数百件だけを探す)", "Filter と StartsWith(列, 文字) に置き換える (前方一致になる)", RuleSp));
                        foreach (var x in call.Args.Skip(1)) WalkInner(x);
                        break;
                    case "CountRows":
                    case "CountIf":
                    case "Sum":
                    case "Average":
                    case "Max":
                    case "Min":
                        issues.Add(new(where, $"{call.Name} (集計) は SharePoint の委任表に無い", "件数はフローで数える・集計用のリストに保存する・件数が 2,000 件以内に収まる絞り込みにする", RuleSp));
                        break;
                    case "AddColumns":
                    case "ShowColumns":
                        issues.Add(new(where, $"{call.Name} はデータソースに対しては委任されない", "絞り込みを先に済ませ、表示に必要な分だけ手元で列を足す", RuleShaping));
                        break;
                    default:
                        issues.Add(new(where, $"{call.Name} は委任されない関数", "Filter・LookUp・Sort の組み合わせに直す", RuleGeneral));
                        break;
                }
            }
            if (issues.Count > before) trunc.Add(baseIdent);
            // 条件の中の別の問い合わせ (LookUp(権限, …) など) は、外側の判定が済んでから別に調べる
            var later = pending.ToList();
            pending.Clear();
            foreach (var x in later) Walk(x);
        }

        void WalkInner(FxNode n) => pending.Add(n);

        void Pred(FxNode p, SpList list, string where)
        {
            switch (p)
            {
                case BinaryNode { Op: "&&" or "||" } b:
                    Pred(b.Left, list, where);
                    Pred(b.Right, list, where);
                    return;
                case CallNode { Name: "And" or "Or" } ao:
                    foreach (var x in ao.Args) Pred(x, list, where);
                    return;
                case UnaryNode { Op: "!" }:
                case CallNode { Name: "Not" }:
                    issues.Add(new(where, "Not (!) は SharePoint に委任されない", "条件を反対の比較に書き換える (例: 状態.Value <> \"完了\" ではなく対象の値を = で並べる)", RuleSp));
                    return;
            }
            if (Independent(p, list))
            {
                WalkInner(p);
                return;
            }
            switch (p)
            {
                case BinaryNode { Op: "in" or "exactin" } bi:
                    issues.Add(new(where, $"「{bi.Op}」は SharePoint の委任表に無い", "値ごとに = を並べて Or でつなぐ", RuleSp));
                    return;
                case BinaryNode b when b.Op is "=" or "<>" or "<" or ">" or "<=" or ">=":
                    {
                        var (colSide, other) = ColRef(b.Left, list) is { } l ? (l, b.Right) : ColRef(b.Right, list) is { } r ? (r, b.Left) : default;
                        if (colSide is null)
                        {
                            issues.Add(new(where, "列に計算をかけた比較は委任されない", "列そのものと値を比べる形にする", RuleGeneral));
                            return;
                        }
                        if (!Independent(other, list))
                        {
                            issues.Add(new(where, "列と列を比べる条件は委任されない", "片方を値 (定数・変数) にする", RuleGeneral));
                            return;
                        }
                        WalkInner(other);
                        CheckCompare(b.Op, colSide, where);
                        return;
                    }
                case CallNode { Name: "StartsWith" } sw when sw.Args.Count == 2:
                    {
                        var cr = ColRef(sw.Args[0], list);
                        if (cr is null || !Independent(sw.Args[1], list))
                        {
                            issues.Add(new(where, "StartsWith の 1 つ目が列そのものではない", "StartsWith(列, 探す文字) の形にする", RuleSp));
                            return;
                        }
                        var kind = SubKind(cr, where);
                        if (kind is null) return;
                        if (cr.Col.Type is SpType.Choice or SpType.Lookup && cr.Sub is not null)
                            issues.Add(new(where, $"{cr.Col.TypeName}の列「{cr.Col.Name}」の項目には StartsWith が委任されない", "= で比べる", RuleSp + " (注 5)"));
                        else if (kind != FxKind.Text)
                            issues.Add(new(where, "StartsWith はテキストの列でだけ委任される", "テキストの列で使う", RuleSp));
                        return;
                    }
                case CallNode { Name: "IsBlank" } ib when ib.Args.Count == 1 && ColRef(ib.Args[0], list) is not null:
                    issues.Add(new(where, "IsBlank は SharePoint に委任されない", "列 = Blank() と書く (空文字 \"\" は空とみなされない点に注意)", RuleSp + " (注 4)"));
                    return;
                case CallNode { Name: "EndsWith" }:
                    issues.Add(new(where, "EndsWith は SharePoint の委任表に無い", "StartsWith に変えるか、末尾の値を別の列に持つ", RuleSp));
                    return;
            }
            if (ColRef(p, list) is { } boolCol && boolCol.Col.Type == SpType.Boolean) return;
            issues.Add(new(where, "列を使った関数の式 (Len・Text・Left など) は委任されない", "列そのものを比べる形に直す・必要なら計算結果を列に保存する", RuleGeneral));
        }

        void CheckCompare(string op, ColRefInfo c, string where)
        {
            if (c.Col.Type == SpType.Id && op != "=")
            {
                issues.Add(new(where, "ID 列は = でだけ委任される (中身はテキスト)", "範囲で絞るなら作成日時や別の数値列を使う", RuleSp + " (注 3)"));
                return;
            }
            var kind = SubKind(c, where);
            if (kind is null) return;
            if (op == "=") return;
            if (kind is FxKind.Text or FxKind.Boolean)
                issues.Add(new(where, $"{(kind == FxKind.Text ? "テキスト" : "真偽")}に「{op}」は委任されない", "= で比べる (テキストの前方一致なら StartsWith)", RuleSp));
        }

        FxKind? SubKind(ColRefInfo c, string where)
        {
            switch (c.Col.Type)
            {
                case SpType.Person:
                    if (c.Sub is "Email" or "DisplayName") return FxKind.Text;
                    issues.Add(new(where, c.Sub is null ? $"ユーザー列「{c.Col.Name}」はそのままでは比べられない" : $"ユーザー列の「{c.Sub}」は委任されない", "「.Email」か「.DisplayName」で比べる", RuleSp + " (注 2)"));
                    return null;
                case SpType.Choice:
                    if (c.Sub == "Value") return FxKind.Text;
                    issues.Add(new(where, $"選択肢列「{c.Col.Name}」は「.Value」を付けて比べる", $"{c.Col.Name}.Value = \"…\"", RuleSp));
                    return null;
                case SpType.Lookup:
                    if (c.Sub == "Id") return FxKind.Number;
                    if (c.Sub == "Value") return FxKind.Text;
                    issues.Add(new(where, $"参照列「{c.Col.Name}」は「.Id」か「.Value」で比べる", $"{c.Col.Name}.Id = …", RuleSp));
                    return null;
                default:
                    return c.Col.Kind;
            }
        }
    }

    private sealed record ColRefInfo(SpColumn Col, string? Sub);

    private static ColRefInfo? ColRef(FxNode n, SpList list) => n switch
    {
        IdentNode id when list.Column(id.Name) is { } c => new ColRefInfo(c, null),
        DotNode { Target: IdentNode { Name: "ThisRecord" }, Field: var f } when list.Column(f) is { } c2 => new ColRefInfo(c2, null),
        DotNode { Target: IdentNode id2, Field: var sub } when list.Column(id2.Name) is { } c3 => new ColRefInfo(c3, sub),
        _ => null,
    };

    /// <summary>行 (レコード) によらず値が決まる式か (= 定数としてデータソースに送れる)。入れ子の別データソースの問い合わせは中を見ない。</summary>
    private static bool Independent(FxNode n, SpList list) => n switch
    {
        IdentNode id => list.Column(id.Name) is null && id.Name != "ThisRecord",
        CallNode c when TableArgFns.Contains(c.Name) && c.Args.Count > 0 => c.Args.Skip(1).All(_ => true) && FirstIsOther(c, list),
        _ => Children(n).All(x => Independent(x, list)),
    };

    private static bool FirstIsOther(CallNode c, SpList list) => c.Args[0] switch
    {
        IdentNode id => id.Name != list.Name,
        CallNode inner when TableArgFns.Contains(inner.Name) => FirstIsOther(inner, list),
        _ => true,
    };

    /// <summary>問い合わせの鎖の根のデータソース。</summary>
    private static (IdentNode Ident, SpList List)? Base(CallNode c, Func<string, SpList?> source)
    {
        FxNode cur = c;
        while (cur is CallNode cc && TableArgFns.Contains(cc.Name) && cc.Args.Count > 0) cur = cc.Args[0];
        return cur is IdentNode id && source(id.Name) is { } l ? (id, l) : null;
    }

    public static IEnumerable<FxNode> Children(FxNode n) => n switch
    {
        DotNode d => [d.Target],
        CallNode c => c.Args,
        BinaryNode b => [b.Left, b.Right],
        UnaryNode u => [u.Operand],
        RecordNode r => r.Fields.Select(f => f.Value),
        TableNode t => t.Items,
        _ => [],
    };
}
