namespace PpQuest.Core.Content;

/// <summary>
/// 1 コマ分の解説。画面上のアニメーション (Scene) と、下の会話窓に出す台詞の組。
/// 台詞の {key} は <see cref="SimFacts"/> の値 (シミュレーターで計算した値) に置き換えて表示する。
/// </summary>
public sealed record Beat(string Scene, string Speaker, string Text);

/// <summary>ステージ終わりのクイズ 1 問。Answer は Choices の添字。</summary>
public sealed record QuizQuestion(string Question, string[] Choices, int Answer, string Explanation);

/// <summary>図鑑に載る用語。クリアしたステージの用語だけ読める。</summary>
public sealed record Term(string Word, string Description, int Stage);

public sealed class Stage
{
    public required int No { get; init; }
    public required string Title { get; init; }
    public required string MapName { get; init; }
    public required Phase Phase { get; init; }
    public required string Goal { get; init; }
    public required IReadOnlyList<Beat> Beats { get; init; }
    public required IReadOnlyList<QuizQuestion> Quiz { get; init; }
    public required IReadOnlyList<Term> Terms { get; init; }
}

/// <summary>旅の地方 (ライセンスから運用まで)。</summary>
public enum Phase
{
    License,
    Data,
    App,
    Security,
    Flow,
    Ops,

    /// <summary>再雇用支援編 (ステージ 11〜)。</summary>
    Rehire,
}

public static class PhaseText
{
    public static string Name(Phase p) => p switch
    {
        Phase.License => "ライセンス",
        Phase.Data => "リスト",
        Phase.App => "アプリ",
        Phase.Security => "権限",
        Phase.Flow => "フロー",
        Phase.Ops => "運用",
        _ => "再雇用",
    };
}
