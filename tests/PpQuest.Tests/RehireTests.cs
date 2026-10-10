using PpQuest.App.Scenes;
using PpQuest.Core.Knowledge;
using PpQuest.Core.Rehire;

namespace PpQuest.Tests;

internal static class RShared
{
    public static readonly RehireWorld World = RehireData.Build();
}

public static class RehireDataTests
{
    [Test]
    public static void 題材は毎回同じで各状態がそろう()
    {
        var a = RehireData.Build();
        var b = RehireData.Build();
        Assert.Equal(48, a.Applications.Count);
        Assert.Equal(14, a.Openings.Count);
        Assert.Equal(a.Cases.Count, b.Cases.Count);
        Assert.Equal(a.Audit.Count, b.Audit.Count);
        for (var i = 0; i < a.Cases.Count; i++) Assert.Equal(a.Cases[i].State, b.Cases[i].State);
        foreach (var s in RehireStates.All) Assert.True(a.Cases.Any(c => c.State == s), "状態が無い: " + s);
        var statuses = a.Board().Select(p => p.Status).ToHashSet();
        foreach (var s in new[] { "未提示", "部署回答待ち", "条件調整中", "本人回答待ち", "最終確認待ち", "成約 (契約書待ち)", "契約済", "再提示が必要", "取下げ" })
            Assert.True(statuses.Contains(s), "進捗ボードの状況が無い: " + s);
    }

    [Test]
    public static void 監査ログは日時の順で全部の遷移が残る()
    {
        var w = RShared.World;
        for (var i = 1; i < w.Audit.Count; i++) Assert.True(w.Audit[i].At >= w.Audit[i - 1].At, $"監査ログ {i} が前後している");
        foreach (var c in w.Cases)
        {
            var log = w.Audit.Where(e => e.CaseId == c.Id && e.To.Length > 0).ToList();
            Assert.Equal(c.State, log[^1].To, $"調整 #{c.Id} の最後の記録");
        }
    }

    [Test]
    public static void リストと項目の形()
    {
        Assert.Equal(13, RehireSchema.Lists.Count);
        Assert.Equal(2, RehireSchema.Libraries.Count);
        foreach (var l in RehireSchema.Lists)
        {
            Assert.True(l.InternalName.All(char.IsAsciiLetterOrDigit), l.InternalName);
            Assert.True(l.Columns.All(c => c.Internal.All(char.IsAsciiLetterOrDigit)), l.Name);
            Assert.Equal(l.Columns.Count, l.Columns.Select(c => c.Internal).Distinct().Count(), l.Name + " の内部名が重複");
            foreach (var c in l.Columns.Where(c => c.LookupList is not null))
                Assert.True(RehireSchema.List(c.LookupList!) is not null, $"{l.Name}.{c.Name} の参照先が無い");
        }
        foreach (var name in RehireSchema.Lists.Select(l => l.Name).Concat(RehireSchema.Libraries.Select(x => x.Name)))
            Assert.True(RehireSchema.Permissions.ContainsKey(name), "権限の決まりが無い: " + name);
        Assert.True(RehireSchema.Field("社員番号").Required && RehireSchema.Field("規程パターン").Required, "社員番号と規程パターンは必須");
        Assert.True(RehireSchema.Fields.Where(f => f.Sens == Sensitivity.Sensitive).All(f => !f.DefaultPublish), "機微は既定で非公開");
    }
}

public static class RehireApplyTests
{
    [Test]
    public static void 申請の入力例は正しいものだけ受け付ける()
    {
        var w = RehireData.Build();
        var cases = RehireData.InputCases(w);
        Assert.Equal(10, cases.Count);
        foreach (var c in cases)
        {
            var v = w.Validate(c.Caller, c.Values);
            Assert.Equal(c.ExpectOk, v.Ok, c.Title + ": " + string.Join("/", v.Errors));
            if (!c.ExpectOk) Assert.True(v.Errors.Count > 0, c.Title);
        }
        string Err(string title) => string.Join("/", w.Validate(cases.First(c => c.Title == title).Caller, cases.First(c => c.Title == title).Values).Errors);
        Assert.True(Err("社員番号が空").Contains("社員番号は必須"));
        Assert.True(Err("社員番号が 5 桁").Contains("6 桁"));
        Assert.True(Err("他人の社員番号").Contains("一致しません"));
        Assert.True(Err("規程パターンを選んでいない").Contains("規程パターンは必須"));
        Assert.True(Err("廃止された規程パターン (Z)").Contains("廃止"));
        Assert.True(Err("週日数が規程の範囲外 (C で週 5 日)").Contains("3〜4"));
        Assert.True(Err("2 回目の申請 (受付済み)").Contains("受付済み"));
        Assert.True(Err("部署の担当者が申請しようとした").Contains("本人だけ"));
    }

    [Test]
    public static void 受け付けると本人と支援担当に知らせ二回目は断る()
    {
        var w = RehireData.Build();
        var ok = RehireData.InputCases(w)[0];
        var before = w.Notices.Count;
        var (app, check) = w.Submit(ok.Caller, new Dictionary<string, string>(ok.Values));
        Assert.True(check.Ok && app is not null);
        var sent = w.Notices.Skip(before).ToList();
        Assert.True(sent.Any(n => n.To.Email == ok.Caller.Email));
        Assert.Equal(w.HrUsers.Count(), sent.Count(n => n.To.Role == RRole.Hr));
        Assert.False(sent.Any(n => n.To.Role == RRole.Dept), "申請の時点では部署に知らせない");
        var (again, check2) = w.Submit(ok.Caller, new Dictionary<string, string>(ok.Values));
        Assert.Null(again);
        Assert.True(check2.Errors.Any(e => e.Contains("受付済み")));
    }

    [Test]
    public static void 募集は自部署だけ有効なパターンだけ()
    {
        var w = RehireData.Build();
        var dept = w.Users.First(u => u.Role == RRole.Dept);
        var other = RehireSchema.Depts.First(d => d != dept.Dept);
        Assert.True(w.RegisterOpening(dept, other, "事務", "x", "本社", ["A"], 3, 5, [], 1, RehireData.Today).Opening is null, "他部署の名前では作れない");
        Assert.True(w.RegisterOpening(dept, dept.Dept, "事務", "x", "本社", ["Z"], 3, 5, [], 1, RehireData.Today).Opening is null, "廃止のパターンは選べない");
        Assert.True(w.RegisterOpening(dept, dept.Dept, "事務", "x", "本社", [], 3, 5, [], 1, RehireData.Today).Opening is null, "パターンは 1 つ以上");
        Assert.True(w.RegisterOpening(w.Users.First(u => u.Role == RRole.Applicant), dept.Dept, "事務", "x", "本社", ["A"], 3, 5, [], 1, RehireData.Today).Opening is null);
        Assert.NotNull(w.RegisterOpening(dept, dept.Dept, "事務", "x", "本社", ["A", "C"], 3, 5, ["Excel"], 1, RehireData.Today).Opening);
    }
}

public static class RehireSecurityTests
{
    [Test]
    public static void 推奨の設計では誰にも漏れがなく足りない権限もない()
    {
        var w = RShared.World;
        foreach (var r in RehireSecurity.CheckAll(w, SecurityDesign.Recommended))
            Assert.Equal(0, r.Leaks.Count, $"{r.User}: {string.Join(",", r.Leaks.Take(3))}");
        foreach (var u in w.Users) Assert.Equal(0, RehireSecurity.Missing(w, u).Count, u.ToString());
    }

    [Test]
    public static void 希望者は自分の申請だけ_他人のものは一切読めない()
    {
        var w = RShared.World;
        foreach (var u in w.Users.Where(u => u.Role == RRole.Applicant))
        {
            var own = w.Applications.Where(a => a.Applicant.Email == u.Email).Select(a => a.Id).ToHashSet();
            var r = RehireSecurity.Check(w, u, SecurityDesign.Recommended);
            Assert.True(r.Readable.All(e => own.Contains(e.AppId)), u.Name + " が他人の申請を読める");
            Assert.True(r.Readable.Any(e => e.Store == "再雇用申請"), u.Name + " が自分の申請を読めない");
            Assert.False(r.Readable.Any(e => e.Store is "社員照合" or "連絡履歴" or "監査ログ" or "部署向け申請情報" or "調整台帳"));
        }
    }

    [Test]
    public static void 受入部署は提示された候補の公開項目だけ()
    {
        var w = RShared.World;
        foreach (var u in w.Users.Where(u => u.Role == RRole.Dept))
        {
            var r = RehireSecurity.Check(w, u, SecurityDesign.Recommended);
            var presented = w.Cases.Where(c => c.Opening.Dept == u.Dept).Select(c => c.App.Id).ToHashSet();
            Assert.True(r.Readable.All(e => presented.Contains(e.AppId)), u.Name);
            Assert.True(r.Readable.All(e => e.Store is "部署向け申請情報" or "調整台帳"), u.Name + " が写し以外を読める");
            Assert.True(r.Readable.All(e => w.IsPublished(e.AppId, e.Field)), u.Name + " が非公開の項目を読める");
            Assert.False(r.Readable.Any(e => RehireSchema.Field(e.Field).Sens == Sensitivity.Sensitive), u.Name + " が機微を読める");
        }
    }

    [Test]
    public static void 働き方支援担当はすべて読める()
    {
        var w = RShared.World;
        var r = RehireSecurity.Check(w, w.Hr, SecurityDesign.Recommended);
        Assert.Equal(w.Applications.Count, r.Readable.Where(e => e.Store == "再雇用申請").Select(e => e.AppId).Distinct().Count());
        foreach (var store in new[] { "部署向け申請情報", "調整台帳", "雇用条件", "合意履歴", "契約書", "監査ログ", "連絡履歴", "社員照合" })
            Assert.True(r.Readable.Any(e => e.Store == store), "働き方支援が読めない: " + store);
    }

    [Test]
    public static void 隠すだけや作成者のみ読取や版ありでは漏れる()
    {
        var w = RShared.World;
        int Sum(SecurityDesign d) => RehireSecurity.CheckAll(w, d).Sum(r => r.Leaks.Count);
        var ui = Sum(SecurityDesign.UiOnly);
        var creator = Sum(SecurityDesign.CreatorOnly);
        var version = Sum(SecurityDesign.ProjectionWithVersions);
        Assert.True(ui > creator && creator > version && version > 0, $"{ui} > {creator} > {version} > 0");
        // 作成者のみ読取でも、部署は機微の項目を読めてしまう
        var dept = w.Users.First(u => u.Role == RRole.Dept);
        Assert.True(RehireSecurity.Check(w, dept, SecurityDesign.CreatorOnly).Leaks.Any(e => e.Field == "健康上の配慮"));
        // 版ありの漏れは、あとから非公開にした項目 (誤って公開した等級・その人だけ伏せた自己PR) が過去の版に残ったもの
        var vl = RehireSecurity.CheckAll(w, SecurityDesign.ProjectionWithVersions).SelectMany(r => r.Leaks).ToList();
        Assert.True(vl.All(e => e.ViaVersion && e.Field is "現在の等級" or "自己PR"), string.Join(",", vl.Select(e => e.Field).Distinct()));
        Assert.True(vl.Any(e => e.Field == "現在の等級"));
    }

    [Test]
    public static void 公開項目の変更は理由と写しの作り直し()
    {
        var w = RehireData.Build();
        Assert.True(w.SetPublish(w.Hr, "健康上の配慮", true, "").Contains("理由"), "機微は理由が必須");
        Assert.True(w.SetPublish(w.Users.First(u => u.Role == RRole.Dept), "現職種", false, "x").Length > 0, "部署は変えられない");
        Assert.Equal("", w.SetPublish(w.Hr, "現職種", false, ""));
        Assert.True(w.Projections.All(p => !p.Current.Contains("現職種")), "写しから消える");
        Assert.Equal(0, RehireSecurity.CheckAll(w, SecurityDesign.Recommended).Sum(r => r.Leaks.Count));
        Assert.True(RehireSecurity.CheckAll(w, SecurityDesign.ProjectionWithVersions).SelectMany(r => r.Leaks).Any(e => e.Field == "現職種"), "版ありなら過去の版に残る");
        var p0 = w.Projections[0];
        Assert.Equal("", w.SetPublish(w.Hr, "氏名", false, "", p0.AppId));
        Assert.True(p0.DisplayName.StartsWith("候補者 #", StringComparison.Ordinal), "氏名を伏せると候補者 #番号");
        Assert.True(w.Audit.Any(e => e.Action.StartsWith("公開項目の変更: 現職種", StringComparison.Ordinal)), "変更は監査ログへ");
    }

    [Test]
    public static void 行の固有の権限は推奨の内側()
    {
        var w = RShared.World;
        Assert.True(RehireSecurity.UniqueScopes(w).All(s => s.Scopes < E1Facts.UniquePermsRecommended));
        var years = RehireSecurity.YearsToLimit(w, 80);
        Assert.True(years > 5 && years < 100, years.ToString());
    }

    [Test]
    public static void 通知メールに機微の値が入っていない()
    {
        var w = RShared.World;
        Assert.True(w.Notices.Count > 100);
        Assert.Equal(0, RehireChecks.SensitiveMails(w).Count);
        Assert.True(w.Notices.All(n => n.Body.Contains("https://apps.powerapps.com/play/")), "本文はアプリへのリンク");
    }
}

public static class RehireFlowTests
{
    private static (RehireWorld W, MatchCase C) Fresh()
    {
        var w = RehireData.Build();
        var app = w.Applications.First(a => w.Cases.All(c => c.App.Id != a.Id));
        var m = RehireMatch.ForApplication(w, app).First(x => x.Eligible);
        var (c, err) = w.Present(w.Hr, app, m.Opening);
        Assert.True(c is not null, err);
        return (w, c!);
    }

    private static TermsVersion Terms(MatchCase c, int? days = null)
    {
        var p = RehireSchema.Pattern(c.App.Pattern);
        return new TermsVersion(0, default, days ?? p.DaysMin, p.HoursPerDay, 230000, p.ContractMonths, c.Opening.Work, c.Opening.Site, c.Opening.StartDate);
    }

    [Test]
    public static void 違う役割の人の操作は断る()
    {
        var (w, c) = Fresh();
        var deptUser = w.DeptUsers(c.Opening.Dept).First();
        var otherDept = w.Users.First(u => u.Role == RRole.Dept && u.Dept != c.Opening.Dept);
        Assert.False(w.Act(w.Hr, c, "部署承認").Ok, "働き方支援は部署の代わりに回答できない");
        Assert.False(w.Act(otherDept, c, "部署承認").Ok, "他部署は回答できない");
        Assert.False(w.Act(c.App.Applicant, c, "部署承認").Ok);
        Assert.False(w.Act(deptUser, c, "部署否認", "").Ok, "否認は理由が必須");
        Assert.False(w.Act(deptUser, c, "本人合意").Ok, "状態が違う");
        Assert.True(w.Act(deptUser, c, "部署承認").Ok);
        Assert.False(w.Act(w.Hr, c, "条件提示", "", Terms(c, 9)).Ok, "規程パターンの日数の外");
        Assert.False(w.Act(deptUser, c, "条件提示", "", Terms(c)).Ok, "条件は働き方支援だけ");
        Assert.True(w.Act(w.Hr, c, "条件提示", "", Terms(c)).Ok);
        var other = w.Users.First(u => u.Role == RRole.Applicant && u.Email != c.App.Applicant.Email);
        Assert.False(w.Act(other, c, "本人合意").Ok, "他人の条件に回答できない");
        Assert.False(w.Act(w.Hr, c, "本人合意").Ok, "本人の代わりに合意できない");
        Assert.Equal(RehireStates.TermsOffered, c.State);
        Assert.False(w.Present(deptUser, c.App, c.Opening).Case is not null, "提示は働き方支援だけ");
    }

    [Test]
    public static void 申請から契約書まで通して版と合意の履歴が残る()
    {
        var (w, c) = Fresh();
        var dept = w.DeptUsers(c.Opening.Dept).First();
        var me = c.App.Applicant;
        Assert.True(w.Inbox(dept).Any(i => i.Case.Id == c.Id), "部署の対応待ちに出る");
        Assert.True(w.Act(dept, c, "部署承認").Ok);
        Assert.True(w.Act(w.Hr, c, "条件提示", "", Terms(c)).Ok);
        Assert.True(w.Inbox(me).Any(i => i.Case.Id == c.Id), "本人の対応待ちに出る");
        Assert.True(w.Act(me, c, "本人否認", "日数を減らしたい").Ok);
        Assert.Equal(RehireStates.Revising, c.State);
        Assert.True(w.Act(w.Hr, c, "条件提示", "", Terms(c)).Ok);
        Assert.Equal(2, c.Terms.Count);
        Assert.True(c.Terms.Select(t => t.Version).SequenceEqual([1, 2]), "版は 1, 2 (前の版を残す)");
        Assert.False(w.Act(w.Hr, c, "契約書発行").Ok, "成約の前には発行できない");
        Assert.True(w.Act(me, c, "本人合意").Ok);
        Assert.True(w.Act(w.Hr, c, "支援担当承認", "確認済み").Ok);
        Assert.Equal(RehireStates.Concluded, c.State);
        var r = RehireContract.Render(w, c);
        Assert.Equal(0, r.Unresolved.Count, string.Join(",", r.Unresolved));
        Assert.True(r.Html.Contains(c.App.Get("社員番号")) && r.Html.Contains("第 2 版"));
        Assert.True(w.Act(w.Hr, c, "契約書発行").Ok);
        Assert.Equal(RehireStates.Contracted, c.State);
        var ag = w.Agreements.Where(a => a.CaseId == c.Id).ToList();
        Assert.Equal(3, ag.Count);
        Assert.True(ag[0] is { Version: 1, Approved: false, Step: "本人の合意" });
        Assert.True(ag[1] is { Version: 2, Approved: true, Step: "本人の合意" });
        Assert.True(ag[2] is { Version: 2, Approved: true, Step: "働き方支援の承認" });
        Assert.True(w.Notices.Any(n => n.CaseId == c.Id && n.Event == "契約書" && n.To.Email == me.Email));
        var rep = RehireSecurity.Check(w, me, SecurityDesign.Recommended);
        Assert.True(rep.Readable.Any(e => e.Store == "契約書"), "本人は自分の契約書を読める");
        Assert.False(RehireSecurity.Check(w, dept, SecurityDesign.Recommended).Readable.Any(e => e.Store is "契約書" or "雇用条件"), "部署は条件と契約書を読めない");
    }

    [Test]
    public static void 取下げと働きかけ()
    {
        var (w, c) = Fresh();
        var (k, err) = w.Reach(w.Hr, c, false, "回答のお願い");
        Assert.True(k is not null, err);
        Assert.Equal(c.Opening.Dept, k!.To.Dept);
        Assert.True(w.Reach(c.App.Applicant, c, false, "x").Contact is null, "働きかけは働き方支援だけ");
        Assert.True(w.Act(w.Hr, c, "取下げ", "本人の辞退").Ok);
        Assert.True(c.Closed);
        Assert.False(w.Act(w.DeptUsers(c.Opening.Dept).First(), c, "部署承認").Ok, "閉じた調整は動かない");
    }

    [Test]
    public static void マッチングは規程パターンが必須()
    {
        var w = RShared.World;
        foreach (var a in w.Applications.Take(20))
        {
            var ms = RehireMatch.ForApplication(w, a);
            Assert.Equal(w.Openings.Count, ms.Count);
            foreach (var m in ms) Assert.Equal(m.Opening.Patterns.Contains(a.Pattern), m.Eligible);
            for (var i = 1; i < ms.Count; i++)
                if (ms[i].Eligible) Assert.True(ms[i - 1].Score >= ms[i].Score);
            Assert.True(ms.All(m => m.Score is >= 0 and <= 100));
        }
        var w2 = RehireData.Build();
        var app = w2.Applications.First(a => w2.Openings.Any(o => !o.Patterns.Contains(a.Pattern)));
        Assert.True(w2.Present(w2.Hr, app, w2.Openings.First(o => !o.Patterns.Contains(app.Pattern))).Case is null, "対象外のパターンは提示できない");
    }

    [Test]
    public static void 進捗ボードと滞留()
    {
        var w = RShared.World;
        var board = w.Board();
        Assert.Equal(w.Applications.Count, board.Count);
        var st = w.Stalled(5);
        for (var i = 1; i < st.Count; i++) Assert.True(st[i - 1].StaleDays >= st[i].StaleDays);
        Assert.True(st.All(p => p.StaleDays >= 5));
        Assert.True(board.Where(p => p.Status == "部署回答待ち").All(p => p.NextActor == "受入部署"));
        Assert.True(board.Where(p => p.Status == "本人回答待ち").All(p => p.NextActor == "希望者"));
    }

    [Test]
    public static void 九本のフローは標準コネクタだけで上限の内側()
    {
        var flows = RehireFlows.Build(RShared.World);
        Assert.Equal(9, flows.Count);
        Assert.True(RehireFlows.ConnectorTiers(flows).All(c => c.Tier == Tier.Standard), string.Join(",", RehireFlows.ConnectorTiers(flows)));
        foreach (var f in flows)
        {
            Assert.True(f.Steps.Count <= E1Facts.ActionsPerFlow && f.Steps.Max(s => s.Depth) < E1Facts.NestingDepth, f.Name);
            Assert.True(f.PprPerRun >= f.Steps.Count, f.Name);
        }
        Assert.True(flows.Sum(f => f.PprPerDay) < E1Facts.PprOfficialPerUser);
        Assert.True(flows.Where(f => f.Kind.StartsWith("インスタント", StringComparison.Ordinal)).All(f => f.Steps.Any(s => s.Connector == "Office 365 Users")), "Power Apps から呼ぶフローは呼んだ人を確かめる");
        Assert.False(flows.SelectMany(f => f.Steps).Any(s => s.Connector.Contains("Word") || s.Connector.Contains("Teams")), "Word (プレミアム) と Teams は使わない");
    }
}

public static class RehireDesignTests
{
    [Test]
    public static void アプリの式はすべて確認を通る()
    {
        var lint = RehireEstimate.Lint();
        Assert.True(lint.Count >= 55, lint.Count.ToString());
        foreach (var l in lint)
            Assert.True(l.Ok, $"{l.Where}: {l.SyntaxError} {string.Join(",", l.UnknownFunctions)} {string.Join(";", l.Delegation.Select(d => d.Reason))}");
        Assert.False(RehireDesign.Controls.Any(c => c.Formula.Contains("Patch(") && !c.Formula.Contains("公開項目設定")), "Patch は公開項目設定だけ");
        Assert.False(RehireDesign.Controls.Any(c => c.Formula.Contains("SubmitForm(")), "保存はフロー");
    }

    [Test]
    public static void 要件は全部が画面かフローに対応し名前が実在する()
    {
        var w = RShared.World;
        Assert.Equal(13, RehireEstimate.Requirements.Count);
        Assert.True(RehireEstimate.Requirements.All(r => r.Screens.Count + r.Flows.Count > 0));
        Assert.Equal(0, RehireEstimate.Dangling(w).Count, string.Join(",", RehireEstimate.Dangling(w)));
        Assert.Equal(13, RehireDesign.Screens.Count);
        foreach (var s in RehireDesign.Screens) Assert.True(RehireDesign.Controls.Any(c => c.Screen == s.Id), "式の無い画面: " + s.Id);
        Assert.True(RehireEstimate.Requirements.Where(r => r.Verdict != Verdict.Ok).All(r => r.Note.Length > 0), "代替のものは理由を書く");
    }

    [Test]
    public static void 制約は不可を明示し出典がある()
    {
        foreach (var id in new[] { "word", "pdf", "esign", "dataverse" }) Assert.Equal(Verdict.No, RehireFacts.Get(id).Verdict, id);
        foreach (var id in new[] { "colperm", "creator", "version", "teams" }) Assert.Equal(Verdict.Alternative, RehireFacts.Get(id).Verdict, id);
        Assert.True(RehireFacts.Limits.All(l => l.Source.StartsWith("https://learn.microsoft.com/", StringComparison.Ordinal)));
        Assert.Equal(RehireFacts.Limits.Count, RehireFacts.Limits.Select(l => l.Id).Distinct().Count());
    }

    [Test]
    public static void 見積の明細とテスト観点()
    {
        var w = RShared.World;
        var ds = RehireEstimate.Deliverables(w);
        Assert.True(ds.Count >= 20);
        Assert.True(ds.All(d => d.Count > 0 && d.Size is "S" or "M" or "L"));
        Assert.Equal(13, ds.First(d => d.Item == "リスト").Count);
        Assert.Equal(9, ds.First(d => d.Item == "クラウドフロー").Count);
        var tests = RehireEstimate.TestPoints(w);
        Assert.Equal(RehireSchema.Permissions.Count * 3 * 2 + RehireWorld.Transitions.Count * 3 + 10 + 6, tests.Count);
        Assert.True(RehireEstimate.Changes.Count >= 12);
    }
}

public static class RehireKitTests
{
    [Test]
    public static void キットは9つで外部リンクは新しいタブ()
    {
        var files = RehireKit.Files(RShared.World);
        Assert.Equal(9, files.Count);
        foreach (var (name, text, _) in files)
        {
            Assert.True(text.Length > 500, name);
            if (!name.EndsWith(".html", StringComparison.Ordinal)) continue;
            var hrefs = System.Text.RegularExpressions.Regex.Matches(text, "<a href=").Count;
            var blank = System.Text.RegularExpressions.Regex.Matches(text, "target=\"_blank\" rel=\"noopener\"").Count;
            Assert.Equal(hrefs, blank, name);
        }
        var csv = files.First(f => f.Name.EndsWith(".csv", StringComparison.Ordinal)).Text;
        Assert.Equal(RehireEstimate.TestPoints(RShared.World).Count + 1, csv.Split("\r\n", StringSplitOptions.RemoveEmptyEntries).Length);
        var est = files.First(f => f.Name.Contains("見積")).Text;
        Assert.False(est.Contains("万円") || est.Contains("人日:"), "金額は入れない");
        Assert.True(files.First(f => f.Name.Contains("権限")).Text.Contains("漏れ"));
    }

    [Test]
    public static void 再雇用のリスト作成スクリプトはPowerShellの構文として正しい()
    {
        var dir = Path.Combine(Path.GetTempPath(), "ppq_rps_" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(dir);
        var ps1 = Path.Combine(dir, "rehire.ps1");
        var text = RehireKit.ListScript();
        File.WriteAllText(ps1, text, new System.Text.UTF8Encoding(true));
        var script = "$e = $null; $t = $null; [void][System.Management.Automation.Language.Parser]::ParseFile('" + ps1.Replace("'", "''") + "', [ref]$t, [ref]$e); $e.Count; $e | ForEach-Object { $_.Message }";
        var psi = new System.Diagnostics.ProcessStartInfo("powershell.exe", ["-NoProfile", "-NonInteractive", "-Command", script]) { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true };
        using var p = System.Diagnostics.Process.Start(psi)!;
        var output = p.StandardOutput.ReadToEnd().Trim();
        p.WaitForExit();
        Directory.Delete(dir, true);
        Assert.Equal("0", output.Split('\n')[0].Trim(), output);
        Assert.Equal(13, System.Text.RegularExpressions.Regex.Matches(text, "= New-RehireList -Title .* -TitleDisplay '[^']+'\r\n").Count);
        Assert.True(text.Contains("-EnableVersioning $false"), "写しは版をオフ");
        Assert.True(text.Contains("-Exclude ViewVersions"), "版の表示を外した権限レベル");
        Assert.False(text.Contains("Remove-PnP"), "消す操作は入れない");
    }

    [Test]
    public static void 差し込みの値は計算結果と合う()
    {
        var f = Shared.Facts.Placeholders();
        Assert.Equal("0", f["rh.leak.rec"]);
        Assert.Equal("0", f["rh.mailleak"]);
        Assert.Equal("1", f["rh.input.ok"]);
        Assert.Equal(f["rh.formulas"], f["rh.formulas.ok"]);
        Assert.Equal("13", f["rh.lists"]);
        Assert.Equal("9", f["rh.flows"]);
    }
}

public static class RehireLabTests
{
    [Test]
    public static void 再雇用の工房の全タブを描ける()
    {
        using var game = TestGame.Create();
        var lab = new RehireLabScene(game, () => new TitleScene(game), offline: true);
        game.Go(lab, fade: false);
        using var c = new PpQuest.App.Engine.PixelCanvas();
        foreach (var design in Enum.GetValues<SecurityDesign>())
        {
            lab.Design = design;
            for (var tab = 0; tab < RehireLabScene.Tabs.Length; tab++)
            {
                lab.Tab = tab;
                for (var v = 0; v < (tab == 6 ? RehireLabScene.EstimateViews.Length : tab == 8 ? 3 : 1); v++)
                {
                    lab.EstimateView = tab == 6 ? v : 0;
                    lab.PlanView = tab == 8 ? (PlanKind)v : PlanKind.Minimum;
                    for (var i = 0; i < 60; i += design == SecurityDesign.Recommended ? 1 : 7)
                    {
                        lab.Select(i);
                        lab.Draw(c);
                    }
                }
            }
        }
        lab.Key(Keys.Escape);
        Assert.True(game.Current is TitleScene);
    }

    [Test]
    public static void 工房の操作で模型が変わる()
    {
        using var game = TestGame.Create();
        var lab = new RehireLabScene(game, () => new TitleScene(game), offline: true);
        lab.Tab = 0;
        lab.Select(0);
        Assert.True(lab.SubmitSelected().Ok);
        Assert.False(lab.SubmitSelected().Ok, "二回目は受付済み");
        lab.Tab = 2;
        lab.Select(RehireSchema.Fields.ToList().FindIndex(f => f.Name == "健康上の配慮"));
        Assert.True(lab.TogglePublish(false).Length > 0, "機微は理由が要る");
        Assert.Equal("", lab.TogglePublish(true));
        Assert.True(lab.World.Publish["健康上の配慮"]);
        lab.Tab = 4;
        var idx = lab.World.Board().ToList().FindIndex(p => p.Status == "部署回答待ち");
        lab.Select(idx);
        var wrong = lab.TryWrongRole();
        Assert.True(wrong is { Ok: false }, lab.Status);
        var ok = lab.Advance();
        Assert.True(ok is { Ok: true }, lab.Status);
        Assert.Equal(RehireStates.DeptApproved, ok!.To);
        lab.Tab = 7;
        Assert.Equal(0, lab.WriteKit().Count);
        lab.ResetWorld();
        Assert.False(lab.World.Publish["健康上の配慮"]);
    }
}

public static class RehirePlanTests
{
    [Test]
    public static void 三つの構成案は作るものが減り手作業が増える()
    {
        var ps = RehirePlans.All(RShared.World);
        Assert.Equal(3, ps.Count);
        var (full, std, min) = (ps[0], ps[1], ps[2]);
        Assert.True(full.Screens.Count > std.Screens.Count && std.Screens.Count > min.Screens.Count && min.Screens.Count == 0);
        Assert.True(full.FlowSteps > std.FlowSteps && std.FlowSteps > min.FlowSteps);
        Assert.True(full.Flows.Count >= std.Flows.Count && std.Flows.Count > min.Flows.Count);
        Assert.True(min.ManualHoursPerYear > std.ManualHoursPerYear && min.ManualHoursPerYear > full.ManualHoursPerYear);
        Assert.Equal(2, min.Forms.Count);
        Assert.True(min.Views.Count >= 4, "手作業用のビュー");
        foreach (var p in ps)
        {
            Assert.True(p.Screens.All(id => RehireDesign.Screens.Any(s => s.Id == id)), p.Name);
            Assert.True(p.Lists.All(l => RehireSchema.List(l) is not null), p.Name);
            Assert.True(RehireFlows.ConnectorTiers(p.Flows).All(c => c.Tier == Tier.Standard), p.Name + " は標準コネクタだけ");
            Assert.True(p.Flows.All(f => f.Steps.Count <= E1Facts.ActionsPerFlow));
        }
        var cmp = RehirePlans.Compare(RShared.World);
        Assert.True(cmp.All(r => r.Counts.Length == 3));
        Assert.Equal(1, cmp.First(r => r.Item == "行の固有の権限を付けるリスト").Counts[2]);
    }

    [Test]
    public static void どの案でも権限の守り方は同じで漏れはゼロ()
    {
        var w = RShared.World;
        foreach (var p in RehirePlans.All(w))
            Assert.Equal(0, RehireSecurity.CheckAll(w, p.Security).Sum(r => r.Leaks.Count), p.Name);
        foreach (var u in w.Users.Where(u => u.Role == RRole.Applicant))
            Assert.Equal(0, RehireSecurity.Check(w, u, SecurityDesign.FormsBased).Readable.Count, "Forms 方式では希望者はリストを読めない");
        foreach (var u in w.Users.Where(u => u.Role == RRole.Dept))
            Assert.True(RehireSecurity.Check(w, u, SecurityDesign.FormsBased).Readable.All(e => e.Store == "部署向け申請情報"), u.Name);
        Assert.Equal(0, RehireSecurity.Missing(w, w.Hr, SecurityDesign.FormsBased).Count, "働き方支援は全部読める");
    }

    [Test]
    public static void 手作業に権限の付与は入れず公開項目の再反映は残す()
    {
        foreach (var p in RehirePlans.All(RShared.World))
        {
            Assert.False(p.Manual.Any(m => m.How.Contains("権限を付け") || m.How.Contains("アクセス許可")), p.Name + ": 人が権限を付ける作業がある");
            Assert.True(p.Flows.Any(f => f.Id == "republish"), p.Name + ": 公開項目を変えたら写しを作り直すフローが要る");
            Assert.Equal(13, p.Requirements.Count);
            Assert.False(p.Requirements.Any(r => r.Verdict == Verdict.No), p.Name + " に満たせない要件がある");
            Assert.True(p.Requirements.Where(r => r.Verdict != Verdict.Ok).All(r => r.How.Length > 0));
        }
        var min = RehirePlans.All(RShared.World)[2];
        Assert.True(min.Manual.All(m => m.Risk.Length > 0 && m.Guard.Length > 0), "ミニマムの手作業には起きやすいことと防ぎ方を書く");
        Assert.True(min.Flows.Any(f => f.Trigger.Contains("選択したアイテム")));
        Assert.True(min.Flows.Any(f => f.Steps.Any(s => s.Connector == "Microsoft Forms")));
        Assert.Equal(3, RehirePlans.Upgrade.Count);
    }

    [Test]
    public static void 構成案の比較資料()
    {
        var html = RehireKit.PlansHtml(RShared.World);
        foreach (var k in new[] { "推奨 (フル)", "標準", "ミニマム", "手作業", "段階", "漏れ 0" }) Assert.True(html.Contains(k), k);
        Assert.False(html.Contains("漏れ 1") || html.Contains("万円"), "漏れがある案や金額は無い");
        Assert.True(RehireKit.EstimateHtml(RShared.World).Contains("19_再雇用_構成案の比較.html"));
    }

    [Test]
    public static void 工房の構成案タブ()
    {
        using var game = TestGame.Create();
        var lab = new RehireLabScene(game, () => new TitleScene(game), offline: true) { Tab = 8 };
        Assert.Equal(PlanKind.Minimum, lab.PlanView);
        var rows = lab.PlanRows();
        Assert.True(rows.Count >= 20 && rows.Any(r => r.Text.StartsWith("手作業", StringComparison.Ordinal)));
        lab.Key(Keys.P);
        Assert.Equal(PlanKind.Full, lab.PlanView);
        Assert.True(lab.PlanRows().Count < rows.Count, "推奨は手作業の行が少ない");
    }
}
