using System.Globalization;
using PpQuest.Core.Sim;

namespace PpQuest.Core.Fx;

public sealed class FxEvalException(string message) : Exception(message);

/// <summary>Power Fx の表 (行 = 列名 → 値)。</summary>
public sealed class FxTable(List<Dictionary<string, object?>> rows)
{
    public List<Dictionary<string, object?>> Rows { get; } = rows;
}

/// <summary>
/// 式を計算する。データソース (SharePoint リスト) は名前で引く。
/// <see cref="Truncate"/> に入っているデータソースの参照は、先頭 <see cref="RowLimit"/> 件だけを読む
/// (= 委任されない式で Power Apps が手元に持ってくる件数)。
/// </summary>
public sealed class FxEvaluator
{
    private readonly Dictionary<string, SpList> _sources;
    private readonly Stack<Dictionary<string, object?>> _rows = new();

    public Dictionary<string, object?> Globals { get; } = new(StringComparer.Ordinal);
    public int RowLimit { get; set; } = 500;
    public HashSet<FxNode> Truncate { get; } = new(ReferenceEqualityComparer.Instance);
    public AppUser? CurrentUser { get; set; }
    public DateTime Today { get; set; } = SampleData.Today;

    /// <summary>データソースから実際に読み出した行数の合計 (通信量のめやす)。</summary>
    public int RowsRead { get; private set; }

    public FxEvaluator(IEnumerable<SpList> sources)
    {
        _sources = sources.ToDictionary(s => s.Name, StringComparer.Ordinal);
        foreach (var s in sources) _sources.TryAdd(s.InternalName, s);
        Globals["SortOrder"] = new Dictionary<string, object?> { ["Ascending"] = "Ascending", ["Descending"] = "Descending" };
        Globals["TimeUnit"] = new Dictionary<string, object?> { ["Days"] = "Days", ["Months"] = "Months", ["Years"] = "Years" };
    }

    public bool IsSource(string name) => _sources.ContainsKey(name);

    public SpList? Source(string name) => _sources.GetValueOrDefault(name);

    public object? Eval(FxNode n)
    {
        switch (n)
        {
            case NumNode num: return num.Value;
            case StrNode s: return s.Value;
            case BoolNode b: return b.Value;
            case RecordNode r: return r.Fields.ToDictionary(f => f.Name, f => Eval(f.Value));
            case TableNode t:
                return new FxTable(t.Items.Select(i => Eval(i) is Dictionary<string, object?> rec ? rec : new Dictionary<string, object?> { ["Value"] = Eval(i) }).ToList());
            case IdentNode id: return Resolve(id);
            case DotNode d: return Field(Eval(d.Target), d.Field, d);
            case UnaryNode u:
                var v = Eval(u.Operand);
                return u.Op == "!" ? !Truthy(v) : -Num(v);
            case BinaryNode bin: return Binary(bin);
            case CallNode c: return Call(c);
            default: throw new FxEvalException("計算できない式");
        }
    }

    private object? Resolve(IdentNode id)
    {
        foreach (var row in _rows)
            if (row.TryGetValue(id.Name, out var v)) return v;
        if (id.Name == "ThisRecord" && _rows.Count > 0) return _rows.Peek();
        if (Globals.TryGetValue(id.Name, out var g)) return g;
        if (_sources.TryGetValue(id.Name, out var src))
        {
            var items = Truncate.Contains(id) ? src.Items.Take(RowLimit) : src.Items;
            var list = items.ToList();
            RowsRead += list.Count;
            return new FxTable(list);
        }
        if (id.Name is "Blank") return null;
        throw new FxEvalException($"「{id.Name}」が見つかりません");
    }

    private static object? Field(object? target, string field, FxNode at)
    {
        switch (target)
        {
            case null: return null;
            case ChoiceValue c when field == "Value": return c.Value;
            case LookupValue l: return field switch { "Id" => (double)l.Id, "Value" => l.Value, _ => throw new FxEvalException($"参照列に「{field}」はありません") };
            case PersonValue p:
                return field switch
                {
                    "DisplayName" => p.DisplayName,
                    "Email" => p.Email,
                    "Department" => p.Department,
                    "JobTitle" => p.JobTitle,
                    _ => throw new FxEvalException($"ユーザー列に「{field}」はありません"),
                };
            case Dictionary<string, object?> rec:
                if (rec.TryGetValue(field, out var v)) return v;
                throw new FxEvalException($"レコードに「{field}」はありません");
            case FxTable t:
                // 表.列 = その列だけの表
                return new FxTable(t.Rows.Select(r => new Dictionary<string, object?> { ["Value"] = r.GetValueOrDefault(field) }).ToList());
            case string s when at is DotNode { Target: IdentNode { Name: "SortOrder" } }:
                return s;
            default:
                throw new FxEvalException($"「{field}」を取り出せない値です");
        }
    }

    public static bool Truthy(object? v) => v switch
    {
        bool b => b,
        null => false,
        double d => d != 0,
        string s => s.Length > 0,
        _ => true,
    };

    public static double Num(object? v) => v switch
    {
        double d => d,
        int i => i,
        bool b => b ? 1 : 0,
        null => 0,
        string s when double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) => d,
        DateTime dt => dt.ToOADate(),
        _ => throw new FxEvalException("数値にできない値です"),
    };

    public static string Str(object? v) => v switch
    {
        null => "",
        string s => s,
        double d => d.ToString(CultureInfo.InvariantCulture),
        bool b => b ? "true" : "false",
        DateTime dt => dt.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture),
        ChoiceValue c => c.Value,
        LookupValue l => l.Value,
        PersonValue p => p.DisplayName,
        _ => v.ToString() ?? "",
    };

    private static bool Same(object? a, object? b)
    {
        if (a is null || b is null) return a is null && (b is null || b is string { Length: 0 }) || b is null && a is string { Length: 0 };
        if (a is DateTime da && b is DateTime db) return da == db;
        if (a is double || b is double || a is int || b is int) return Num(a) == Num(b);
        if (a is bool ba && b is bool bb) return ba == bb;
        return Str(a) == Str(b);
    }

    private static int Compare(object? a, object? b)
    {
        if (a is DateTime da && b is DateTime db) return da.CompareTo(db);
        if (a is string sa && b is string sb) return string.CompareOrdinal(sa, sb);
        if (a is ChoiceValue or LookupValue or PersonValue || b is ChoiceValue or LookupValue or PersonValue) return string.CompareOrdinal(Str(a), Str(b));
        if (a is null && b is null) return 0;
        return Num(a).CompareTo(Num(b));
    }

    private object? Binary(BinaryNode b)
    {
        if (b.Op == ";") { Eval(b.Left); return Eval(b.Right); }
        if (b.Op == "&&") return Truthy(Eval(b.Left)) && Truthy(Eval(b.Right));
        if (b.Op == "||") return Truthy(Eval(b.Left)) || Truthy(Eval(b.Right));
        var l = Eval(b.Left);
        var r = Eval(b.Right);
        return b.Op switch
        {
            "=" => Same(l, r),
            "<>" => !Same(l, r),
            "<" => Compare(l, r) < 0,
            ">" => Compare(l, r) > 0,
            "<=" => Compare(l, r) <= 0,
            ">=" => Compare(l, r) >= 0,
            "&" => Str(l) + Str(r),
            "+" => l is DateTime dl ? dl.AddDays(Num(r)) : Num(l) + Num(r),
            "-" => l is DateTime d1 && r is DateTime d2 ? (d1 - d2).TotalDays : l is DateTime d3 ? d3.AddDays(-Num(r)) : Num(l) - Num(r),
            "*" => Num(l) * Num(r),
            "/" => Num(r) == 0 ? throw new FxEvalException("0 で割りました") : Num(l) / Num(r),
            "in" => r is FxTable t ? t.Rows.Any(row => Same(row.Values.FirstOrDefault(), l)) : Str(r).Contains(Str(l), StringComparison.OrdinalIgnoreCase),
            "exactin" => r is FxTable t2 ? t2.Rows.Any(row => Str(row.Values.FirstOrDefault()) == Str(l)) : Str(r).Contains(Str(l), StringComparison.Ordinal),
            _ => throw new FxEvalException($"演算子 {b.Op}"),
        };
    }

    private FxTable Table(FxNode n) => Eval(n) as FxTable ?? throw new FxEvalException("表 (テーブル) が必要です");

    private T WithRow<T>(Dictionary<string, object?> row, Func<T> f)
    {
        _rows.Push(row);
        try { return f(); }
        finally { _rows.Pop(); }
    }

    private List<Dictionary<string, object?>> Where(FxTable t, IReadOnlyList<FxNode> preds) =>
        t.Rows.Where(r => WithRow(r, () => preds.All(p => Truthy(Eval(p))))).ToList();

    private static void Need(CallNode c, int min, int max = int.MaxValue)
    {
        if (c.Args.Count < min || c.Args.Count > max) throw new FxEvalException($"{c.Name} の引数の数が合いません");
    }

    private object? Call(CallNode c)
    {
        var a = c.Args;
        switch (c.Name)
        {
            case "Filter":
                Need(c, 2);
                return new FxTable(Where(Table(a[0]), a.Skip(1).ToList()));
            case "LookUp":
                {
                    Need(c, 2, 3);
                    var t = Table(a[0]);
                    var row = t.Rows.FirstOrDefault(r => WithRow(r, () => Truthy(Eval(a[1]))));
                    if (row is null) return null;
                    return a.Count == 3 ? WithRow(row, () => Eval(a[2])) : row;
                }
            case "Search":
                {
                    Need(c, 3);
                    var t = Table(a[0]);
                    var text = Str(Eval(a[1]));
                    var cols = a.Skip(2).Select(x => Str(Eval(x))).ToList();
                    if (text.Length == 0) return t;
                    return new FxTable(t.Rows.Where(r => cols.Any(col => Str(r.GetValueOrDefault(col)).Contains(text, StringComparison.OrdinalIgnoreCase))).ToList());
                }
            case "Sort":
                {
                    Need(c, 2, 3);
                    var t = Table(a[0]);
                    var desc = a.Count == 3 && Str(Eval(a[2])).Contains("Desc", StringComparison.OrdinalIgnoreCase);
                    var keyed = t.Rows.Select(r => (r, k: WithRow(r, () => Eval(a[1])))).ToList();
                    keyed.Sort((x, y) => desc ? Compare(y.k, x.k) : Compare(x.k, y.k));
                    return new FxTable(keyed.Select(x => x.r).ToList());
                }
            case "SortByColumns":
                {
                    Need(c, 2, 3);
                    var t = Table(a[0]);
                    var col = Str(Eval(a[1]));
                    var desc = a.Count == 3 && Str(Eval(a[2])).Contains("Desc", StringComparison.OrdinalIgnoreCase);
                    var rows = t.Rows.ToList();
                    rows.Sort((x, y) => desc ? Compare(y.GetValueOrDefault(col), x.GetValueOrDefault(col)) : Compare(x.GetValueOrDefault(col), y.GetValueOrDefault(col)));
                    return new FxTable(rows);
                }
            case "CountRows": Need(c, 1, 1); return (double)Table(a[0]).Rows.Count;
            case "CountIf": Need(c, 2); return (double)Where(Table(a[0]), a.Skip(1).ToList()).Count;
            case "Sum": case "Average": case "Max": case "Min":
                {
                    Need(c, 2, 2);
                    var vals = Table(a[0]).Rows.Select(r => WithRow(r, () => Num(Eval(a[1])))).ToList();
                    if (vals.Count == 0) return c.Name == "Sum" ? 0.0 : null;
                    return c.Name switch { "Sum" => vals.Sum(), "Average" => vals.Average(), "Max" => vals.Max(), _ => vals.Min() };
                }
            case "First": Need(c, 1, 1); return Table(a[0]).Rows.FirstOrDefault();
            case "Last": Need(c, 1, 1); return Table(a[0]).Rows.LastOrDefault();
            case "FirstN": Need(c, 1, 2); return new FxTable(Table(a[0]).Rows.Take(a.Count > 1 ? (int)Num(Eval(a[1])) : 1).ToList());
            case "AddColumns":
                {
                    Need(c, 3);
                    var t = Table(a[0]);
                    var outRows = new List<Dictionary<string, object?>>();
                    foreach (var r in t.Rows)
                    {
                        var n = new Dictionary<string, object?>(r);
                        for (var i = 1; i + 1 < a.Count; i += 2)
                        {
                            var name = a[i] is IdentNode id ? id.Name : Str(Eval(a[i]));
                            n[name] = WithRow(r, () => Eval(a[i + 1]));
                        }
                        outRows.Add(n);
                    }
                    return new FxTable(outRows);
                }
            case "ShowColumns":
                {
                    Need(c, 2);
                    var names = a.Skip(1).Select(x => x is IdentNode id ? id.Name : Str(Eval(x))).ToList();
                    return new FxTable(Table(a[0]).Rows.Select(r => names.ToDictionary(n => n, n => r.GetValueOrDefault(n))).ToList());
                }
            case "Distinct":
                {
                    Need(c, 2, 2);
                    var vals = Table(a[0]).Rows.Select(r => WithRow(r, () => Eval(a[1]))).Select(Str).Distinct().ToList();
                    return new FxTable(vals.Select(v => new Dictionary<string, object?> { ["Value"] = v }).ToList());
                }
            case "Concat":
                {
                    Need(c, 2, 3);
                    var sep = a.Count == 3 ? Str(Eval(a[2])) : "";
                    return string.Join(sep, Table(a[0]).Rows.Select(r => Str(WithRow(r, () => Eval(a[1])))));
                }
            case "If":
                {
                    Need(c, 2);
                    for (var i = 0; i + 1 < a.Count; i += 2)
                        if (Truthy(Eval(a[i]))) return Eval(a[i + 1]);
                    return a.Count % 2 == 1 ? Eval(a[^1]) : null;
                }
            case "Switch":
                {
                    Need(c, 3);
                    var v = Eval(a[0]);
                    for (var i = 1; i + 1 < a.Count; i += 2)
                        if (Same(v, Eval(a[i]))) return Eval(a[i + 1]);
                    return a.Count % 2 == 0 ? Eval(a[^1]) : null;
                }
            case "And": return a.All(x => Truthy(Eval(x)));
            case "Or": return a.Any(x => Truthy(Eval(x)));
            case "Not": Need(c, 1, 1); return !Truthy(Eval(a[0]));
            case "IsBlank": Need(c, 1, 1); return Eval(a[0]) is null or string { Length: 0 };
            case "IsEmpty": Need(c, 1, 1); return Table(a[0]).Rows.Count == 0;
            case "Blank": return null;
            case "Coalesce": return a.Select(Eval).FirstOrDefault(v => v is not null and not string { Length: 0 });
            case "StartsWith": Need(c, 2, 2); return Str(Eval(a[0])).StartsWith(Str(Eval(a[1])), StringComparison.OrdinalIgnoreCase);
            case "EndsWith": Need(c, 2, 2); return Str(Eval(a[0])).EndsWith(Str(Eval(a[1])), StringComparison.OrdinalIgnoreCase);
            case "Len": Need(c, 1, 1); return (double)Str(Eval(a[0])).Length;
            case "Upper": return Str(Eval(a[0])).ToUpperInvariant();
            case "Lower": return Str(Eval(a[0])).ToLowerInvariant();
            case "Left": Need(c, 2, 2); { var s = Str(Eval(a[0])); return s[..Math.Min(s.Length, (int)Num(Eval(a[1])))]; }
            case "Value": Need(c, 1, 2); return Num(Eval(a[0]));
            case "Text":
                {
                    Need(c, 1, 2);
                    var v = Eval(a[0]);
                    if (a.Count == 2 && v is DateTime dt) return dt.ToString(Str(Eval(a[1])).Replace("mm", "MM").Replace("hh", "HH"), CultureInfo.InvariantCulture);
                    if (a.Count == 2 && v is double d) return d.ToString(Str(Eval(a[1])).Replace("[$-ja-JP]", ""), CultureInfo.InvariantCulture);
                    return Str(v);
                }
            case "Today": return Today;
            case "Now": return Today.AddHours(9);
            case "Date": Need(c, 3, 3); return new DateTime((int)Num(Eval(a[0])), (int)Num(Eval(a[1])), (int)Num(Eval(a[2])));
            case "DateAdd":
                {
                    Need(c, 2, 3);
                    var dt = Eval(a[0]) is DateTime x ? x : throw new FxEvalException("DateAdd の 1 つ目は日付です");
                    var n = Num(Eval(a[1]));
                    var unit = a.Count == 3 ? Str(Eval(a[2])) : "Days";
                    return unit.Contains("Month", StringComparison.OrdinalIgnoreCase) ? dt.AddMonths((int)n) : unit.Contains("Year", StringComparison.OrdinalIgnoreCase) ? dt.AddYears((int)n) : dt.AddDays(n);
                }
            case "DateDiff":
                {
                    Need(c, 2, 3);
                    var d1 = (DateTime)Eval(a[0])!;
                    var d2 = (DateTime)Eval(a[1])!;
                    return Math.Floor((d2.Date - d1.Date).TotalDays);
                }
            case "User":
                {
                    var u = CurrentUser;
                    return new Dictionary<string, object?> { ["Email"] = u?.Email, ["FullName"] = u?.DisplayName, ["Image"] = null };
                }
            case "ColorValue": return Str(Eval(a[0]));
            case "RGBA": return $"rgba({Num(Eval(a[0]))},{Num(Eval(a[1]))},{Num(Eval(a[2]))},{Num(Eval(a[3]))})";
            case "With":
                {
                    Need(c, 2, 2);
                    var rec = Eval(a[0]) as Dictionary<string, object?> ?? throw new FxEvalException("With の 1 つ目はレコードです");
                    return WithRow(rec, () => Eval(a[1]));
                }
            default:
                throw new FxEvalException($"このシミュレーターでは関数「{c.Name}」を計算できません");
        }
    }

    /// <summary>このシミュレーターで計算できる関数。</summary>
    public static readonly IReadOnlySet<string> Supported = new HashSet<string>
    {
        "Filter", "LookUp", "Search", "Sort", "SortByColumns", "CountRows", "CountIf", "Sum", "Average", "Max", "Min", "First", "Last", "FirstN",
        "AddColumns", "ShowColumns", "Distinct", "Concat", "If", "Switch", "And", "Or", "Not", "IsBlank", "IsEmpty", "Blank", "Coalesce",
        "StartsWith", "EndsWith", "Len", "Upper", "Lower", "Left", "Value", "Text", "Today", "Now", "Date", "DateAdd", "DateDiff", "User",
        "ColorValue", "RGBA", "With",
    };
}
