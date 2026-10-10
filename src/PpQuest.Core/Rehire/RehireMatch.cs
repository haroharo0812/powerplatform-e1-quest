namespace PpQuest.Core.Rehire;

/// <summary>申請 × 募集の相性。規程パターンが受入れ対象外なら候補にしない (Eligible = false)。</summary>
public sealed record MatchScore(RehireApplication App, Opening Opening, int Score, bool Eligible, IReadOnlyList<string> Reasons);

/// <summary>
/// マッチング (申請の入力と、部署の募集の入力を突き合わせる)。点数は目安で、決めるのは働き方支援担当。
/// 規程パターン (必須の条件) → 職種 30 点・勤務地 25 点・週日数 20 点・スキル 1 つ 10 点 (最大 25 点)。
/// アプリでは、進行中の申請と募集 (どちらも数十〜数百件) を手元に取ってから計算する。2,000 件を超える規模なら、フローで計算してリストに書く。
/// </summary>
public static class RehireMatch
{
    public const int JobPoint = 30, SitePoint = 25, DaysPoint = 20, SkillPoint = 10, SkillMax = 25;

    public static IReadOnlyList<string> SkillsOf(RehireApplication a) =>
        a.Get("スキル・経験").Split(['、', ',', '・'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    public static MatchScore Score(RehireApplication a, Opening o)
    {
        var reasons = new List<string>();
        if (!o.Patterns.Contains(a.Pattern))
            return new MatchScore(a, o, 0, false, [$"× 規程パターン {a.Pattern} はこの募集の受入れ対象外 ({string.Join("・", o.Patterns)})"]);
        reasons.Add($"○ 規程パターン {a.Pattern} を受け入れている");
        var score = 0;
        if (a.Get("希望職種") == o.Job) { score += JobPoint; reasons.Add($"+{JobPoint} 職種が一致 ({o.Job})"); }
        else reasons.Add($"  職種が違う (希望 {a.Get("希望職種")})");
        if (a.Get("希望勤務地") == o.Site) { score += SitePoint; reasons.Add($"+{SitePoint} 勤務地が一致 ({o.Site})"); }
        else reasons.Add($"  勤務地が違う (希望 {a.Get("希望勤務地")})");
        if (a.Days >= o.DaysMin && a.Days <= o.DaysMax) { score += DaysPoint; reasons.Add($"+{DaysPoint} 週 {a.Days} 日は募集の範囲内"); }
        else reasons.Add($"  週 {a.Days} 日は募集 ({o.DaysMin}〜{o.DaysMax} 日) の外");
        var hit = SkillsOf(a).Intersect(o.Skills).ToList();
        if (hit.Count > 0)
        {
            var sp = Math.Min(SkillMax, hit.Count * SkillPoint);
            score += sp;
            reasons.Add($"+{sp} スキルが一致 ({string.Join("・", hit)})");
        }
        return new MatchScore(a, o, score, true, reasons);
    }

    /// <summary>申請 1 件に合う募集 (点数の高い順。対象外は後ろ)。</summary>
    public static IReadOnlyList<MatchScore> ForApplication(RehireWorld w, RehireApplication a) =>
        w.Openings.Select(o => Score(a, o)).OrderByDescending(m => m.Eligible).ThenByDescending(m => m.Score).ThenBy(m => m.Opening.Id).ToList();

    /// <summary>募集 1 件に合う申請。</summary>
    public static IReadOnlyList<MatchScore> ForOpening(RehireWorld w, Opening o) =>
        w.Applications.Where(a => a.State is "受付" or "調整中").Select(a => Score(a, o))
            .OrderByDescending(m => m.Eligible).ThenByDescending(m => m.Score).ThenBy(m => m.App.Id).ToList();
}
