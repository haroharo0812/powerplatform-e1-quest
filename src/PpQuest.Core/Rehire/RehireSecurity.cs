using PpQuest.Core.Knowledge;

namespace PpQuest.Core.Rehire;

/// <summary>権限の設計の比べ方。</summary>
public enum SecurityDesign
{
    /// <summary>リストは全社員が読める (サイトの権限のまま)。アプリの Visible で隠すだけ。現行ツールの「画面で隠す」感覚のまま移した形。</summary>
    UiOnly,

    /// <summary>申請リストを「自分が作成したアイテムのみ読み取り」にする。部署・支援担当には全件を読む権限を付ける。ほかのリストは全社員が読める。</summary>
    CreatorOnly,

    /// <summary>推奨と同じだが、部署向けの写しの版の履歴を取ったまま上書きする。非公開にした項目が過去の版に残る。</summary>
    ProjectionWithVersions,

    /// <summary>推奨: 写し (部署向け申請情報) + 行ごとの固有の権限 + 版の履歴なし + 書き込みはフロー経由。</summary>
    Recommended,

    /// <summary>
    /// 標準・ミニマム構成: 希望者と部署はアプリを使わず、申請は Microsoft Forms、部署の回答は承認 (メール)。
    /// 希望者はリストを一切読めない (自分の申請は Forms の回答の控えで見る)。部署は写しの自部署の行だけ。
    /// </summary>
    FormsBased,
}

/// <summary>SharePoint で「読めてしまう」もの 1 つ。Store はリスト名、Field は項目 (雇用条件などの塊はまとめて 1 つ)。</summary>
public sealed record Exposure(string Store, int AppId, string Field, bool ViaVersion);

/// <summary>ある人について、読めるものと、本来読めてはいけないのに読めるもの (漏れ)。</summary>
public sealed record AccessReport(RUser User, SecurityDesign Design, IReadOnlyList<Exposure> Readable, IReadOnlyList<Exposure> Leaks)
{
    public int ReadableApps => Readable.Select(e => e.AppId).Distinct().Count();
}

/// <summary>
/// 権限の検査。全員 × 全リスト × 全行 × 全項目を調べ、「本来読めてはいけないのに SharePoint で読める」組を数える。
/// アプリの画面に出るかではなく、リストを直接開いたとき (Microsoft Lists・検索・別のアプリ・Excel へのエクスポート) に読めるかを見る。
/// SharePoint には列単位の権限が無いので、行を読めればその行の全部の列を読める、として数える。
/// </summary>
public static class RehireSecurity
{
    public const string TermsBlock = "雇用条件 (賃金を含む)";
    public const string HrMemo = "支援担当のメモ・連絡";
    public const string IdBlock = "社員番号・生年月日";
    public const string AuditBlock = "経過の記録";

    public static string DesignName(SecurityDesign d) => d switch
    {
        SecurityDesign.UiOnly => "隠すだけ",
        SecurityDesign.CreatorOnly => "作成者のみ読取",
        SecurityDesign.ProjectionWithVersions => "写し(版あり)",
        SecurityDesign.FormsBased => "Forms方式",
        _ => "推奨",
    };

    public static string DesignNote(SecurityDesign d) => d switch
    {
        SecurityDesign.UiOnly => "リストはサイトの権限のまま (全社員が読める)。アプリの Visible で項目を隠す",
        SecurityDesign.CreatorOnly => "申請リストを「作成者のみ読み取り」に。部署にも全件を読む権限が要るので、部署は隠したい項目まで読める",
        SecurityDesign.ProjectionWithVersions => "写しを作るが、版の履歴を取ったまま上書き。非公開にした項目が過去の版に残る",
        SecurityDesign.FormsBased => "標準・ミニマム構成。希望者はリストを読めない (Forms の控えで確認)、部署は写しの自部署の行だけ。ほかは推奨と同じ",
        _ => "写し + 行の固有の権限 + 写しは版なし (非公開化は作り直し) + 書き込みはフロー",
    };

    /// <summary>本来の決まり: 誰がどの申請のどの項目を読んでよいか。</summary>
    public static bool Allowed(RehireWorld w, RUser u, int appId, string field)
    {
        if (u.Role == RRole.Hr) return true;
        var app = w.Applications.First(a => a.Id == appId);
        if (u.Role == RRole.Applicant)
            return app.Applicant.Email == u.Email && field is not (HrMemo or AuditBlock);
        // 受入部署: 自部署に提示された申請の、公開してよい項目だけ
        var presented = w.Cases.Any(c => c.App.Id == appId && c.Opening.Dept == u.Dept);
        return presented && RehireSchema.Fields.Any(f => f.Name == field) && w.IsPublished(appId, field);
    }

    /// <summary>リストに入っているもの (誰が読めるかとは別に、そこに何が書かれているか)。</summary>
    private static IEnumerable<(string Store, int AppId, string Field, bool Version, Func<RUser, bool> Recommended)> Contents(RehireWorld w)
    {
        bool Hr(RUser u) => u.Role == RRole.Hr;
        foreach (var a in w.Applications)
        {
            var owner = a.Applicant.Email;
            foreach (var f in RehireSchema.Fields)
                yield return ("再雇用申請", a.Id, f.Name, false, u => Hr(u) || u.Email == owner);
            yield return ("社員照合", a.Id, IdBlock, false, Hr);
        }
        foreach (var p in w.Projections)
        {
            var dept = p.Dept;
            foreach (var f in p.Current) yield return ("部署向け申請情報", p.AppId, f, false, u => Hr(u) || u.Role == RRole.Dept && u.Dept == dept);
            foreach (var f in p.History.Except(p.Current)) yield return ("部署向け申請情報", p.AppId, f, true, u => Hr(u) || u.Role == RRole.Dept && u.Dept == dept);
        }
        foreach (var c in w.Cases)
        {
            var dept = c.Opening.Dept;
            var owner = c.App.Applicant.Email;
            // 調整台帳の「表示名」は、氏名を公開している時だけ氏名を入れる (そうでなければ 候補者 #番号)
            if (w.IsPublished(c.App.Id, "氏名")) yield return ("調整台帳", c.App.Id, "氏名", false, u => Hr(u) || u.Role == RRole.Dept && u.Dept == dept);
            if (c.Terms.Count > 0)
            {
                yield return ("雇用条件", c.App.Id, TermsBlock, false, u => Hr(u) || u.Email == owner);
                yield return ("合意履歴", c.App.Id, TermsBlock, false, u => Hr(u) || u.Email == owner);
            }
            if (c.ContractIssued) yield return ("契約書", c.App.Id, TermsBlock, false, u => Hr(u) || u.Email == owner);
            yield return ("監査ログ", c.App.Id, AuditBlock, false, Hr);
        }
        foreach (var k in w.Contacts) yield return ("連絡履歴", k.AppId, HrMemo, false, Hr);
    }

    /// <summary>その設計で、その人が SharePoint で読めるもの。</summary>
    public static AccessReport Check(RehireWorld w, RUser u, SecurityDesign design)
    {
        var readable = new List<Exposure>();
        foreach (var (store, appId, field, version, rec) in Contents(w))
        {
            var can = design switch
            {
                // サイトの権限のまま: 全社員がすべて読める
                SecurityDesign.UiOnly => store != "部署向け申請情報",
                // 申請だけ作成者に絞る (部署・支援担当は全件)。写しは無い。ほかのリストは全社員
                SecurityDesign.CreatorOnly => store switch
                {
                    "部署向け申請情報" => false,
                    "再雇用申請" => u.Role != RRole.Applicant || w.Applications.First(a => a.Id == appId).Applicant.Email == u.Email,
                    _ => true,
                },
                SecurityDesign.ProjectionWithVersions => rec(u),
                SecurityDesign.FormsBased => !version && rec(u) && u.Role != RRole.Applicant && !(u.Role == RRole.Dept && store == "調整台帳"),
                _ => !version && rec(u),
            };
            if (can) readable.Add(new Exposure(store, appId, field, version));
        }
        var leaks = readable.Where(e => !Allowed(w, u, e.AppId, e.Field)).ToList();
        return new AccessReport(u, design, readable, leaks);
    }

    public static IReadOnlyList<AccessReport> CheckAll(RehireWorld w, SecurityDesign design) => w.Users.Select(u => Check(w, u, design)).ToList();

    /// <summary>推奨の設計で、本来読めるはずのものが読めない (足りない) 組。網羅性の確認 (漏れの反対)。</summary>
    public static IReadOnlyList<(RUser User, int AppId, string Field)> Missing(RehireWorld w, RUser u, SecurityDesign design = SecurityDesign.Recommended)
    {
        var r = Check(w, u, design).Readable.Select(e => (e.AppId, e.Field)).ToHashSet();
        var miss = new List<(RUser, int, string)>();
        foreach (var a in w.Applications)
            foreach (var f in RehireSchema.Fields)
                if (Allowed(w, u, a.Id, f.Name) && !r.Contains((a.Id, f.Name)))
                    miss.Add((u, a.Id, f.Name));
        return miss;
    }

    /// <summary>行ごとの固有の権限の数 (推奨の設計)。1 リストあたり推奨 5,000 まで。</summary>
    public static IReadOnlyList<(string List, int Scopes)> UniqueScopes(RehireWorld w) =>
    [
        ("再雇用申請", w.Applications.Count),
        ("部署募集", w.Openings.Count),
        ("部署向け申請情報", w.Projections.Count),
        ("調整台帳", w.Cases.Count),
        ("雇用条件", w.Cases.Sum(c => c.Terms.Count)),
        ("合意履歴", w.Agreements.Count),
        ("契約書", w.Cases.Count(c => c.ContractIssued)),
    ];

    /// <summary>年に何件の申請があると、何年で推奨の上限に届くか (いちばん多いリストで見る)。</summary>
    public static double YearsToLimit(RehireWorld w, int appsPerYear)
    {
        var perApp = UniqueScopes(w).Max(s => s.Scopes) / (double)Math.Max(1, w.Applications.Count);
        return E1Facts.UniquePermsRecommended / (perApp * appsPerYear);
    }
}

/// <summary>権限以外の漏れの確かめ (メールの本文など)。</summary>
public static class RehireChecks
{
    /// <summary>機微の項目の値 (3 文字以上) が本文か件名に入っている通知。0 件であるべき。</summary>
    public static IReadOnlyList<Notice> SensitiveMails(RehireWorld w)
    {
        var values = w.Applications.SelectMany(a => RehireSchema.Fields.Where(f => f.Sens == Sensitivity.Sensitive).Select(f => a.Get(f.Name)))
            .Where(v => v.Length >= 3).SelectMany(v => int.TryParse(v, out var n) ? new[] { v, n.ToString("N0") } : [v]).Distinct().ToList();
        return w.Notices.Where(n => values.Any(v => n.Body.Contains(v) || n.Subject.Contains(v))).ToList();
    }
}
