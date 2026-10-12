// 画面の数と権限の設定 (自動・手動・確かめ方) のスライド。Forms 版 (v = "forms") と Power Apps 版 (v = "apps") で中身を変える
const V = {
  forms: {
    name: "Forms 版", screens: 0, forms: 2, views: 5, flows: 8, lists: 12, libs: 3, rowLists: 1,
    screenNote: "Power Apps の画面は作らない。入力は Forms 2 つ、働き方支援担当はリストのビュー 5 つで見る",
    rowListNames: ["写し (部署向け申請情報)"],
    auto: [
      ["申請が入った", "再雇用申請", "行の権限は付けない (リストごと働き方支援だけ)", "hr"],
      ["部署へ提示した", "写し", "提示先の部署のグループに「閲覧」(写しのリストは版を残さない)", "dept"],
      ["部署が否認した・取下げた", "写し", "写しの行を消す → 部署から見えなくなる", "ban"],
      ["公開項目を変えた", "写し", "写しを消して、公開してよい項目だけで作り直す", "ban"],
    ],
    expect: [["希望者 A", "何も見えない (Forms の控えと承認の依頼だけ)"], ["受入部署 X", "X に提示された写しの行だけ"], ["受入部署 Y", "X の候補は見えない"], ["働き方支援", "すべて"]],
  },
  apps: {
    name: "Power Apps 版", screens: 3, forms: 0, views: 0, flows: 10, lists: 12, libs: 3, rowLists: 7,
    screenNote: "画面は 3 つ (A 申請と状況・B 募集と候補・C 進捗とマッチング)。メニューや設定の画面は作らない",
    rowListNames: ["再雇用申請", "部署募集", "写し", "調整台帳", "雇用条件", "合意履歴", "契約書"],
    auto: [
      ["申請が入った", "再雇用申請", "本人に「閲覧」", "app"],
      ["募集が入った", "部署募集", "自部署のグループに「閲覧」", "dept"],
      ["部署へ提示した", "写し・調整台帳", "提示先の部署のグループに「閲覧」(写しのリストは版を残さない)", "dept"],
      ["条件を提示した・回答した", "雇用条件・合意履歴", "本人に「閲覧」", "app"],
      ["契約書ができた", "契約書", "本人に「閲覧」", "app"],
      ["部署が否認した・取下げた", "写し・調整台帳", "写しを消し、調整台帳から部署の閲覧を外す", "ban"],
      ["公開項目を変えた", "写し", "写しを消して作り直す", "ban"],
    ],
    expect: [["希望者 A", "A の申請・条件・契約書だけ"], ["希望者 B", "A のものは見えない"], ["受入部署 X", "X の募集と、X に提示された候補だけ"], ["受入部署 Y", "X のものは見えない"], ["働き方支援", "すべて"]],
  },
};

// 出典 (2026-10-12 に公式文書で確かめた事実だけ)
const SRC = {
  perm: ["Understanding permission levels in SharePoint", "https://learn.microsoft.com/en-us/sharepoint/understanding-permission-levels", "権限はサイト・リスト・行 (アイテム) で付ける。「閲覧」は見るだけで「アクセス許可の管理」を含まない。共有すると、その行の継承が自動で切れる"],
  break: ["Lists and list items REST API reference (breakroleinheritance)", "https://learn.microsoft.com/en-us/previous-versions/office/developer/sharepoint-rest-reference/dn531433(v=office.15)", "行の継承を切るとき、今の権限を写すか (copyroleassignments) を選べる"],
  ver: ["Enable and configure versioning for a list or library", "https://support.microsoft.com/en-us/office/enable-and-configure-versioning-for-a-list-or-library-1555d642-23ee-446a-990a-bcab618c7a37", "リストの版の設定で、編集のたびに版を作らない設定にできる"],
  spo: ["Set-SPOSite (-DisableSharingForNonOwners)", "https://learn.microsoft.com/en-us/powershell/module/microsoft.online.sharepoint.powershell/set-sposite", "所有者以外がサイトに新しい人を招待できないようにする"],
  share: ["Share a cloud flow", "https://learn.microsoft.com/en-us/power-automate/create-team-flows", "手動のきっかけ・選んだアイテムで動くフローは「実行のみのユーザー」(グループも可) を決められる。「実行する人が指定」の接続は、実行した人として動く"],
  listflow: ["Manage owners and users in your Microsoft list flows", "https://learn.microsoft.com/en-us/sharepoint/dev/business-apps/power-automate/guidance/manage-list-flows", "「選択したアイテムに対して」のフローは実行のみのユーザーで動かせる。動かす人はそのリストの「編集」が要る"],
  o365u: ["Office 365 Users connector", "https://learn.microsoft.com/en-us/connectors/office365users/", "標準コネクタ。Get my profile (V2) は今のユーザーのプロフィールを返す"],
  spcon: ["SharePoint connector", "https://learn.microsoft.com/en-us/connectors/sharepointonline/", "標準コネクタ。「選択したアイテムに対して」のきっかけがある。リストの「自動化」に出るのは既定の環境のフロー"],
  forms: ["Choose who can fill out a form or quiz", "https://support.microsoft.com/en-US/Forms/choose-who-can-fill-out-a-form-or-quiz", "「組織内のユーザーのみ」にすると「名前を記録」が選べる。控えのメールは名前の記録が前提"],
  formsflow: ["Common ways to use a form in a flow", "https://learn.microsoft.com/en-us/power-automate/forms/popular-scenarios", "Forms の「応答の詳細を取得する」で回答者のメール (Responders' Email) を使える"],
  formscollab: ["Share a form or quiz to collaborate", "https://support.microsoft.com/en-US/Forms/share-a-form-or-quiz-to-collaborate", "共同作成者は、質問と回答データの両方を見て編集できる"],
  convert: ["Convert a file to another format (Microsoft Graph)", "https://learn.microsoft.com/en-us/graph/api/driveitem-get-content-format", "html・docx などを PDF に変換できる。変換できるのは 2MB まで (OneDrive for Business コネクタの「ファイルの変換」)"],
  word: ["Word Online (Business) connector", "https://learn.microsoft.com/en-us/connectors/wordonlinebusiness/", "Word のひな形への差し込みはプレミアム (E1 では使えない)"],
  esign: ["SharePoint eSignature overview", "https://learn.microsoft.com/en-us/microsoft-365/syntex/esignature-overview", "従量課金 (Azure のサブスクリプション) の別契約"],
  limits: ["Requests limits and allocations", "https://learn.microsoft.com/en-us/power-platform/admin/api-request-limits-allocations", "Microsoft 365 のライセンスの要求の上限は 1 人 24 時間 6,000"],
  pnp: ["Add-PnPListItem (PnP PowerShell)", "https://pnp.github.io/powershell/cmdlets/Add-PnPListItem.html", "リストに行を足す。-Batch でまとめて送れる"],
  pashare: ["Share a canvas app with your organization", "https://learn.microsoft.com/en-us/power-apps/maker/canvas-apps/share-app", "アプリを共有しても、データ (リスト) の権限は別に要る。共同所有者はアプリを編集できる"],
  publish: ["Save and publish canvas apps", "https://learn.microsoft.com/en-us/power-apps/maker/canvas-apps/save-publish-app", "保存しても利用者の見るものは変わらない。発行すると共有した人に出る"],
  restore: ["Restore a canvas app to a previous version", "https://learn.microsoft.com/en-us/power-apps/maker/canvas-apps/restore-an-app", "6 か月以内の版に戻せる (所有者。戻した版は発行が要る)"],
  deleg: ["Connect to SharePoint from a canvas app", "https://learn.microsoft.com/en-us/power-apps/maker/canvas-apps/connections/connection-sharepoint-online", "委任できない式は先頭の 500 件 (最大 2,000 件) だけで計算する"],
  paflow: ["Use Power Automate pane (Power Apps)", "https://learn.microsoft.com/en-us/power-apps/maker/canvas-apps/working-with-flows", "Power Apps からフローに渡す値は通信で見え、横取りされうる"],
  v2: ["Known issues with Power Apps V2 trigger", "https://learn.microsoft.com/en-us/troubleshoot/power-platform/power-automate/flow-creation/known-issues-power-apps-v2-trigger", "Power Apps (V2) のきっかけは、所有者の接続と実行する人の接続の両方に対応"],
};

function add(ctx, v, section) {
  const { pres, H, HEX, R, TOOL, MUTED } = ctx;
  const { T, box, icon, arrow, chip, content, num } = H;
  const d = V[v];
  const NG = HEX.accent6, OK = "2E7D32";
  const roleCol = { app: R.app, dept: R.dept, hr: R.hr, ban: NG };
  const out = {};

  // ---- 作るものの数 (画面の数)
  out.counts = () => {
    const s = content(`作るものの数 (${d.name})`, section);
    const cells = [["app", TOOL.papps, "Power Apps の画面", d.screens], ["forms", TOOL.forms, "Forms", d.forms], ["list", TOOL.list, "リストのビュー (働き方支援)", d.views],
      ["pa", TOOL.pa, "Power Automate のフロー", d.flows], ["list", TOOL.list, "SharePoint リスト + ライブラリ", `${d.lists}+${d.libs}`], ["shield", HEX.accent6, "行ごとの権限を付けるリスト", d.rowLists]];
    cells.forEach(([k, c, label, n], i) => {
      const x = 0.45 + (i % 3) * 4.18, y = 1.3 + Math.floor(i / 3) * 2.3;
      box(s, x, y, 3.95, 2.05, "FFFFFF", { line: "C9D6D9", shadow: true });
      icon(s, k, x + 0.25, y + 0.3, 0.75, c);
      T(s, String(n), { x: x + 1.2, y: y + 0.15, w: 2.6, h: 1.05, fontSize: 48, bold: true, color: c, valign: "middle" });
      T(s, label, { x: x + 0.25, y: y + 1.3, w: 3.5, h: 0.55, fontSize: 14, bold: true, color: HEX.dk1 });
    });
    box(s, 0.45, 6.0, 12.45, 0.85, HEX.lt2);
    T(s, d.screenNote, { x: 0.65, y: 6.0, w: 12.1, h: 0.85, fontSize: 14, bold: true, color: HEX.dk2, valign: "middle" });
  };

  // ---- 権限は 3 段で守る
  out.layers = () => {
    const s = content("権限は 3 段で守る — 誰が設定するか", section);
    const L = [
      ["site", "サイト", "再雇用支援専用のサイト。全社員をメンバーにしない。所有者以外がサイトに人を招待できないようにする", "最初に 1 回", "管理者", R.admin, 10.2],
      ["layers", "リスト", v === "apps" ? "リストごとに継承を切り、働き方支援グループだけに付ける (選択肢のリストだけ全員が閲覧)。写しのリストは版を残さない" : "リストごとに継承を切り、働き方支援グループだけに付ける (行を選んでフローを動かすリストは「編集」)。写しのリストは版を残さない", "最初に 1 回 (スクリプト)", "管理者", R.admin, 8.6],
      ["shield", "行", v === "apps" ? "本人の行は本人に、自部署の行・提示した写しは部署のグループに、行ごとに足す" : "提示した写しの行だけ、提示先の部署のグループに足す", "そのつど自動", "Power Automate", TOOL.pa, 7.0],
    ];
    L.forEach(([k, n, desc, when, who, c, w], i) => {
      const y = 1.35 + i * 1.6, x = 0.45 + (10.2 - w) / 2;
      box(s, x, y, w, 1.35, i === 2 ? "EAF2FB" : "F1F4F5", { line: c, lw: 1.5 });
      icon(s, k, x + 0.2, y + 0.33, 0.7, c);
      T(s, n, { x: x + 1.05, y: y + 0.12, w: 1.5, h: 0.45, fontSize: 18, bold: true, color: c });
      T(s, desc, { x: x + 1.05, y: y + 0.58, w: w - 1.3, h: 0.7, fontSize: 12 });
      chip(s, 10.85, y + 0.25, when, c, 2.05, 0.36, 11);
      T(s, who, { x: 10.85, y: y + 0.7, w: 2.05, h: 0.35, fontSize: 12, bold: true, color: c, align: "center" });
    });
    box(s, 0.45, 6.2, 12.45, 0.7, "FDECEA");
    icon(s, "ban", 0.6, 6.29, 0.52, NG);
    T(s, "希望者・部署に付けるのは「閲覧」だけ (権限を変える「アクセス許可の管理」を含まない)。人が手で行の権限を付ける・外すこともしない", { x: 1.25, y: 6.2, w: 11.55, h: 0.7, fontSize: 13, bold: true, color: NG, valign: "middle" });
  };

  // ---- 自動で付く権限のしくみ
  out.auto = () => {
    const s = content("自動で付く権限 — 新しい行は、まず働き方支援担当にしか見えない", section);
    const steps = [["list", TOOL.list, "行を作る", "リストの権限のまま (働き方支援だけ)"], ["layers", TOOL.pa, "継承を切る", "今の権限を写したまま切る"], ["userplus", TOOL.pa, "必要な人だけ足す", v === "apps" ? "本人 / 提示先の部署" : "提示先の部署 (写しだけ)"], ["history", TOOL.pa, "記録する", "誰に何を付けたかを監査ログへ"]];
    steps.forEach(([k, c, h, dd], i) => {
      const x = 0.45 + i * 3.15;
      box(s, x, 1.3, 2.85, 1.9, "FFFFFF", { line: c, lw: 1.25, shadow: true });
      num(s, x + 0.15, 1.42, i + 1, c, 0.36);
      icon(s, k, x + 1.1, 1.45, 0.62, c);
      T(s, h, { x: x + 0.15, y: 2.15, w: 2.55, h: 0.4, fontSize: 14, bold: true, align: "center", color: c });
      T(s, dd, { x: x + 0.15, y: 2.55, w: 2.55, h: 0.6, fontSize: 11, align: "center" });
      if (i < 3) arrow(s, x + 2.85, 2.25, x + 3.15, 2.25);
    });
    box(s, 0.45, 3.4, 12.45, 0.75, "E6F4EA");
    icon(s, "ok", 0.6, 3.5, 0.55, OK);
    T(s, "途中で止まっても、本人・部署には見えないまま (安全な側に止まる)。止まったときは働き方支援担当にメールが届き、やり直す", { x: 1.3, y: 3.4, w: 11.5, h: 0.75, fontSize: 13, bold: true, color: OK, valign: "middle" });
    // いつ付く・外れるか
    T(s, "いつ・どのリストに・何が付くか (外れるか)", { x: 0.45, y: 4.3, w: 8, h: 0.35, fontSize: 13, bold: true, color: MUTED });
    const rows = d.auto;
    const rh = Math.min(0.44, 2.15 / rows.length);
    rows.forEach(([when, list, what, role], i) => {
      const y = 4.7 + i * rh;
      box(s, 0.45, y, 12.45, rh - 0.04, i % 2 ? "FFFFFF" : HEX.lt2, { square: true });
      T(s, when, { x: 0.6, y, w: 3.0, h: rh - 0.04, fontSize: 11.5, bold: true, valign: "middle" });
      T(s, list, { x: 3.65, y, w: 2.4, h: rh - 0.04, fontSize: 11.5, valign: "middle", color: HEX.dk2 });
      icon(s, role === "ban" ? "ban" : "userplus", 6.1, y + (rh - 0.04 - 0.3) / 2, 0.3, roleCol[role]);
      T(s, what, { x: 6.5, y, w: 6.3, h: rh - 0.04, fontSize: 11.5, valign: "middle", color: role === "ban" ? NG : HEX.dk1, bold: role === "ban" });
    });
  };

  // ---- 手で設定するもの
  out.manual = () => {
    const s = content("手で設定するもの — 最初に 1 回と、人が変わったとき", section);
    const cols = [
      ["最初に 1 回 (構築のとき)", R.admin, "admin", "管理者", [
        "再雇用支援専用のサイトを作り、所有者を管理者とフロー用アカウントにする",
        "所有者以外がサイトに人を招待できないようにする (Set-SPOSite の DisableSharingForNonOwners)",
        "リストごとに継承を切り、働き方支援グループを付ける。写しのリストは「版を作らない」にする",
        v === "apps" ? "部署ごとのグループを作る。フローの「実行のみのユーザー」に全社員のグループを入れ、Office 365 Users の接続だけ「実行する人が指定」にする" : "部署ごとのグループを作る。行を選んで動かすフローの「実行のみのユーザー」に働き方支援のグループを入れる",
      ]],
      ["人が変わったとき (運用)", R.hr, "hr", "働き方支援担当", [
        "受入担当の追加・異動・退職: 部署のグループのメンバーと受入担当リストを直す",
        "働き方支援担当の交代: 働き方支援グループのメンバーを直す",
        "部署に見せる項目を変える: 公開項目設定のリストを直す (写しは自動で作り直し)",
        "社員情報の取り込み (頻度は決めてほしいこと)",
      ]],
    ];
    cols.forEach(([h, c, k, who, items], j) => {
      const x = 0.45 + j * 6.35;
      box(s, x, 1.3, 6.1, 4.2, "FFFFFF", { line: c, lw: 1.5 });
      icon(s, k, x + 0.2, 1.45, 0.6, c);
      T(s, h, { x: x + 0.95, y: 1.42, w: 5, h: 0.4, fontSize: 15, bold: true, color: c });
      T(s, who, { x: x + 0.95, y: 1.8, w: 5, h: 0.3, fontSize: 11, color: MUTED });
      items.forEach((t, i) => {
        num(s, x + 0.25, 2.35 + i * 0.75, i + 1, c, 0.32);
        T(s, t, { x: x + 0.7, y: 2.3 + i * 0.75, w: 5.25, h: 0.7, fontSize: 12, valign: "middle" });
      });
    });
    box(s, 0.45, 5.7, 12.45, 1.2, "FDECEA");
    icon(s, "ban", 0.6, 5.92, 0.6, NG);
    T(s, "しないこと", { x: 1.35, y: 5.82, w: 3, h: 0.32, fontSize: 13, bold: true, color: NG });
    T(s, "行ごとの権限を手で付ける・外す / 「共有」で人に送る (共有すると、その行の継承が自動で切れる) / リストの権限をその場の判断で変える (変えるときは管理者に頼む)", { x: 1.35, y: 6.15, w: 11.4, h: 0.7, fontSize: 12.5, color: NG });
  };

  // ---- 確かめ方
  out.check = () => {
    const s = content("見えてはいけないものが見えていないかの確かめ方", section);
    box(s, 0.45, 1.3, 6.4, 5.55, "FFFFFF", { line: "C9D6D9" });
    icon(s, "check", 0.65, 1.45, 0.6, HEX.dk2);
    T(s, "テスト: 役割ごとの確認用アカウントで、リストを直接開く", { x: 1.4, y: 1.45, w: 5.3, h: 0.6, fontSize: 13, bold: true, color: HEX.dk2, valign: "middle" });
    T(s, "アプリやメールではなく、SharePoint のリストを直接開いて確かめる (画面で隠しているだけ、を見逃さない)", { x: 0.7, y: 2.15, w: 6.0, h: 0.65, fontSize: 11, color: MUTED });
    d.expect.forEach(([who, see], i) => {
      const y = 2.95 + i * 0.68;
      const role = who.startsWith("希望者") ? R.app : who.startsWith("受入") ? R.dept : R.hr;
      chip(s, 0.7, y + 0.12, who, role, 1.6, 0.36, 11);
      T(s, see, { x: 2.45, y, w: 4.25, h: 0.6, fontSize: 12, valign: "middle" });
    });
    box(s, 7.1, 1.3, 5.8, 3.4, "FFFFFF", { line: "C9D6D9" });
    icon(s, "clock", 7.3, 1.45, 0.6, R.hr);
    T(s, "定期の点検 (働き方支援担当と管理者)", { x: 8.05, y: 1.45, w: 4.7, h: 0.6, fontSize: 13, bold: true, color: R.hr, valign: "middle" });
    [["監査ログの「権限を付けた・外した」記録と、提示・否認の件数が合う"], ["フローが止まったときのメールが残っていない"], ["部署のグループのメンバーが、今の受入担当と合う"], ["実行のみのユーザーのグループが、今の担当と合う"]].forEach(([t], i) => {
      icon(s, "ok", 7.35, 2.25 + i * 0.6, 0.36, "2E7D32");
      T(s, t, { x: 7.85, y: 2.2 + i * 0.6, w: 4.9, h: 0.5, fontSize: 12, valign: "middle" });
    });
    box(s, 7.1, 4.9, 5.8, 1.95, "FFFFFF", { line: "C9D6D9" });
    icon(s, "users", 7.3, 5.05, 0.6, R.dept);
    T(s, "異動・退職のとき", { x: 8.05, y: 5.05, w: 4.7, h: 0.6, fontSize: 13, bold: true, color: R.dept, valign: "middle" });
    T(s, `部署のグループから外す → その部署の${v === "apps" ? "募集・写し・調整台帳" : "写し"}は、その人からすぐ見えなくなる (行に付けているのは人ではなくグループのため)`, { x: 7.35, y: 5.7, w: 5.4, h: 1.05, fontSize: 12 });
  };
  return out;
}

module.exports = { add, V, SRC };
