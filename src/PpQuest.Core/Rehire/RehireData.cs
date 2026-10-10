using PpQuest.Core.Sim;

namespace PpQuest.Core.Rehire;

/// <summary>申請画面の入力例 (確かめの結果を見せる)。</summary>
public sealed record InputCase(string Title, RUser Caller, Dictionary<string, string> Values, bool ExpectOk);

/// <summary>
/// 再雇用支援の題材データ。決まった乱数で、申請 48 件・募集 14 件を作り、
/// 「提示 → 部署の回答 → 条件の提示 → 本人の合意 → 支援担当の承認 → 契約書」を模型の操作で進めて、いろいろな状態の調整を用意する。
/// 人名・メールは架空 (contoso.example)。
/// </summary>
public static class RehireData
{
    public static readonly DateTime Today = new(2026, 10, 10, 9, 0, 0);
    public const string Domain = SampleData.Domain;

    private static readonly string[] Surnames = ["松本", "井上", "木村", "林", "清水", "山口", "森", "池田", "橋本", "阿部", "石川", "前田", "藤田", "小川", "岡田", "後藤", "長谷川", "村上", "近藤", "石井", "坂本", "遠藤", "青木", "藤井"];
    private static readonly string[] Givens = ["茂", "和子", "博", "光男", "典子", "隆", "恵子", "勇", "正", "洋子", "実", "幸子"];

    public static RehireWorld Build(int applications = 48, int seed = 20261010)
    {
        var rnd = new Random(seed);
        var w = new RehireWorld { Now = Today.AddDays(-110) };
        w.Users.AddRange([
            new RUser("小林 由美", $"kobayashi@{Domain}", RRole.Hr, "人事部"),
            new RUser("加藤 誠", $"kato@{Domain}", RRole.Hr, "人事部"),
            new RUser("鈴木 花子", $"suzuki@{Domain}", RRole.Dept, "総務部"),
            new RUser("高橋 健", $"takahashi@{Domain}", RRole.Dept, "経理部"),
            new RUser("吉田 学", $"yoshida@{Domain}", RRole.Dept, "営業部"),
            new RUser("山田 沙織", $"yamada@{Domain}", RRole.Dept, "開発部"),
            new RUser("佐々木 剛", $"sasaki@{Domain}", RRole.Dept, "製造部"),
            new RUser("斎藤 隆", $"saito@{Domain}", RRole.Dept, "製造部"),
            new RUser("伊藤 翔", $"ito@{Domain}", RRole.Dept, "情報システム部"),
        ]);
        var depts = RehireSchema.Depts;
        for (var i = 0; i < applications; i++)
        {
            var name = $"{Surnames[i % Surnames.Length]} {Givens[(i * 5 + i / Surnames.Length) % Givens.Length]}";
            var no = (100101 + i * 37).ToString();
            var dept = depts[(i * 7) % depts.Length];
            var u = new RUser(name, $"rehire{i + 1:00}@{Domain}", RRole.Applicant, dept, no);
            w.Users.Add(u);
            var birth = new DateTime(1966, 1 + i % 12, 1 + i % 27);
            w.EmployeeCheck[no] = (u.Email, name, birth, birth.AddYears(60));
        }

        // ---- 募集 (部署の担当者が登録)
        var hr = w.Hr;
        (string Dept, string Job, string Site, string[] Pat, int Min, int Max, string[] Skills, string Work)[] openings =
        [
            ("総務部", "事務", "本社", ["A", "B", "C"], 3, 5, ["Excel", "顧客対応"], "庶務・備品の管理・来客対応"),
            ("総務部", "教育・技能伝承", "本社", ["E"], 3, 5, ["指導", "安全衛生"], "新人研修の講師・社内規程の教育"),
            ("経理部", "経理", "本社", ["A", "B"], 5, 5, ["簿記", "Excel"], "支払・債権の消込・決算の補助"),
            ("経理部", "事務", "支店", ["B", "C"], 3, 5, ["Excel", "簿記"], "支店の経費精算の確認"),
            ("営業部", "営業支援", "支店", ["A", "B", "C"], 3, 5, ["顧客対応", "Excel"], "見積・受注の入力と顧客フォロー"),
            ("営業部", "営業支援", "本社", ["C"], 3, 4, ["顧客対応", "英語"], "海外顧客の問合せ対応"),
            ("開発部", "設計", "本社", ["A", "E"], 4, 5, ["CAD", "品質"], "図面の検図・設計標準の整備"),
            ("開発部", "教育・技能伝承", "本社", ["E", "C"], 3, 4, ["CAD", "指導"], "若手設計者の指導"),
            ("製造部", "設備保全", "工場", ["A", "D"], 2, 5, ["保全", "電気"], "設備の点検・修理"),
            ("製造部", "品質管理", "工場", ["A", "C", "D"], 3, 5, ["品質", "安全衛生"], "出荷前の検査・記録"),
            ("製造部", "教育・技能伝承", "工場", ["E", "D"], 2, 4, ["指導", "保全"], "技能の伝承 (OJT)"),
            ("情報システム部", "IT サポート", "本社", ["A", "B", "C"], 3, 5, ["ネットワーク", "顧客対応"], "社内ヘルプデスク・PC の準備"),
            ("情報システム部", "事務", "本社", ["C"], 3, 4, ["Excel", "購買"], "ライセンス・機器の台帳管理"),
            ("総務部", "設備保全", "工場", ["D"], 2, 3, ["保全", "安全衛生"], "工場の建物・空調の点検"),
        ];
        var openDays = openings.Select(_ => rnd.Next(0, 10)).OrderBy(d => d).ToList();
        for (var k = 0; k < openings.Length; k++)
        {
            var o = openings[k];
            w.Now = Today.AddDays(-110 + openDays[k]).AddHours(9 + k % 8);
            var owner = w.DeptUsers(o.Dept).First();
            w.RegisterOpening(owner, o.Dept, o.Job, o.Work, o.Site, o.Pat, o.Min, o.Max, o.Skills, 1 + rnd.Next(2), Today.AddDays(30 + rnd.Next(120)).Date);
        }

        // 操作は日時の順に並べてから実行する (監査ログが時刻の順になる)
        var steps = new List<(DateTime At, int Seq, Action Do)>();
        void PlanAt(DateTime at, Action a) => steps.Add((at, steps.Count, a));
        void Plan(int daysAgo, int hour, Action a) => PlanAt(Today.AddDays(-daysAgo).Date.AddHours(hour), a);

        // ---- 申請 (本人が入力)
        var applicants = w.Users.Where(u => u.Role == RRole.Applicant).ToList();
        var codes = new[] { "A", "B", "C", "D", "E", "A", "C" };
        var apps = new RehireApplication[applicants.Count];
        var subAt = new DateTime[applicants.Count];
        for (var i = 0; i < applicants.Count; i++)
        {
            var u = applicants[i];
            var idx = i;
            subAt[i] = Today.AddDays(-100 + i * 2 + (i % 3 == 0 ? 0 : 1)).Date.AddHours(9 + rnd.Next(0, 8));
            var code = codes[(i * 3 + rnd.Next(2)) % codes.Length];
            var p = RehireSchema.Pattern(code);
            var job = RehireSchema.Jobs[(i + rnd.Next(3)) % RehireSchema.Jobs.Length];
            var skills = RehireSchema.SkillTags.OrderBy(_ => rnd.Next()).Take(2 + rnd.Next(2)).ToArray();
            var values = new Dictionary<string, string>
            {
                ["社員番号"] = u.EmpNo,
                ["氏名"] = u.Name,
                ["現所属"] = u.Dept,
                ["現職種"] = RehireSchema.Jobs[(i * 3) % RehireSchema.Jobs.Length],
                ["定年到達日"] = w.EmployeeCheck[u.EmpNo].Retire.ToString("yyyy-MM-dd"),
                ["規程パターン"] = code,
                ["希望職種"] = job,
                ["希望勤務地"] = code == "D" ? "工場" : RehireSchema.Sites[i % RehireSchema.Sites.Length],
                ["希望勤務日数"] = (p.DaysMin + rnd.Next(p.DaysMax - p.DaysMin + 1)).ToString(),
                ["保有資格"] = i % 4 == 0 ? "第二種電気工事士" : i % 4 == 1 ? "日商簿記 2 級" : "",
                ["スキル・経験"] = string.Join("、", skills),
                ["自己PR"] = i == 11 ? "親の介護で週の半分は実家に通っています。" : "これまでの経験を若手に伝えたいです。",
                ["希望賃金"] = (220000 + rnd.Next(0, 12) * 10000).ToString(),
                ["現在の等級"] = $"M{1 + i % 3}",
                ["直近の評価"] = new[] { "S", "A", "B", "B", "C" }[i % 5],
                ["健康上の配慮"] = i % 6 == 2 ? "腰痛のため重い物の運搬は避けたい" : "",
                ["家庭の事情"] = i % 5 == 3 ? "家族の介護あり" : "",
                ["私用の連絡先"] = $"090-0000-{1000 + i}",
            };
            PlanAt(subAt[i], () => apps[idx] = w.Submit(u, values).App!);
        }

        // ---- 調整 (12 件周期でいろいろな状態にする)

        TermsVersion Offer(MatchCase c, int wageAdd = 0, int? days = null)
        {
            var p = RehireSchema.Pattern(c.App.Pattern);
            var d = days ?? Math.Clamp(c.App.Days, Math.Max(p.DaysMin, c.Opening.DaysMin), Math.Min(p.DaysMax, c.Opening.DaysMax));
            d = Math.Clamp(d, p.DaysMin, p.DaysMax);
            return new TermsVersion(0, w.Now, d, p.HoursPerDay, 180000 + d * 12000 + wageAdd, p.ContractMonths, c.Opening.Work, c.Opening.Site, c.Opening.StartDate);
        }

        RUser DeptOf(MatchCase c) => w.DeptUsers(c.Opening.Dept).First();

        for (var i = 0; i < apps.Length; i++)
        {
            var ii = i;
            var kind = i % 12;
            // 未提示は最近の申請 (36 件目以降) だけ。それより前の分は別の状態に回す
            if (kind <= 2)
            {
                if (i >= 36) continue;
                kind = new[] { 6, 9, 10 }[kind];
            }
            var start = Math.Max(2, (int)(Today - subAt[i]).TotalDays - 2);
            if (kind == 3) start = Math.Min(start, 2);          // 提示したばかり
            if (kind == 4) start = Math.Min(start, 6 + i % 7);  // 部署の回答が止まっている
            var t0 = Today.AddDays(-start).Date.AddHours(10);
            var span = (Today.AddHours(-2) - t0) / 7.0;
            MatchCase? c = null;
            PlanAt(t0, () =>
            {
                var best = RehireMatch.ForApplication(w, apps[ii]).FirstOrDefault(m => m.Eligible);
                if (best is not null) c = w.Present(hr, apps[ii], best.Opening).Case;
            });
            void Then(double n, Action<MatchCase> act) => PlanAt(t0 + span * n, () => { if (c is not null) act(c); });
            switch (kind)
            {
                case 3:
                case 4:
                    break;
                case 5:
                    Then(1, x => w.Act(DeptOf(x), x, "部署否認", "求めるスキルの経験が足りない"));
                    break;
                case 6:
                    Then(1, x => w.Act(DeptOf(x), x, "部署承認", "ぜひお願いしたい"));
                    break;
                default:
                    Then(1, x => w.Act(DeptOf(x), x, "部署承認", ""));
                    Then(2, x => w.Act(hr, x, "条件提示", "", Offer(x)));
                    if (kind == 7) break;
                    if (kind == 11)
                    {
                        Then(3, x => { w.Act(hr, x, "取下げ", "本人から辞退の連絡 (他社で就業)"); x.App.State = "取下げ"; });
                        break;
                    }
                    if (kind == 8)
                    {
                        Then(3, x => w.Act(x.App.Applicant, x, "本人否認", "週 4 日を希望したい"));
                        if (i == 20) break; // 条件見直しのまま (働き方支援担当が次の版を作る番)
                        Then(4, x => w.Act(hr, x, "条件提示", "", Offer(x, 10000, 4)));
                    }
                    Then(5, x => w.Act(x.App.Applicant, x, "本人合意", ""));
                    if (kind == 8) break;
                    Then(5.5, x => w.Act(hr, x, "支援担当承認", "部署・本人とも合意済み"));
                    if (kind == 10) Then(6, x => w.Act(hr, x, "契約書発行", ""));
                    break;
            }
        }

        // 公開項目の変更: 誤って公開 → 取り消し (提示済みの写しに一時的に載る)。1 人だけ自己PR を非公開
        Plan(40, 12, () => w.SetPublish(hr, "現在の等級", true, "受入部署からの要望 (本人の同意を確認する前に公開してしまった)"));
        Plan(38, 12, () => w.SetPublish(hr, "現在の等級", false, "本人の同意が取れていないため取り消し"));
        Plan(30, 12, () =>
        {
            var pr = apps.First(a => a.Get("自己PR").Contains("介護"));
            w.SetPublish(hr, "自己PR", false, "家族の事情が書かれているため、この人だけ非公開", pr.Id);
        });

        foreach (var s in steps.OrderBy(s => s.At).ThenBy(s => s.Seq))
        {
            w.Now = s.At;
            s.Do();
        }

        // 働きかけ (止まっている調整に、おととい連絡した)
        w.Now = Today.AddDays(-2).Date.AddHours(11);
        foreach (var p in w.Stalled(5).Where(p => p.Lead is not null && p.Status is "部署回答待ち" or "本人回答待ち").Take(4).ToList())
            w.Reach(hr, p.Lead!, p.Status == "本人回答待ち", "回答のお願い");
        w.Now = Today;
        return w;
    }

    /// <summary>申請画面の入力例 10 個 (正常 1・誤り 9)。</summary>
    public static IReadOnlyList<InputCase> InputCases(RehireWorld w)
    {
        var fresh = new RUser("西村 進", $"nishimura@{Domain}", RRole.Applicant, "総務部", "199901");
        if (!w.EmployeeCheck.ContainsKey(fresh.EmpNo)) w.EmployeeCheck[fresh.EmpNo] = (fresh.Email, fresh.Name, new DateTime(1966, 11, 3), new DateTime(2026, 11, 3));
        var other = w.Users.First(u => u.Role == RRole.Applicant);
        Dictionary<string, string> Ok(string no = "199901", string pattern = "C", string days = "3") => new()
        {
            ["社員番号"] = no, ["氏名"] = fresh.Name, ["定年到達日"] = "2026-11-03", ["規程パターン"] = pattern, ["希望職種"] = "事務",
            ["希望勤務地"] = "本社", ["希望勤務日数"] = days, ["スキル・経験"] = "Excel、顧客対応",
        };
        Dictionary<string, string> Without(string k) { var d = Ok(); d.Remove(k); return d; }
        var again = Ok(other.EmpNo);
        again["氏名"] = other.Name;
        return
        [
            new("正しい入力", fresh, Ok(), true),
            new("社員番号が空", fresh, Without("社員番号"), false),
            new("社員番号が 5 桁", fresh, Ok("19990"), false),
            new("他人の社員番号", fresh, Ok(other.EmpNo), false),
            new("照合リストに無い番号", fresh, Ok("999999"), false),
            new("規程パターンを選んでいない", fresh, Without("規程パターン"), false),
            new("廃止された規程パターン (Z)", fresh, Ok(pattern: "Z", days: "5"), false),
            new("週日数が規程の範囲外 (C で週 5 日)", fresh, Ok(days: "5"), false),
            new("2 回目の申請 (受付済み)", other, again, false),
            new("部署の担当者が申請しようとした", w.Users.First(u => u.Role == RRole.Dept), Ok(), false),
        ];
    }
}
