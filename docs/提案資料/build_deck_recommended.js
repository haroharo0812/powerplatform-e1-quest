// 再雇用支援 推奨構成 (Forms + Power Automate + SharePoint リスト) のご説明 — 前半は図解だけ
const { make, THEME } = require("./deck_common");
const perm = require("./deck_perm");
const { applyTheme } = require(process.env.SKILL_DIR + "/scripts/apply_theme.js");
const OUT = process.argv[2] || "deck2.pptx";

async function build() {
  const ctx = await make({ title: "再雇用支援 推奨構成のご説明", subject: "Forms・Power Automate・SharePoint リストで作るもの", footer: "再雇用支援 推奨構成のご説明 (検討用)" });
  const { pres, C, H, HEX, R, TOOL, MUTED, ROLE_NAME, nm } = ctx;
  const { T, box, icon, arrow, chip, actor, content, table } = H;
  const processSlide = (sp) => H.processSlide(sp, "図解");
  const P = perm.add(ctx, "forms", "図解");

  // ---- 1. 表紙
  pres.addSection({ title: "図解" });
  {
    const s = pres.addSlide({ masterName: "TITLE", sectionTitle: "図解" });
    s.addText("再雇用支援 推奨構成のご説明", { placeholder: "title" });
    s.addText("Forms で入れて、Power Automate が処理し、SharePoint リストに残す (Power Apps の画面 0・Forms 2・ビュー 5)\n働き方支援担当との合意用 (ベンダーの見積の前に) / 2026-10-12 検討用", { placeholder: "body" });
    s.addNotes("前半は図だけで流れをつかんでもらい、細かい文字の情報は後半にまとめています。");
  }

  // ---- 2. 今との違い
  {
    const s = content("今 (desknet's NEO AppSuite) とどう変わるか", "図解");
    box(s, 0.45, 1.3, 4.4, 4.9, HEX.lt2);
    T(s, "今: AppSuite", { x: 0.7, y: 1.45, w: 4, h: 0.4, fontSize: 16, bold: true, color: C.accent1 });
    box(s, 0.75, 2.0, 3.8, 3.6, "FFFFFF", { line: "9FB3B8", shadow: true });
    T(s, "1 つのアプリ", { x: 0.95, y: 2.1, w: 3.4, h: 0.35, fontSize: 13, bold: true, color: MUTED });
    [["入力の画面", "forms", TOOL.forms], ["一覧", "list", TOOL.list], ["権限", "lock", "7D8E94"], ["通知", "mail", TOOL.mail]].forEach(([t, k, c], i) => {
      icon(s, k, 1.0 + (i % 2) * 1.8, 2.6 + Math.floor(i / 2) * 1.35, 0.6, c);
      T(s, t, { x: 0.75 + (i % 2) * 1.8, y: 3.25 + Math.floor(i / 2) * 1.35, w: 1.1, h: 0.3, fontSize: 11, align: "center" });
    });
    T(s, "処理の流れはアプリの中に隠れていて見えない", { x: 0.75, y: 5.65, w: 3.9, h: 0.45, fontSize: 11, color: MUTED, align: "center" });
    arrow(s, 5.0, 3.75, 5.8, 3.75, HEX.accent2, { w: 4 });
    box(s, 5.95, 1.3, 6.95, 4.9, "FFFFFF", { line: "C9D6D9" });
    T(s, "これから: 役目ごとに部品が分かれる", { x: 6.2, y: 1.45, w: 6.5, h: 0.4, fontSize: 16, bold: true, color: C.accent1 });
    const parts = [["入れる", "forms", TOOL.forms, "Microsoft Forms", "申請・募集"], ["処理する", "pa", TOOL.pa, "Power Automate", "照合・写し・権限・承認"], ["残す・見る", "list", TOOL.list, "SharePoint リスト", "申請・調整・条件"], ["知らせる・答える", "mail", TOOL.mail, "メール・承認", "部署・本人の回答"]];
    parts.forEach(([h, k, c, n, d], i) => {
      const x = 6.2 + i * 1.68;
      T(s, h, { x, y: 2.05, w: 1.5, h: 0.3, fontSize: 12, bold: true, align: "center", color: c });
      icon(s, k, x + 0.33, 2.45, 0.85, c);
      T(s, n, { x: x - 0.05, y: 3.4, w: 1.6, h: 0.55, fontSize: 11, bold: true, align: "center" });
      T(s, d, { x: x - 0.05, y: 3.95, w: 1.6, h: 0.55, fontSize: 10, align: "center", color: MUTED });
      if (i < 3) arrow(s, x + 1.25, 2.87, x + 1.62, 2.87, "7D8E94");
    });
    box(s, 6.2, 4.75, 6.45, 1.2, "EAF2FB");
    icon(s, "lock", 6.35, 4.95, 0.55, "7D8E94");
    T(s, "権限は SharePoint リストごと・行ごとに付ける。列ごとには付けられないので、見せる項目だけの「写し」のリストを分けて作る", { x: 7.05, y: 4.85, w: 5.5, h: 1.0, fontSize: 12, valign: "middle" });
    T(s, "部品が分かれる分、「誰が・何に・何を入れ、どう処理され、どのリストに残り、誰が見られるか」を先に図で決めておく (次のページから)", { x: 0.45, y: 6.4, w: 12.45, h: 0.55, fontSize: 13, bold: true, color: C.accent2 });
  }

  // ---- 3. 全体ポンチ図
  {
    const s = content("全体の構成", "図解");
    // 列見出し
    [["誰が", 0.4], ["何に入れるか", 2.2], ["", 4.6], ["できるリスト (見られる人)", 6.7], ["知らせる・答える", 11.05]].forEach(([h, x]) => h && T(s, h, { x, y: 1.1, w: 3, h: 0.3, fontSize: 11, bold: true, color: MUTED }));
    const rows = [
      { y: 1.55, who: ["user", "希望者", R.app], tool: ["forms", TOOL.forms, "Forms: 再雇用の申請"] },
      { y: 2.85, who: ["users", "受入部署", R.dept], tool: ["forms", TOOL.forms, "Forms: 受入れの募集"] },
      { y: 4.15, who: ["hr", "働き方支援", R.hr], tool: ["touch", TOOL.auto, "リストの行を選んで「自動化」(提示・条件)"] },
      { y: 5.45, who: ["admin", "管理者・働き方支援", R.admin], tool: ["csv", TOOL.excel, "社員情報の Excel / CSV"] },
    ];
    rows.forEach((r) => {
      actor(s, 0.75, r.y, r.who[0], r.who[1], r.who[2], 0.6);
      arrow(s, 1.5, r.y + 0.3, 2.15, r.y + 0.3);
      icon(s, r.tool[0], 2.25, r.y, 0.6, r.tool[1]);
      T(s, r.tool[2], { x: 2.95, y: r.y - 0.02, w: 1.75, h: 0.75, fontSize: 10.5, bold: true, color: r.tool[1], valign: "middle" });
      arrow(s, 4.7, r.y + 0.3, 5.0, 3.85, TOOL.pa);
    });
    // Power Automate
    box(s, 5.0, 1.55, 1.55, 4.6, "EAF2FB", { line: TOOL.pa, lw: 1.5 });
    icon(s, "pa", 5.35, 1.7, 0.85, TOOL.pa);
    T(s, "Power Automate", { x: 5.0, y: 2.6, w: 1.55, h: 0.3, fontSize: 11, bold: true, align: "center", color: TOOL.pa });
    T(s, "照合する\n氏名・所属を足す\n写しを作る\n行に権限を付ける\n承認を回す\n契約書を PDF に\n毎朝まとめて知らせる", { x: 5.1, y: 3.0, w: 1.4, h: 3.0, fontSize: 10, color: C.text1, align: "center" });
    // リスト (2 列)
    const L = [
      ["社員情報", ["hr"]], ["再雇用申請", ["hr"]],
      ["部署募集", ["hr"]], ["写し (部署向け)", ["dept", "hr"], { dept: "提示した部署" }],
      ["調整台帳", ["hr"]], ["雇用条件・合意履歴", ["hr"]],
      ["公開項目設定", ["hr"]], ["契約書 (PDF)", ["hr"]],
    ];
    L.forEach(([n, roles, labels], i) => {
      const x = 6.75 + (i % 2) * 2.15, y = 1.5 + Math.floor(i / 2) * 1.18;
      box(s, x, y, 2.05, 1.05, "FFFFFF", { line: TOOL.list, lw: 1.1, shadow: true });
      icon(s, n.startsWith("契約書") ? "pdf" : "list", x + 0.08, y + 0.08, 0.32, n.startsWith("契約書") ? TOOL.pdf : TOOL.list);
      T(s, n, { x: x + 0.45, y: y + 0.08, w: 1.55, h: 0.34, fontSize: 11, bold: true, color: C.accent1, valign: "middle" });
      let cx = x + 0.1;
      roles.forEach((r) => { const lb = (labels && labels[r]) || ROLE_NAME[r]; const w = lb.length * 0.125 + 0.18; chip(s, cx, y + 0.62, lb, R[r], w, 0.28, 9); cx += w + 0.05; });
    });
    arrow(s, 6.55, 3.85, 6.75, 3.85, TOOL.pa);
    T(s, "ほかに: 規程パターン・部署・受入担当 (働き方支援だけ)・監査ログ", { x: 6.75, y: 6.25, w: 4.25, h: 0.35, fontSize: 10, color: MUTED });
    // 知らせる
    const N = [["appr", TOOL.appr, "部署へ: 候補の承認 / 否認", R.dept], ["appr", TOOL.appr, "本人へ: 条件の合意 / 否認", R.app], ["mail", TOOL.mail, "本人へ: 受付・結果のメール", R.app], ["clock", R.hr, "働き方支援へ: 毎朝の一覧", R.hr]];
    N.forEach(([k, c, t, rc], i) => {
      const y = 1.5 + i * 1.18;
      arrow(s, 11.05, y + 0.3, 11.3, y + 0.3, "7D8E94");
      icon(s, k, 11.35, y + 0.02, 0.55, c);
      T(s, t, { x: 11.95, y: y - 0.05, w: 1.05, h: 0.75, fontSize: 9.5, bold: true, color: rc, valign: "middle" });
    });
    box(s, 0.4, 6.62, 12.5, 0.38, HEX.lt2);
    T(s, "希望者はリストを読まない (出した内容は Forms の控え、条件は承認の依頼で見る)。部署が読めるのは写しの自部署の行だけ。リストに書くのは Power Automate だけ", { x: 0.55, y: 6.62, w: 12.3, h: 0.38, fontSize: 11, bold: true, color: C.accent1, valign: "middle" });
  }

  P.counts();

  // ---- 4〜9. 業務の流れ
  processSlide({
    title: "図解 1: 社員情報の取り込み (正本は CSV)",
    who: { icon: "admin", name: "管理者・働き方支援", color: R.admin, sub: "人事の一覧を書き出して置く" },
    tool: { icon: "csv", name: "Excel / CSV を所定のフォルダへ", color: TOOL.excel },
    inputs: ["社員番号*", "氏名*", "メール*", "所属*", "職種*", "生年月日*", "定年到達日*", "等級 (あれば)", "直近の評価 (あれば)"],
    inputNote: "人事システムとはつながないので、書き出した一覧を置く",
    flowName: "社員情報の取り込み",
    steps: ["ファイルが置かれたら動く (または毎週)", "1 行ずつ社員番号で探す", "あれば更新・なければ追加", "結果 (件数・失敗) を働き方支援へ"],
    lists: [{ name: "社員情報", h: 2.6, cols: "社員番号 / 氏名 / メール / 所属 / 職種 / 生年月日 / 定年到達日 / 等級 / 評価 / 取込日", roles: ["hr"] }],
    notify: [{ icon: "mail", text: "働き方支援へ: 取り込みの結果", color: R.hr }],
    foot: "補完: 全件の入れ替えなど件数が多いときは、管理者が CSV を一括で取り込む (PowerShell・リストのグリッドに貼り付け)",
  });
  processSlide({
    title: "図解 2: 再雇用の申請",
    who: { icon: "user", name: "希望者", color: R.app, sub: "組織内だけ・名前を記録するフォーム" },
    tool: { icon: "forms", name: "Forms: 再雇用の申請", color: TOOL.forms },
    inputs: ["社員番号*", "規程パターン* (選択)", "希望職種* (選択)", "希望勤務地* (選択)", "希望勤務日数*", "保有資格", "スキル・経験", "自己PR", "希望賃金", "健康上の配慮", "家庭の事情", "私用の連絡先"],
    inputNote: "氏名・所属は入れさせない (社員情報から入れる)",
    flowName: "申請の受付",
    steps: ["回答者のメールと社員番号を社員情報で照合", "6 桁か・重複がないか・規程パターンの日数の範囲か", "氏名・所属・職種・定年到達日を社員情報から足す", "再雇用申請に入れる (合わなければ「照合エラー」)", "本人に受付のメール・働き方支援に新着のメール"],
    lists: [{ name: "再雇用申請", h: 2.9, cols: "申請者 / 社員番号 / 氏名 / 所属 / 職種 / 定年到達日 / 規程パターン / 希望 (職種・勤務地・日数) / 資格 / スキル / 自己PR / 希望賃金 / 健康 / 家庭の事情 / 連絡先 / 状態 / 照合結果", roles: ["hr"] }],
    notify: [{ icon: "mail", text: "本人へ: 受け付けました", color: R.app }, { icon: "mail", text: "働き方支援へ: 新しい申請", color: R.hr }],
    foot: "申請リストは働き方支援担当だけが見られる。本人も部署もこのリストは開けない",
  });
  processSlide({
    title: "図解 3: 受入部署の募集",
    who: { icon: "users", name: "受入部署", color: R.dept, sub: "部署の担当者 (受入担当リストに登録された人)" },
    tool: { icon: "forms", name: "Forms: 受入れの募集", color: TOOL.forms },
    inputs: ["職種* (選択)", "業務内容*", "勤務地* (選択)", "受入れ可能な規程パターン* (複数選択)", "週の日数 (下限・上限)*", "必要なスキル", "人数*", "受入開始日*"],
    inputNote: "部署名は入れさせない (回答者から決める)",
    flowName: "募集の登録",
    steps: ["回答者のメールで受入担当リストを引き、部署を決める", "受入担当でなければ働き方支援へ知らせて終わる", "部署募集に入れる (状態 = 募集中)", "働き方支援に新着のメール"],
    lists: [{ name: "部署募集", h: 2.6, cols: "部署 / 職種 / 業務内容 / 勤務地 / 受入れ可能なパターン / 週日数 / 必要なスキル / 人数 / 受入開始日 / 募集状態 / 登録者", roles: ["hr"] }],
    notify: [{ icon: "mail", text: "働き方支援へ: 新しい募集", color: R.hr }],
    foot: "部署は他部署の名前で募集を出せない。出した内容は Forms の控えで確かめる",
  });
  processSlide({
    title: "図解 4: 部署への提示と部署の回答",
    who: { icon: "hr", name: "働き方支援", color: R.hr, sub: "合う募集をビューで探してから" },
    tool: { icon: "touch", name: "申請の行を選んで「自動化」", color: TOOL.auto },
    inputs: ["申請 (行を選ぶ)*", "募集ID*"],
    inputH: 4.6,
    inputNote: "どの項目を部署に見せるかは「公開項目設定」で先に決めておく",
    flowName: "部署へ提示と回答",
    steps: ["実行した人が働き方支援か・規程パターンが合うか", "公開してよい項目だけで写しを作る (氏名を伏せる設定なら「候補者 #番号」)", "写しの行に提示先の部署だけ閲覧を付ける", "調整台帳に行を作る (部署回答待ち)", "部署の担当者に承認 (承認 / 否認) を依頼", "答えと理由を調整台帳に書く"],
    stepGap: 0.64,
    lists: [
      { name: "写し (部署向け申請情報)", h: 2.15, cols: "表示名 / 所属 / 職種 / 定年到達日 / 規程パターン / 希望 / 資格 / スキル / 自己PR (公開の項目だけ)", roles: ["dept", "hr"], labels: { dept: "提示した部署" } },
      { name: "調整台帳", h: 2.2, cols: "申請 / 募集 / 部署 / 状態 / 部署の回答者・日時・コメント / 支援メモ / 最終更新", roles: ["hr"] },
    ],
    notify: [{ icon: "appr", text: "部署へ: 承認の依頼", color: R.dept }, { icon: "mail", text: "働き方支援へ: 部署の回答", color: R.hr }],
    foot: "部署はメール (承認の依頼) と写しのリンクで候補を見て、承認・否認する。賃金・健康などは写しに無い",
  });
  processSlide({
    title: "図解 5: 雇用条件の合意と契約書",
    who: { icon: "hr", name: "働き方支援", color: R.hr, sub: "部署が承認した調整について" },
    tool: { icon: "touch", name: "調整台帳の行を選んで「自動化」", color: TOOL.auto },
    inputs: ["週の日数*", "1 日の時間*", "月額*", "契約期間*", "業務内容*", "勤務地*", "開始日*"],
    flowName: "条件の合意 → 契約書の作成",
    steps: ["条件の新しい版を作る (前の版は残す)", "本人に承認 (合意 / 否認) を依頼", "合意なら働き方支援担当が最終の承認", "答えをすべて合意履歴に残す", "成約になったら、ひな形に差し込んで PDF に", "契約書を保存 → 印刷して本人に渡す"],
    stepGap: 0.64,
    lists: [
      { name: "雇用条件・合意履歴", h: 2.15, cols: "版 / 週日数 / 時間 / 月額 / 期間 / 業務 / 勤務地 / 開始日 / 誰が・いつ・合意か否認か・理由", roles: ["hr"] },
      { name: "契約書 (PDF)", h: 1.5, cols: "再雇用契約書_社員番号_版.pdf", roles: ["hr"] },
    ],
    notify: [{ icon: "appr", text: "本人へ: 条件の確認の依頼", color: R.app }, { icon: "print", text: "本人へ: 契約書は印刷して手渡し", color: R.app }],
    foot: "本人は承認の依頼で自分の条件を見て答える。条件・履歴・契約書のリストは働き方支援担当だけ",
  });
  {
    const s = content("図解 6: 状況の確認と働きかけ", "図解");
    // 左: ビュー
    box(s, 0.45, 1.3, 6.1, 4.9, "FFFFFF", { line: TOOL.list, lw: 1.25, shadow: true });
    icon(s, "list", 0.6, 1.42, 0.4, TOOL.list);
    T(s, "調整台帳のビュー (働き方支援担当)", { x: 1.1, y: 1.42, w: 5.3, h: 0.4, fontSize: 13, bold: true, color: C.accent1, valign: "middle" });
    [["部署回答待ち", "9 日", R.dept], ["本人回答待ち", "6 日", R.app], ["条件調整中", "2 日", R.hr], ["最終確認待ち", "1 日", R.hr], ["未提示", "8 日", R.hr], ["契約済", "-", "8A9AA0"]].forEach(([st, d, c], i) => {
      const y = 2.0 + i * 0.6;
      box(s, 0.65, y, 5.7, 0.5, i % 2 ? "FFFFFF" : HEX.lt2, { square: true });
      T(s, `申請 #${[5, 8, 7, 9, 38, 10][i]}`, { x: 0.8, y, w: 1.1, h: 0.5, fontSize: 11, valign: "middle" });
      chip(s, 1.95, y + 0.1, st, c, 1.6, 0.3, 10);
      T(s, "止まって " + d, { x: 3.75, y, w: 1.3, h: 0.5, fontSize: 11, valign: "middle", bold: d === "9 日" || d === "8 日", color: d === "9 日" || d === "8 日" ? HEX.accent6 : HEX.dk1 });
      T(s, ["受入部署", "希望者", "働き方支援", "働き方支援", "働き方支援", "-"][i], { x: 5.05, y, w: 1.25, h: 0.5, fontSize: 10, valign: "middle", color: MUTED });
    });
    T(s, "状態ごと・古い順のビューを用意しておく", { x: 0.65, y: 5.7, w: 5.7, h: 0.35, fontSize: 11, color: MUTED });
    // 右: 毎朝と働きかけ
    icon(s, "clock", 7.0, 1.4, 0.7, TOOL.pa);
    T(s, "毎朝 8:00 Power Automate が、5 日以上止まっている調整と 7 日以上未提示の申請を 1 通にまとめて送る", { x: 7.85, y: 1.4, w: 5.0, h: 0.8, fontSize: 13, valign: "middle" });
    arrow(s, 7.35, 2.2, 7.35, 2.75, "7D8E94");
    actor(s, 7.05, 2.8, "hr", "働き方支援", R.hr, 0.62);
    T(s, "状況を見て判断する", { x: 7.85, y: 2.9, w: 5.0, h: 0.4, fontSize: 13, valign: "middle" });
    arrow(s, 7.35, 3.8, 7.35, 4.3, "7D8E94");
    icon(s, "mail", 7.05, 4.35, 0.62, TOOL.mail);
    T(s, "共有メールボックスから本人・部署へ「回答のお願い」などを送り、調整台帳のメモに記録する (手作業)", { x: 7.85, y: 4.3, w: 5.0, h: 0.8, fontSize: 13, valign: "middle" });
    box(s, 7.0, 5.35, 5.9, 0.85, HEX.lt2);
    T(s, "AppSuite の一覧画面の代わりは「リストのビュー」。並び替え・絞り込み・状態ごとのまとめはビューで作れる", { x: 7.15, y: 5.35, w: 5.65, h: 0.85, fontSize: 12, valign: "middle", color: C.accent1, bold: true });
  }

  // ---- 10. 項目はどのリストに入るか
  {
    const s = content("図解 7: 項目はどのリストに入るか (列の権限の代わり)", "図解");
    const F = [
      ["社員番号", "本人", 1, 0], ["氏名", "社員情報", 1, 2], ["所属", "社員情報", 1, 1], ["職種", "社員情報", 1, 1], ["定年到達日", "社員情報", 1, 1],
      ["規程パターン", "本人", 1, 1], ["希望 (職種・勤務地・日数)", "本人", 1, 1], ["保有資格", "本人", 1, 1], ["スキル・経験", "本人", 1, 1], ["自己PR", "本人", 1, 2],
      ["希望賃金", "本人", 2, 0], ["等級・直近の評価", "社員情報", 2, 0], ["健康上の配慮", "本人", 2, 0], ["家庭の事情", "本人", 2, 0], ["私用の連絡先", "本人", 2, 0],
    ];
    const x0 = 0.45, top = 1.55, rh = 0.33;
    T(s, "項目", { x: x0, y: 1.2, w: 2.6, h: 0.3, fontSize: 11, bold: true, color: MUTED });
    T(s, "入れる人", { x: 3.1, y: 1.2, w: 1.2, h: 0.3, fontSize: 11, bold: true, color: MUTED });
    T(s, "再雇用申請", { x: 4.45, y: 1.2, w: 1.8, h: 0.3, fontSize: 11, bold: true, color: C.accent1, align: "center" });
    T(s, "写し (部署向け)", { x: 6.65, y: 1.2, w: 1.8, h: 0.3, fontSize: 11, bold: true, color: R.dept, align: "center" });
    F.forEach(([n, who, sens, pub], i) => {
      const y = top + i * rh;
      box(s, x0, y, 8.0, rh - 0.04, sens === 2 ? "FBEAE8" : (i % 2 ? "FFFFFF" : HEX.lt2), { square: true });
      T(s, n, { x: x0 + 0.1, y, w: 2.5, h: rh - 0.04, fontSize: 11, valign: "middle", bold: sens === 2, color: sens === 2 ? HEX.accent6 : HEX.dk1 });
      T(s, who, { x: 3.1, y, w: 1.2, h: rh - 0.04, fontSize: 10, valign: "middle", color: who === "本人" ? R.app : MUTED });
      s.addShape(pres.shapes.OVAL, { x: 5.25, y: y + 0.06, w: 0.18, h: 0.18, fill: { color: HEX.accent1 }, line: { type: "none" }, objectName: nm("dot") });
      if (pub === 1) s.addShape(pres.shapes.OVAL, { x: 7.45, y: y + 0.06, w: 0.18, h: 0.18, fill: { color: R.dept }, line: { type: "none" }, objectName: nm("dot") });
      else if (pub === 2) s.addShape(pres.shapes.OVAL, { x: 7.45, y: y + 0.06, w: 0.18, h: 0.18, fill: { color: "FFFFFF" }, line: { color: R.dept, width: 1.5 }, objectName: nm("dot") });
      else T(s, "-", { x: 7.3, y, w: 0.5, h: rh - 0.04, fontSize: 11, align: "center", valign: "middle", color: "9AA8AD" });
    });
    // 右の説明 (図の凡例)
    box(s, 8.75, 1.2, 4.15, 5.25, "FFFFFF", { line: "C9D6D9" });
    const leg = [["●", HEX.accent1, "再雇用申請に入る (働き方支援担当だけが見られる)"], ["●", R.dept, "写しにも入る (提示した部署が見られる)"], ["○", R.dept, "初期値は公開。申請ごとに伏せられる (例: 自己PR に家庭の事情が書かれていたとき)"], ["-", "9AA8AD", "写しには列ごと無い (部署はどうやっても見られない)"]];
    leg.forEach(([m, c, t], i) => {
      T(s, m, { x: 8.95, y: 1.4 + i * 0.85, w: 0.35, h: 0.4, fontSize: 18, bold: true, color: c, align: "center" });
      T(s, t, { x: 9.35, y: 1.4 + i * 0.85, w: 3.4, h: 0.8, fontSize: 11 });
    });
    box(s, 8.95, 4.85, 3.75, 1.45, "FBEAE8", { square: false });
    T(s, "赤の項目 (機微) を部署に出すときは、働き方支援担当が「公開項目設定」で理由 (本人の同意など) を入れたときだけ。変えると写しは作り直される", { x: 9.1, y: 4.9, w: 3.5, h: 1.35, fontSize: 10.5, color: HEX.accent6 });
    T(s, "どれを写しに出すかは働き方支援担当が「公開項目設定」で決める (図は初期値)", { x: 0.45, y: 6.55, w: 8.0, h: 0.35, fontSize: 11, color: MUTED });
  }

  // ---- 11. 誰がどのリストを見られるか
  {
    const s = content("図解 8: 誰がどのリストを見られるか", "図解");
    const roles = [["希望者", R.app, "user"], ["受入部署", R.dept, "users"], ["働き方支援", R.hr, "hr"], ["管理者", R.admin, "admin"], ["Power Automate", TOOL.pa, "pa"]];
    const lists = ["社員情報", "再雇用申請", "部署募集", "写し (部署向け)", "調整台帳", "雇用条件・合意履歴", "契約書 (PDF)", "公開項目設定", "規程パターン・部署・受入担当", "監査ログ"];
    const cx0 = 3.6, cw = 1.85, ry0 = 2.15, rh = 0.43;
    roles.forEach(([n, c, k], j) => {
      icon(s, k, cx0 + j * cw + (cw - 0.55) / 2, 1.15, 0.55, c);
      T(s, n, { x: cx0 + j * cw, y: 1.72, w: cw, h: 0.3, fontSize: 11, bold: true, align: "center", color: c });
    });
    // セルの中身: e=見られる, w=書く, s=サイトの所有者, d=自部署の行だけ
    const M = [
      ["-", "-", "e", "s", "w"], ["-", "-", "e", "s", "w"], ["-", "-", "e", "s", "w"], ["-", "d", "e", "s", "w"], ["-", "-", "e", "s", "w"],
      ["-", "-", "e", "s", "w"], ["-", "-", "e", "s", "w"], ["-", "-", "ew", "s", "e"], ["-", "-", "e", "s", "e"], ["-", "-", "e", "s", "w"],
    ];
    lists.forEach((l, i) => {
      const y = ry0 + i * rh;
      box(s, 0.45, y, 3.1 + cw * 5, rh - 0.05, i % 2 ? "FFFFFF" : HEX.lt2, { square: true });
      T(s, l, { x: 0.6, y, w: 2.95, h: rh - 0.05, fontSize: 11, bold: true, valign: "middle" });
      M[i].forEach((v, j) => {
        const x = cx0 + j * cw;
        if (v === "-") { T(s, "-", { x, y, w: cw, h: rh - 0.05, fontSize: 12, align: "center", valign: "middle", color: "9AA8AD" }); return; }
        const label = { e: "見られる", d: "自部署の行だけ", s: "管理 (構築・保守)", w: "書く", ew: "見る・直す" }[v];
        const col = { e: R.hr, d: R.dept, s: R.admin, w: TOOL.pa, ew: R.hr }[v];
        chip(s, x + 0.12, y + 0.05, label, col, cw - 0.24, 0.28, 9.5);
      });
    });
    T(s, "希望者の列は全部「-」: 希望者はリストを開けない。自分の内容は Forms の控え、条件は承認の依頼、契約書は印刷で受け取る", { x: 0.45, y: 6.5, w: 12.45, h: 0.4, fontSize: 12, bold: true, color: C.accent1 });
  }

  // ---- 権限の設定 (3 段・自動・手動・確かめ方)
  P.layers();
  P.auto();
  P.manual();
  P.check();

  // ---- 12. 1 件の申請の流れ
  {
    const s = content("図解 9: 1 件の申請が流れる順番", "図解");
    const st = [["受付", R.app, "希望者が Forms で申請", "再雇用申請"], ["部署回答待ち", R.hr, "働き方支援が提示", "写し・調整台帳"], ["部署承認", R.dept, "部署が承認の依頼で回答", "調整台帳"], ["本人確認中", R.hr, "働き方支援が条件を提示", "雇用条件"], ["最終確認中", R.app, "本人が合意", "合意履歴"], ["成約", R.hr, "働き方支援が最終承認", "合意履歴"], ["契約書発行済", TOOL.pa, "自動で PDF → 印刷", "契約書"]];
    const w = 1.72;
    st.forEach(([n, c, who, l], i) => {
      const x = 0.45 + i * (w + 0.07);
      s.addShape(pres.shapes.CHEVRON, { x, y: 1.6, w, h: 0.8, fill: { color: c }, line: { type: "none" }, objectName: nm("chev") });
      T(s, n, { x: x + 0.22, y: 1.6, w: w - 0.4, h: 0.8, fontSize: 11, bold: true, color: "FFFFFF", align: "center", valign: "middle" });
      T(s, who, { x, y: 2.6, w, h: 0.75, fontSize: 11, align: "center" });
      icon(s, "list", x + w / 2 - 0.2, 3.45, 0.4, TOOL.list);
      T(s, l, { x, y: 3.9, w, h: 0.4, fontSize: 10, align: "center", color: C.accent1, bold: true });
    });
    T(s, "分かれ道", { x: 0.45, y: 4.6, w: 3, h: 0.35, fontSize: 13, bold: true, color: C.accent2 });
    const br = [["部署否認", "理由を残して終わり → 働き方支援がほかの募集を探す"], ["本人否認", "理由を残して「条件見直し」→ 働き方支援が次の版を作る"], ["最終確認で否認", "「条件見直し」に戻る"], ["取下げ", "働き方支援が止める (本人の辞退など)"]];
    br.forEach(([h, d], i) => {
      const x = 0.45 + (i % 2) * 6.25, y = 5.05 + Math.floor(i / 2) * 0.75;
      chip(s, x, y + 0.08, h, i === 3 ? "8A9AA0" : HEX.accent6, 1.7, 0.36, 11);
      T(s, d, { x: x + 1.85, y, w: 4.3, h: 0.55, fontSize: 12, valign: "middle" });
    });
    T(s, "どの状態の変化も Power Automate が監査ログに残す (誰が・いつ・どの状態からどの状態へ)", { x: 0.45, y: 6.6, w: 12.45, h: 0.35, fontSize: 11, color: MUTED });
  }

  // ============================================================ 文字情報
  pres.addSection({ title: "詳しい内容" });
  {
    const s = pres.addSlide({ masterName: "SECTION", sectionTitle: "詳しい内容" });
    s.addText("詳しい内容", { placeholder: "title" });
    s.addText("リストの列・フロー・社員情報の取り込み・手作業・できないこと・決めてほしいこと", { placeholder: "body" });
  }
  {
    const s = content("リストの一覧 (1/2)", "詳しい内容");
    table(s, [
      ["リスト", "主な列", "見られる人", "書く人"],
      ["社員情報", "社員番号・氏名・メール・所属・職種・生年月日・定年到達日・等級・評価・取込日", "働き方支援", "取り込みのフロー (補完は管理者)"],
      ["再雇用申請", "申請者・社員番号・氏名・所属・職種・定年到達日・規程パターン・希望職種・希望勤務地・希望勤務日数・資格・スキル・自己PR・希望賃金・健康上の配慮・家庭の事情・私用の連絡先・状態・照合結果・申請日", "働き方支援", "申請の受付のフロー"],
      ["部署募集", "部署・職種・業務内容・勤務地・受入れ可能なパターン・週日数 (下限・上限)・必要なスキル・人数・受入開始日・募集状態・登録者", "働き方支援", "募集の登録のフロー"],
      ["写し (部署向け申請情報)", "表示名・申請ID・公開先の部署・公開してよい項目 (所属・職種・定年到達日・規程パターン・希望・資格・スキル・自己PR)", "提示した部署 (その行だけ・版なし)・働き方支援", "提示のフロー・公開項目の再反映のフロー"],
      ["調整台帳", "申請ID・表示名・募集・部署・状態・部署の回答者・回答日時・部署コメント・支援メモ・最終更新・完了", "働き方支援", "提示のフロー・条件のフロー (メモは働き方支援)"],
    ], { x: 0.45, y: 1.2, w: 12.45, colW: [2.3, 6.0, 2.25, 1.9], fs: 11.5, hfs: 12 });
  }
  {
    const s = content("リストの一覧 (2/2)", "詳しい内容");
    table(s, [
      ["リスト", "主な列", "見られる人", "書く人"],
      ["雇用条件", "調整ID・版・本人・週日数・1 日の時間・月額・契約期間・業務内容・勤務地・開始日・最新", "働き方支援", "条件の合意のフロー"],
      ["合意履歴", "調整ID・版・段階 (本人の合意 / 働き方支援の承認)・結果・回答者・コメント・日時", "働き方支援", "条件の合意のフロー"],
      ["公開項目設定", "項目・部署に公開・区分 (基本・業務・機微)・理由・対象の申請", "働き方支援", "働き方支援 (直接)"],
      ["規程パターン", "コード・名称・週日数 (下限・上限)・1 日の時間・契約期間・更新の上限年齢・賃金の形・有効", "働き方支援", "働き方支援 (直接)"],
      ["部署・受入担当", "部署名・拠点 / 受入担当の氏名・メール・部署", "働き方支援", "働き方支援 (直接)"],
      ["監査ログ", "操作・調整ID・申請ID・前後の状態・操作者・日時・内容", "働き方支援", "すべてのフロー"],
      ["契約書・様式 (ライブラリ)", "契約書の PDF / 契約書のひな形 (HTML)", "働き方支援", "契約書のフロー / 働き方支援"],
      ["取り込み用 (ライブラリ)", "社員情報の Excel / CSV", "働き方支援・管理者", "働き方支援・管理者"],
    ], { x: 0.45, y: 1.2, w: 12.45, colW: [2.3, 6.0, 2.25, 1.9], fs: 11.5, hfs: 12 });
    T(s, "どのリストも、希望者と (写しを除いて) 部署には権限を付けない。サイトの所有者は管理者とフロー用アカウントだけ", { x: 0.45, y: 6.45, w: 12.45, h: 0.45, fontSize: 12, bold: true, color: C.accent1 });
  }
  {
    const s = content("フローの一覧 (8 本)", "詳しい内容");
    table(s, [
      ["フロー", "きっかけ", "すること"],
      ["社員情報の取り込み", "取り込み用フォルダに Excel を置いたとき (または毎週)", "社員番号で探して更新・追加 → 結果を働き方支援へ"],
      ["申請の受付", "Forms (申請) に回答が届いたとき", "社員情報で照合 → 氏名・所属などを足して申請に入れる → 本人と働き方支援へメール"],
      ["募集の登録", "Forms (募集) に回答が届いたとき", "回答者の部署を受入担当から決めて募集に入れる → 働き方支援へメール"],
      ["部署へ提示と回答", "申請の行を選んで「自動化」(入力: 募集ID)", "写しを作って部署に閲覧 → 調整台帳 → 部署に承認の依頼 → 答えを記録"],
      ["条件の合意", "調整台帳の行を選んで「自動化」(入力: 条件)", "新しい版 → 本人の合意 → 働き方支援の承認 → 合意履歴"],
      ["契約書の作成", "調整台帳が「成約」になったとき", "ひな形に差し込み → OneDrive で PDF (2MB まで) → 契約書ライブラリ"],
      ["公開項目の再反映", "公開項目設定を変えたとき", "進行中の写しを削除して作り直す (非公開の値を残さない)"],
      ["滞留の通知", "毎朝 8:00", "止まっている調整・未提示の申請を 1 通にまとめて働き方支援へ"],
    ], { x: 0.45, y: 1.2, w: 12.45, colW: [2.4, 4.0, 6.05], fs: 12, hfs: 12 });
    T(s, "すべて標準コネクタ (SharePoint・Forms・Outlook・Office 365 Users・承認・OneDrive・Excel Online)。フローの所有者はフロー用アカウントと働き方支援担当だけ。機微を扱う手順は「セキュリティで保護された入力 / 出力」をオン", { x: 0.45, y: 6.2, w: 12.45, h: 0.7, fontSize: 12, color: C.text1 });
  }
  {
    const s = content("社員情報の取り込み: フローが基本、CSV の一括取り込みで補う", "詳しい内容");
    table(s, [
      ["", "フローで取り込む (基本)", "CSV を一括で取り込む (補完)"],
      ["やり方", "人事の一覧を Excel の表にして取り込み用フォルダに置くと、フローが社員番号で追加・更新する", "管理者が PowerShell (PnP) で取り込む、またはリストの「グリッドで編集」に貼り付ける"],
      ["向いている場面", "毎月・異動のたびの差分、再雇用の対象者 (定年到達まで 1 年以内など) の追加", "最初の全件の登録・全件の入れ替え・フローが止まったときの立て直し"],
      ["件数の目安", "1 人あたり 2〜3 回の操作。全社員 (例: 3,000 人) を毎回だと 1 日の上限 6,000 を超える見込み → 対象者に絞る", "上限に関係しない (Power Automate を使わない)"],
      ["誰が", "働き方支援担当がファイルを置く", "管理者 (構築・保守の権限を持つ人)"],
    ], { x: 0.45, y: 1.2, w: 12.45, colW: [2.0, 5.25, 5.2], fs: 12, hfs: 13 });
    box(s, 0.45, 5.2, 12.45, 1.65, HEX.lt2);
    T(s, "決めてほしいこと", { x: 0.65, y: 5.3, w: 4, h: 0.35, fontSize: 13, bold: true, color: C.accent1 });
    T(s, [
      { text: "人事の一覧に出せる列 (社員番号・氏名・メール・所属・職種・生年月日・定年到達日、等級・評価は出せるか)", options: { bullet: true, breakLine: true } },
      { text: "取り込みの頻度 (毎月・異動の都度) と、全社員か対象者だけか", options: { bullet: true, breakLine: true } },
      { text: "メールが社員番号と 1 対 1 で結び付くか (照合に使う)", options: { bullet: true } },
    ], { x: 0.65, y: 5.65, w: 12.1, h: 1.15, fontSize: 12, paraSpaceAfter: 2 });
  }
  {
    const s = content("働き方支援担当の手作業: 年 80 件で約 54 時間 (目安)", "詳しい内容");
    const tasks = [["マッチング (ビューで探す)", 20.0], ["状況の確認 (毎朝の一覧とビュー)", 13.0], ["働きかけ (メール)", 6.7], ["条件の提示 (自動化を実行)", 4.0], ["社員情報の取り込み", 3.0], ["部署へ提示 (自動化を実行)", 2.5], ["契約書の印刷と手渡し", 2.0], ["照合エラーの確認", 1.3], ["Forms の選択肢の手直し", 1.0]];
    s.addChart(pres.charts.BAR, [{ name: "時間 / 年", labels: tasks.map((t) => t[0]), values: tasks.map((t) => t[1]) }], {
      x: 0.45, y: 1.2, w: 7.6, h: 5.6, barDir: "bar", chartColors: [HEX.accent2], showValue: true, dataLabelPosition: "outEnd", dataLabelFontSize: 11, dataLabelFontFace: "+mn-lt",
      catAxisLabelFontSize: 11, catAxisLabelFontFace: "+mn-lt", valAxisLabelFontSize: 10, valAxisLabelFontFace: "+mn-lt", catAxisLabelColor: "4A5A60", valAxisLabelColor: MUTED,
      valGridLine: { color: "D9E2E4", size: 0.5 }, catGridLine: { style: "none" }, showLegend: false, catAxisOrientation: "maxMin",
      showTitle: true, title: "手作業の時間 / 年 (1 回の分数は仮の値)", titleFontSize: 12, titleFontFace: "+mn-lt", titleColor: "1F2A30", objectName: nm("chart"),
    });
    box(s, 8.35, 1.2, 4.55, 1.5, HEX.lt2);
    T(s, "約 54 時間 / 年", { x: 8.55, y: 1.3, w: 4.2, h: 0.8, fontSize: 32, bold: true, color: C.accent2 });
    T(s, "マッチング 15 分・提示 2 分・働きかけ 10 分・契約書の手渡し 5 分などを仮に置いた値", { x: 8.55, y: 2.05, w: 4.2, h: 0.6, fontSize: 10, color: MUTED });
    box(s, 8.35, 2.9, 4.55, 3.9, "FFFFFF", { line: "C9D6D9" });
    T(s, "起きやすいことと防ぎ方", { x: 8.55, y: 3.0, w: 4.2, h: 0.35, fontSize: 13, bold: true, color: C.accent1 });
    T(s, [
      { text: "マッチングの見落とし → 規程パターンが合わない提示はフローが断る・2 人で確かめる", options: { bullet: true, breakLine: true } },
      { text: "止まった調整に気づくのが遅れる → 毎朝の一覧が届く", options: { bullet: true, breakLine: true } },
      { text: "Forms の選択肢と規程パターンのずれ → 規程を変えたら Forms も直す手順にする", options: { bullet: true, breakLine: true } },
      { text: "人が手で権限を付ける作業は入れない (付け忘れがそのまま漏れになる)", options: { bullet: true } },
    ], { x: 8.55, y: 3.4, w: 4.2, h: 3.3, fontSize: 11.5, paraSpaceAfter: 6 });
  }
  {
    const s = content("Forms でできないこと・仕様上できないこと", "詳しい内容");
    table(s, [
      ["事柄", "どうなるか", "この構成での扱い"],
      ["Forms は「出すだけ」", "出した後に一覧を見る・直すことはできない", "直すときは働き方支援担当がリストで直す。本人は Forms の控えで内容を確かめる"],
      ["Forms の選択肢", "SharePoint リストとは連動しない", "規程パターン・職種の選択肢は Forms 側で手で合わせる"],
      ["Forms の入力チェック", "数値かどうかまで (6 桁かどうかは見られない)", "6 桁・本人の番号かはフローで確かめ、合わなければ「照合エラー」"],
      ["Forms の回答そのもの", "Forms にも人事の情報が残る", "フォームの所有者は働き方支援のグループ。取り込んだ後に回答を消す運用"],
      ["列 (項目) ごとの権限", "SharePoint には無い (権限は行まで)", "見せてよい項目だけの写しを作る"],
      ["Word テンプレートへの差し込み", "プレミアムなので使えない", "HTML のひな形 → OneDrive で PDF"],
      ["電子署名", "SharePoint eSignature は従量課金の別契約", "署名・押印は今の手段のまま。合意の証跡は承認の記録と合意履歴"],
      ["Teams での通知・承認", "今は別のツールを使っているので外す", "共有メールボックスのメールと承認センター"],
    ], { x: 0.45, y: 1.2, w: 12.45, colW: [2.8, 4.1, 5.55], fs: 12, hfs: 12 });
  }
  {
    const s = content("決めてほしいこと・検証で確かめること", "詳しい内容");
    box(s, 0.45, 1.25, 6.1, 5.55, HEX.lt2);
    T(s, "決めてほしいこと", { x: 0.7, y: 1.4, w: 5.6, h: 0.4, fontSize: 15, bold: true, color: C.accent1 });
    T(s, [
      { text: "この推奨構成 (Forms + Power Automate + リスト) で見積を取ってよいか", options: { bullet: true, breakLine: true } },
      { text: "手作業 (年 約 54 時間の目安) を受け持つ人と、定年の到達が集まる時期の体制", options: { bullet: true, breakLine: true } },
      { text: "部署に出す項目の初期値 (図解 7) と、機微を出すときの決まり", options: { bullet: true, breakLine: true } },
      { text: "社員情報の列・頻度・対象 (全社員か対象者だけか)", options: { bullet: true, breakLine: true } },
      { text: "受入担当 (部署ごとの正・副) の登録と、異動のときの更新", options: { bullet: true } },
    ], { x: 0.7, y: 1.9, w: 5.65, h: 4.8, fontSize: 13, paraSpaceAfter: 8 });
    box(s, 6.8, 1.25, 6.1, 5.55, "FBE9E0");
    T(s, "検証用の環境で先に確かめること", { x: 7.05, y: 1.4, w: 5.6, h: 0.4, fontSize: 15, bold: true, color: C.accent2 });
    T(s, [
      { text: "Forms の回答者のメールを取り出して照合できること・回答者が控えを受け取れる設定", options: { bullet: true, breakLine: true } },
      { text: "「選択したアイテムに対して」で実行した人を確かめ、働き方支援以外は断られること", options: { bullet: true, breakLine: true } },
      { text: "版の表示を外した権限で、部署が写しを読めること・過去の値が見えないこと", options: { bullet: true, breakLine: true } },
      { text: "社員情報の取り込みの件数と所要時間 (上限 6,000 / 日の内側か)", options: { bullet: true, breakLine: true } },
      { text: "契約書の体裁が PDF でどこまで保たれるか", options: { bullet: true } },
    ], { x: 7.05, y: 1.9, w: 5.65, h: 4.8, fontSize: 13, paraSpaceAfter: 8 });
  }

  await pres.writeFile({ fileName: OUT });
  await applyTheme(OUT, THEME);
  console.log("written", OUT);
}
build().catch((e) => { console.error(e); process.exit(1); });
