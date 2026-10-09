namespace PpQuest.Core.Sim;

/// <summary>SharePoint の列の種類 (Power Apps から見た型の分類も兼ねる)。</summary>
public enum SpType
{
    Text,
    Note,
    Number,
    Currency,
    DateTime,
    Boolean,
    Choice,
    Lookup,
    Person,
    Id,
}

/// <summary>Power Apps 側の型の分類 (Microsoft Learn の SharePoint 委任表の列)。</summary>
public enum FxKind
{
    Number,
    Text,
    Boolean,
    DateTime,
    Complex,
}

public sealed record SpColumn(string Name, SpType Type, string? LookupList = null, string[]? Choices = null, bool Indexed = false, string Internal = "")
{
    /// <summary>Power Apps での型 (Learn「Power Apps data type mappings」)。</summary>
    public FxKind Kind => Type switch
    {
        SpType.Number or SpType.Currency or SpType.Id => FxKind.Number,
        SpType.Text or SpType.Note => FxKind.Text,
        SpType.Boolean => FxKind.Boolean,
        SpType.DateTime => FxKind.DateTime,
        _ => FxKind.Complex,
    };

    public string TypeName => Type switch
    {
        SpType.Text => "1 行テキスト",
        SpType.Note => "複数行テキスト",
        SpType.Number => "数値",
        SpType.Currency => "通貨",
        SpType.DateTime => "日付と時刻",
        SpType.Boolean => "はい/いいえ",
        SpType.Choice => "選択肢",
        SpType.Lookup => $"参照 ({LookupList})",
        SpType.Person => "ユーザー",
        _ => "ID",
    };
}

/// <summary>ユーザー列の値。委任できるのは Email と DisplayName だけ。</summary>
public sealed record PersonValue(string DisplayName, string Email, string Department, string JobTitle);

/// <summary>参照列の値 (参照先の ID と表示値)。</summary>
public sealed record LookupValue(int Id, string Value);

/// <summary>選択肢列の値。</summary>
public sealed record ChoiceValue(string Value);

/// <summary>1 つの SharePoint リスト (列と、ID 順の行)。</summary>
public sealed class SpList
{
    public required string Name { get; init; }
    public required string InternalName { get; init; }
    public required string Purpose { get; init; }
    public List<SpColumn> Columns { get; } = [];
    public List<Dictionary<string, object?>> Items { get; } = [];

    public SpColumn? Column(string name) => Columns.FirstOrDefault(c => c.Name == name);

    public int Count => Items.Count;
}

/// <summary>アプリが使うユーザー (役割と部署)。</summary>
public sealed record AppUser(string DisplayName, string Email, string Role, string Department, string JobTitle)
{
    public PersonValue Person => new(DisplayName, Email, Department, JobTitle);
}
