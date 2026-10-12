// 再雇用支援 Power Apps 版 (画面は 3 つだけ) のご説明 — 前半は図解だけ
const { make, THEME } = require("./deck_common");
const perm = require("./deck_perm");
const { applyTheme } = require(process.env.SKILL_DIR + "/scripts/apply_theme.js");
const OUT = process.argv[2] || "deck3.pptx";

(async () => {
  const ctx = await make({ title: "再雇用支援 Power Apps 版 (画面 3 つ) のご説明", subject: "画面を最小限に絞った Power Apps の構成", footer: "再雇用支援 Power Apps 版 (画面 3 つ) のご説明 (検討用)" });
  const { pres, C, H, HEX, R, TOOL, MUTED } = ctx;
  const P = perm.add(ctx, "apps", "図解");
  const { T, box, icon, arrow, chip, actor, content, section, table, win, field, button, note, processSlide, num } = H;
  const APP = TOOL.papps;

  /*============================================================ 図解 */
  pres.addSection({ title: "図解" });
  {
    const s = pres.addSlide({ masterName: "TITLE", sectionTitle: "図解" });
    s.addText("再雇用支援 Power Apps 版のご説明", { placeholder: "title" });
    s.addText("画面は 3 つだけ (希望者 1・受入部署 1・働き方支援 1)\nForms 版と同じリスト・権限・フローの考え方で、入力と閲覧をアプリにまとめる / 2026-10-12 検討用", { placeholder: "body" });
  }
  // 2. Forms 版との違い
  {
    const s = content("Forms 版と何が変わるか", "図解");
    const cols = [["Forms 版", TOOL.forms, [["forms", TOOL.forms, "入れる: Forms 2 つ"], ["mail", TOOL.mail, "見る (本人・部署): メールと承認"], ["list", TOOL.list, "見る (働き方支援): リストのビュー"]]],
      ["Power Apps 版", APP, [["app", APP, "入れる: アプリの画面"], ["app", APP, "見る (本人・部署): アプリの画面"], ["app", APP, "見る (働き方支援): アプリの画面"]]]];
    cols.forEach(([h, c, rows], k) => {
      const x = 0.45 + k * 6.35;
      box(s, x, 1.3, 6.1, 3.9, k ? "F7EEF5" : "F3F7F4");
      T(s, h, { x: x + 0.25, y: 1.42, w: 5.5, h: 0.45, fontSize: 18, bold: true, color: c });
      rows.forEach(([ic, col, t], i) => {
        icon(s, ic, x + 0.3, 2.05 + i * 1.0, 0.65, col);
        T(s, t, { x: x + 1.15, y: 2.1 + i * 1.0, w: 4.7, h: 0.55, fontSize: 15, valign: "middle" });
      });
    });
    arrow(s, 6.45, 3.25, 6.8, 3.25, HEX.accent2, { w: 4 });
    box(s, 0.45, 5.45, 12.45, 1.4, HEX.lt2);
    icon(s, "lock", 0.65, 5.68, 0.6, "7D8E94");
    T(s, "変わらないもの: リストの分け方 (写し)・書き込みはすべて Power Automate・働き方支援担当が全体を管理。アプリが読むのは「その人が SharePoint で読める行」だけなので、画面で隠すことに頼らない", { x: 1.45, y: 5.5, w: 11.3, h: 1.3, fontSize: 14, valign: "middle" });
  }
  // 3. 全体の構成
  {
    const s = content("全体の構成", "図解");
    [["誰が", 0.4], ["どの画面で", 2.2], ["できるリスト (見られる人)", 6.7], ["知らせる", 11.05]].forEach(([h, x]) => T(s, h, { x, y: 1.1, w: 3, h: 0.3, fontSize: 11, bold: true, color: MUTED }));
    const rows = [
      [1.55, "user", "希望者", R.app, "app", APP, "画面 A: 申請と状況"],
      [2.85, "users", "受入部署", R.dept, "app", APP, "画面 B: 募集と候補"],
      [4.15, "hr", "働き方支援", R.hr, "app", APP, "画面 C: 進捗とマッチング"],
      [5.45, "admin", "管理者・働き方支援", R.admin, "csv", TOOL.excel, "社員情報の Excel / CSV"],
    ];
    rows.forEach(([y, wk, wn, wc, tk, tc, tn]) => {
      actor(s, 0.75, y, wk, wn, wc, 0.6);
      arrow(s, 1.5, y + 0.3, 2.15, y + 0.3);
      icon(s, tk, 2.25, y, 0.6, tc);
      T(s, tn, { x: 2.95, y: y - 0.02, w: 1.75, h: 0.65, fontSize: 11, bold: true, color: tc, valign: "middle" });
      arrow(s, 4.7, y + 0.3, 5.0, 3.85, TOOL.pa);
    });
    box(s, 5.0, 1.55, 1.55, 4.6, "EAF2FB", { line: TOOL.pa, lw: 1.5 });
    icon(s, "pa", 5.35, 1.7, 0.85, TOOL.pa);
    T(s, "Power Automate", { x: 5.0, y: 2.6, w: 1.55, h: 0.3, fontSize: 11, bold: true, align: "center", color: TOOL.pa });
    T(s, "照合する\n氏名・所属を足す\n写しを作る\n行に権限を付ける\n回答を記録する\n契約書を PDF に\n毎朝まとめて知らせる", { x: 5.1, y: 3.0, w: 1.4, h: 3.0, fontSize: 10, align: "center" });
    const L = [["社員情報", ["hr"]], ["再雇用申請", ["app", "hr"], { app: "本人の行" }], ["部署募集", ["dept", "hr"], { dept: "自部署の行" }], ["写し (部署向け)", ["dept", "hr"], { dept: "提示した部署" }],
      ["調整台帳", ["dept", "hr"], { dept: "自部署の行" }], ["雇用条件・合意履歴", ["app", "hr"], { app: "本人の行" }], ["公開項目設定", ["hr"]], ["契約書 (PDF)", ["app", "hr"], { app: "本人の分" }]];
    L.forEach(([n, roles, labels], i) => {
      const x = 6.75 + (i % 2) * 2.15, y = 1.5 + Math.floor(i / 2) * 1.18;
      box(s, x, y, 2.05, 1.05, "FFFFFF", { line: TOOL.list, lw: 1.1, shadow: true });
      icon(s, n.startsWith("契約書") ? "pdf" : "list", x + 0.08, y + 0.08, 0.32, n.startsWith("契約書") ? TOOL.pdf : TOOL.list);
      T(s, n, { x: x + 0.45, y: y + 0.08, w: 1.55, h: 0.34, fontSize: 11, bold: true, color: C.accent1, valign: "middle" });
      let cx = x + 0.1;
      roles.forEach((r) => { const lb = (labels && labels[r]) || ({ app: "希望者", dept: "受入部署", hr: "働き方支援" })[r]; const w = lb.length * 0.125 + 0.18; chip(s, cx, y + 0.62, lb, R[r], w, 0.28, 9); cx += w + 0.05; });
    });
    arrow(s, 6.55, 3.85, 6.75, 3.85, TOOL.pa);
    T(s, "ほかに: 規程パターン・部署・受入担当 (全員が読む = 画面の選択肢)・監査ログ (働き方支援)", { x: 6.75, y: 6.25, w: 4.25, h: 0.35, fontSize: 10, color: MUTED });
    [["mail", TOOL.mail, "部署へ: 候補が届いた", R.dept], ["mail", TOOL.mail, "本人へ: 条件が届いた", R.app], ["mail", TOOL.mail, "本人へ: 受付・結果", R.app], ["clock", R.hr, "働き方支援へ: 毎朝の一覧", R.hr]].forEach(([k, c, t, rc], i) => {
      const y = 1.5 + i * 1.18;
      arrow(s, 11.05, y + 0.3, 11.3, y + 0.3);
      icon(s, k, 11.35, y + 0.02, 0.55, c);
      T(s, t, { x: 11.95, y: y - 0.05, w: 1.05, h: 0.75, fontSize: 9.5, bold: true, color: rc, valign: "middle" });
    });
    box(s, 0.4, 6.62, 12.5, 0.38, HEX.lt2);
    T(s, "メールは「届いたこと」だけを知らせ、中身はアプリで見る。アプリはリストを読むだけで、書くのは Power Automate だけ", { x: 0.55, y: 6.62, w: 12.3, h: 0.38, fontSize: 11, bold: true, color: C.accent1, valign: "middle" });
  }
  P.counts();
  // 4. 画面の地図
  {
    const s = content("画面は 3 つ — 開いた人の役割で最初の画面が決まる", "図解");
    icon(s, "app", 0.6, 2.95, 0.9, APP);
    T(s, "アプリを開く", { x: 0.3, y: 3.9, w: 1.5, h: 0.3, fontSize: 12, bold: true, align: "center", color: APP });
    T(s, "受入担当リストに載っているか・働き方支援か", { x: 0.25, y: 4.25, w: 1.6, h: 0.8, fontSize: 10, align: "center", color: MUTED });
    const sc = [["A", "申請と状況", R.app, "希望者", ["申請する (まだ申請していないとき)", "自分の状況 (どこまで進んだか)", "雇用条件を見て 合意 / 否認", "契約書 (PDF) を開く"]],
      ["B", "募集と候補", R.dept, "受入部署", ["募集を登録する・見直す", "提示された候補を見る (公開の項目だけ)", "承認 / 否認 (否認は理由が必須)"]],
      ["C", "進捗とマッチング", R.hr, "働き方支援", ["進捗ボード (状況・止まっている日数)", "申請の全項目を見る", "合う募集を見て 部署へ提示", "雇用条件を提示・最終承認"]]];
    sc.forEach(([k, n, c, who, items], i) => {
      const y = 1.25 + i * 1.8;
      arrow(s, 1.55, 3.4, 2.3, y + 0.75, "7D8E94");
      box(s, 2.35, y, 10.5, 1.6, "FFFFFF", { line: c, lw: 1.5, shadow: true });
      s.addShape(pres.shapes.OVAL, { x: 2.55, y: y + 0.4, w: 0.8, h: 0.8, fill: { color: c }, line: { type: "none" } });
      T(s, k, { x: 2.55, y: y + 0.4, w: 0.8, h: 0.8, fontSize: 28, bold: true, color: "FFFFFF", align: "center", valign: "middle" });
      T(s, n, { x: 3.55, y: y + 0.15, w: 3, h: 0.45, fontSize: 18, bold: true, color: c });
      chip(s, 3.55, y + 0.7, who, c, 1.4, 0.32, 11);
      items.forEach((t, j) => T(s, "・" + t, { x: 5.6 + (j % 2) * 3.6, y: y + 0.25 + Math.floor(j / 2) * 0.6, w: 3.5, h: 0.55, fontSize: 12, valign: "middle" }));
    });
    T(s, "公開項目・規程パターン・受入担当の設定は、画面を作らずリストで直接直す (働き方支援担当)", { x: 2.35, y: 6.65, w: 10.5, h: 0.35, fontSize: 12, bold: true, color: C.accent2 });
  }
  // 5. 画面 A
  {
    const s = content("画面 A: 申請と状況 (希望者)", "図解");
    win(s, 0.45, 1.25, 8.4, 5.5, "再雇用支援 — 申請と状況 (松本 茂 さん)", R.app);
    T(s, "申請", { x: 0.65, y: 1.75, w: 3.8, h: 0.3, fontSize: 12, bold: true, color: R.app });
    field(s, 0.65, 2.1, 3.9, "社員番号 *", "100138");
    field(s, 0.65, 2.5, 3.9, "氏名・所属", "松本 茂・総務部 (自動)", { disabled: true });
    field(s, 0.65, 2.9, 3.9, "規程パターン *", "C: 短日勤務  ▼");
    field(s, 0.65, 3.3, 3.9, "週の日数 *", "● 3 日  ○ 4 日");
    field(s, 0.65, 3.7, 3.9, "希望職種 *", "事務  ▼");
    field(s, 0.65, 4.1, 3.9, "希望勤務地 *", "本社  ▼");
    field(s, 0.65, 4.5, 3.9, "スキル・経験", "Excel、顧客対応");
    field(s, 0.65, 4.9, 3.9, "健康上の配慮", "(働き方支援担当だけが見ます)");
    button(s, 0.65, 5.45, 1.6, "申請する", R.app);
    T(s, "必須がそろうまで押せない", { x: 2.4, y: 5.48, w: 2.2, h: 0.3, fontSize: 9.5, color: MUTED });
    s.addShape(pres.shapes.LINE, { x: 4.75, y: 1.75, w: 0, h: 4.8, line: { color: "D5DEE1", width: 1 } });
    T(s, "自分の状況", { x: 4.95, y: 1.75, w: 3.7, h: 0.3, fontSize: 12, bold: true, color: R.app });
    ["申請を受け付けました 9/2", "部署へ提示しました 9/10", "部署が承認しました 9/14", "雇用条件 (第 2 版) が届いています"].forEach((t, i) => {
      s.addShape(pres.shapes.OVAL, { x: 5.0, y: 2.2 + i * 0.42, w: 0.16, h: 0.16, fill: { color: i < 3 ? R.dept : HEX.accent2 }, line: { type: "none" } });
      T(s, t, { x: 5.25, y: 2.12 + i * 0.42, w: 3.4, h: 0.3, fontSize: 10.5 });
    });
    box(s, 4.95, 3.95, 3.7, 1.3, HEX.lt2, { square: true });
    T(s, "雇用条件 第 2 版: 週 4 日・7.5 時間・月額 228,000 円・12 か月・総務部 事務・本社", { x: 5.05, y: 4.0, w: 3.5, h: 0.65, fontSize: 10.5 });
    button(s, 5.05, 4.75, 1.6, "合意する", R.dept);
    button(s, 6.85, 4.75, 1.6, "否認する", HEX.accent6);
    T(s, "契約書 (PDF): 発行後にここから開く", { x: 4.95, y: 5.45, w: 3.7, h: 0.3, fontSize: 10, color: MUTED });
    note(s, 9.15, 1.35, 1, "申請していなければ左、申請済みなら右だけが出る (1 画面で切り替え)", 3.75, R.app);
    note(s, 9.15, 2.4, 2, "氏名・所属は社員情報から自動。規程パターン・職種は選択肢のリストから出る", 3.75, R.app);
    note(s, 9.15, 3.45, 3, "見えるのは自分の申請・条件・契約書だけ (SharePoint の行の権限)", 3.75, R.app);
    note(s, 9.15, 4.5, 4, "合意・否認のボタンは Power Automate を呼び、合意履歴に残す", 3.75, R.app);
    note(s, 9.15, 5.55, 5, "否認は理由が必須 (入れないと押せない)", 3.75, R.app);
  }
  // 6. 画面 B
  {
    const s = content("画面 B: 募集と候補 (受入部署)", "図解");
    win(s, 0.45, 1.25, 8.4, 5.5, "再雇用支援 — 募集と候補 (製造部 佐々木 剛 さん)", R.dept);
    T(s, "自部署の募集", { x: 0.65, y: 1.75, w: 3.8, h: 0.3, fontSize: 12, bold: true, color: R.dept });
    field(s, 0.65, 2.1, 3.9, "職種 *", "設備保全  ▼");
    field(s, 0.65, 2.5, 3.9, "業務内容 *", "設備の点検・修理");
    field(s, 0.65, 2.9, 3.9, "勤務地 *", "工場  ▼");
    T(s, "受入れ可能な規程パターン *", { x: 0.65, y: 3.32, w: 3.9, h: 0.3, fontSize: 10.5, color: "4A5A60" });
    ["A", "B", "C", "D", "E"].forEach((c, i) => {
      const on = c === "A" || c === "D";
      s.addShape(pres.shapes.ROUNDED_RECTANGLE, { x: 0.65 + i * 0.55, y: 3.62, w: 0.46, h: 0.3, rectRadius: 0.05, fill: { color: on ? R.dept : "E1E7E9" }, line: { type: "none" } });
      T(s, c, { x: 0.65 + i * 0.55, y: 3.62, w: 0.46, h: 0.3, fontSize: 11, bold: true, color: on ? "FFFFFF" : MUTED, align: "center", valign: "middle" });
    });
    field(s, 0.65, 4.05, 3.9, "週の日数 *", "2 〜 5 日");
    field(s, 0.65, 4.45, 3.9, "必要なスキル", "保全、電気");
    button(s, 0.65, 5.0, 1.6, "登録する", R.dept);
    T(s, "部署は選ばない (開いた人の部署)", { x: 0.65, y: 5.45, w: 3.9, h: 0.3, fontSize: 9.5, color: MUTED });
    s.addShape(pres.shapes.LINE, { x: 4.75, y: 1.75, w: 0, h: 4.8, line: { color: "D5DEE1", width: 1 } });
    T(s, "提示された候補 (2 件)", { x: 4.95, y: 1.75, w: 3.7, h: 0.3, fontSize: 12, bold: true, color: R.dept });
    box(s, 4.95, 2.1, 3.7, 1.55, HEX.lt2, { square: true });
    T(s, "候補者 #12  回答待ち", { x: 5.05, y: 2.15, w: 3.5, h: 0.3, fontSize: 11, bold: true });
    T(s, "設備保全 / 工場 / 週 3 日 / 規程 D\nスキル: 保全、安全衛生\n資格: 第二種電気工事士", { x: 5.05, y: 2.45, w: 3.5, h: 1.1, fontSize: 10.5 });
    T(s, "コメント (否認は必須)", { x: 4.95, y: 3.75, w: 3.7, h: 0.3, fontSize: 10, color: "4A5A60" });
    s.addShape(pres.shapes.RECTANGLE, { x: 4.95, y: 4.05, w: 3.7, h: 0.55, fill: { color: "FFFFFF" }, line: { color: "9FB3B8", width: 1 } });
    button(s, 4.95, 4.8, 1.75, "承認", R.dept);
    button(s, 6.9, 4.8, 1.75, "否認", HEX.accent6, { disabled: true });
    T(s, "候補者 #27  承認済み 9/20", { x: 4.95, y: 5.35, w: 3.7, h: 0.3, fontSize: 10.5, color: MUTED });
    note(s, 9.15, 1.35, 1, "左が自部署の募集、右が提示された候補 (1 画面)", 3.75, R.dept);
    note(s, 9.15, 2.4, 2, "候補は「写し」を読むので、賃金・健康・家庭・評価は欄自体が無い", 3.75, R.dept);
    note(s, 9.15, 3.45, 3, "見えるのは自部署に提示された候補と自部署の募集だけ", 3.75, R.dept);
    note(s, 9.15, 4.5, 4, "承認・否認は Power Automate が部署と状態を確かめて書く (二重回答・他部署の回答は断る)", 3.75, R.dept);
  }
  // 7. 画面 C
  {
    const s = content("画面 C: 進捗とマッチング (働き方支援)", "図解");
    win(s, 0.45, 1.25, 8.4, 5.5, "再雇用支援 — 進捗とマッチング", R.hr);
    T(s, "進捗ボード (止まっている順)", { x: 0.65, y: 1.75, w: 3.9, h: 0.3, fontSize: 12, bold: true, color: R.hr });
    [["#5 清水 正", "部署回答待ち", "9 日", R.dept], ["#38 井上 隆", "未提示", "8 日", R.hr], ["#8 池田 幸子", "本人回答待ち", "6 日", R.app], ["#7 森 恵子", "条件調整中", "2 日", R.hr], ["#9 橋本 典子", "最終確認待ち", "1 日", R.hr]].forEach(([n, st, d, c], i) => {
      const y = 2.1 + i * 0.5, sel = i === 1;
      box(s, 0.6, y, 4.0, 0.44, sel ? "FCE3D2" : (i % 2 ? "FFFFFF" : HEX.lt2), { square: true });
      T(s, n, { x: 0.7, y, w: 1.25, h: 0.44, fontSize: 10.5, valign: "middle", bold: sel });
      chip(s, 1.95, y + 0.07, st, c, 1.45, 0.3, 9.5);
      T(s, d, { x: 3.55, y, w: 0.9, h: 0.44, fontSize: 10.5, valign: "middle", bold: d === "9 日" || d === "8 日", color: d === "9 日" || d === "8 日" ? HEX.accent6 : HEX.dk1 });
    });
    button(s, 0.65, 4.75, 1.9, "働きかけのメール", R.hr);
    T(s, "メールの作成画面が開く (共有メールボックス)", { x: 0.65, y: 5.15, w: 3.9, h: 0.3, fontSize: 9.5, color: MUTED });
    s.addShape(pres.shapes.LINE, { x: 4.75, y: 1.75, w: 0, h: 4.8, line: { color: "D5DEE1", width: 1 } });
    T(s, "#38 井上 隆 (規程 D・設備保全・工場・週 3 日)", { x: 4.95, y: 1.75, w: 3.8, h: 0.3, fontSize: 11, bold: true, color: R.hr });
    T(s, "合う募集 (規程 D を受け入れる募集だけ)", { x: 4.95, y: 2.1, w: 3.8, h: 0.3, fontSize: 10, color: MUTED });
    [["製造部 設備保全", true], ["製造部 品質管理", false], ["総務部 設備保全", false]].forEach(([n, sel], i) => {
      const y = 2.42 + i * 0.42;
      box(s, 4.95, y, 3.7, 0.36, sel ? "FCE3D2" : HEX.lt2, { square: true });
      T(s, (sel ? "◉ " : "○ ") + n, { x: 5.05, y, w: 3.5, h: 0.36, fontSize: 10.5, valign: "middle", bold: sel });
    });
    button(s, 4.95, 3.75, 1.75, "部署へ提示", R.hr);
    T(s, "雇用条件 (部署が承認した後)", { x: 4.95, y: 4.3, w: 3.7, h: 0.3, fontSize: 10, color: MUTED });
    field(s, 4.95, 4.6, 3.7, "週日数・時間", "3 日・7.5 時間", { lw: 1.2 });
    field(s, 4.95, 4.98, 3.7, "月額・期間", "216,000 円・6 か月", { lw: 1.2 });
    button(s, 4.95, 5.5, 1.75, "条件を提示", R.hr);
    button(s, 6.9, 5.5, 1.75, "最終承認", R.dept, { disabled: true });
    note(s, 9.15, 1.35, 1, "左で申請を選ぶと、右にその人の合う募集と条件が出る (1 画面)", 3.75, R.hr);
    note(s, 9.15, 2.4, 2, "合う募集は規程パターンで絞って出す (点数の計算はしない)", 3.75, R.hr);
    note(s, 9.15, 3.45, 3, "「部署へ提示」で写しと調整台帳ができ、部署に権限とメール", 3.75, R.hr);
    note(s, 9.15, 4.5, 4, "最終承認は本人が合意してから押せる", 3.75, R.hr);
    note(s, 9.15, 5.55, 5, "全項目・経過の記録は申請を開くと出る (別の画面は作らない)", 3.75, R.hr);
  }
  // 8〜12. 業務の流れ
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
    foot: "Forms 版と同じ。補完として、全件の入れ替えなどは管理者が CSV を一括で取り込む",
  }, "図解");
  processSlide({
    title: "図解 2: 再雇用の申請 (画面 A)",
    who: { icon: "user", name: "希望者", color: R.app, sub: "アプリを開くと画面 A" },
    tool: { icon: "app", name: "画面 A の「申請する」", color: APP },
    inputs: ["社員番号*", "規程パターン* (選択)", "週の日数* (範囲内だけ)", "希望職種* (選択)", "希望勤務地* (選択)", "保有資格", "スキル・経験", "自己PR", "希望賃金", "健康上の配慮", "家庭の事情", "私用の連絡先"],
    inputFill: "F7EEF5",
    inputNote: "選択肢はリストから出る。6 桁でないとその場で赤枠",
    flowName: "申請の受付",
    steps: ["呼んだ人のメールと社員番号を社員情報で照合", "重複がないか・規程パターンの範囲か", "氏名・所属・職種・定年到達日を社員情報から足す", "申請に入れ、行の継承を切って本人と働き方支援に閲覧", "本人と働き方支援にメール"],
    lists: [{ name: "再雇用申請", h: 2.9, cols: "申請者 / 社員番号 / 氏名 / 所属 / 職種 / 定年到達日 / 規程パターン / 希望 / 資格 / スキル / 自己PR / 希望賃金 / 健康 / 家庭の事情 / 連絡先 / 状態", roles: ["app", "hr"], labels: { app: "本人の行" } }],
    notify: [{ icon: "mail", text: "本人へ: 受け付けました", color: R.app }, { icon: "mail", text: "働き方支援へ: 新しい申請", color: R.hr }],
    foot: "本人は画面 A で自分の申請と進み具合を見られる (他人の申請は SharePoint の権限で読めない)",
  }, "図解");
  processSlide({
    title: "図解 3: 受入部署の募集 (画面 B)",
    who: { icon: "users", name: "受入部署", color: R.dept, sub: "受入担当リストに載っている人" },
    tool: { icon: "app", name: "画面 B の「登録する」", color: APP },
    inputs: ["職種* (選択)", "業務内容*", "勤務地* (選択)", "受入れ可能な規程パターン* (複数)", "週の日数* (下限・上限)", "必要なスキル", "人数*", "受入開始日*"],
    inputFill: "F7EEF5",
    inputNote: "部署は選ばない (開いた人の部署で決まる)",
    flowName: "募集の登録",
    steps: ["呼んだ人の部署を受入担当リストで決める", "部署募集に入れる (状態 = 募集中)", "行に自部署のグループと働き方支援の閲覧を付ける", "働き方支援にメール"],
    lists: [{ name: "部署募集", h: 2.6, cols: "部署 / 職種 / 業務内容 / 勤務地 / 受入れ可能なパターン / 週日数 / 必要なスキル / 人数 / 受入開始日 / 募集状態 / 登録者", roles: ["dept", "hr"], labels: { dept: "自部署の行" } }],
    notify: [{ icon: "mail", text: "働き方支援へ: 新しい募集", color: R.hr }],
    foot: "部署は画面 B で自部署の募集を見直せる。他部署の募集は見えない",
  }, "図解");
  processSlide({
    title: "図解 4: 部署への提示と部署の回答 (画面 C → 画面 B)",
    who: { icon: "hr", name: "働き方支援", color: R.hr, sub: "画面 C で合う募集を選んで" },
    tool: { icon: "app", name: "画面 C の「部署へ提示」", color: APP },
    inputs: ["申請 (左で選ぶ)*", "募集 (右で選ぶ)*"],
    inputFill: "F7EEF5",
    inputNote: "部署に見せる項目は「公開項目設定」で先に決めておく",
    flowName: "部署へ提示 → 部署の回答",
    steps: ["呼んだ人が働き方支援か・規程パターンが合うか", "公開してよい項目だけで写しを作り、提示先の部署だけ閲覧", "調整台帳に行を作り、部署にメール", "部署が画面 B で承認 / 否認 (否認は理由)", "部署と状態を確かめて回答を書き、働き方支援へメール"],
    stepGap: 0.7,
    lists: [
      { name: "写し (部署向け申請情報)", h: 2.15, cols: "表示名 / 所属 / 職種 / 定年到達日 / 規程パターン / 希望 / 資格 / スキル / 自己PR (公開の項目だけ)", roles: ["dept", "hr"], labels: { dept: "提示した部署" } },
      { name: "調整台帳", h: 2.2, cols: "申請 / 募集 / 部署 / 状態 / 部署の回答者・日時・コメント / 最終更新", roles: ["dept", "hr"], labels: { dept: "自部署の行" } },
    ],
    notify: [{ icon: "mail", text: "部署へ: 候補が届いた", color: R.dept }, { icon: "mail", text: "働き方支援へ: 部署の回答", color: R.hr }],
    foot: "働き方支援担当のメモは調整台帳に置かない (部署が読めるため)。メモは働き方支援だけのリストに書く",
  }, "図解");
  processSlide({
    title: "図解 5: 雇用条件の合意と契約書 (画面 C → 画面 A → 画面 C)",
    who: { icon: "hr", name: "働き方支援", color: R.hr, sub: "部署が承認した調整について" },
    tool: { icon: "app", name: "画面 C の「条件を提示」", color: APP },
    inputs: ["週の日数*", "1 日の時間*", "月額*", "契約期間*", "業務内容*", "勤務地*", "開始日*"],
    inputFill: "F7EEF5",
    flowName: "条件の提示 → 合意の記録 → 契約書",
    steps: ["条件の新しい版を作り、本人の行に閲覧 (前の版は残す)", "本人が画面 A で合意 / 否認 → 合意履歴", "合意なら働き方支援が画面 C で最終承認 → 合意履歴", "成約でひな形に差し込み PDF に", "契約書に本人の閲覧を付ける → 本人は画面 A から開く"],
    stepGap: 0.7,
    lists: [
      { name: "雇用条件・合意履歴", h: 2.15, cols: "版 / 週日数 / 時間 / 月額 / 期間 / 業務 / 勤務地 / 開始日 / 誰が・いつ・合意か否認か・理由", roles: ["app", "hr"], labels: { app: "本人の行" } },
      { name: "契約書 (PDF)", h: 1.5, cols: "再雇用契約書_社員番号_版.pdf", roles: ["app", "hr"], labels: { app: "本人の分" } },
    ],
    notify: [{ icon: "mail", text: "本人へ: 条件が届いた", color: R.app }, { icon: "mail", text: "本人へ: 契約書ができた", color: R.app }],
    foot: "部署は条件・契約書を見られない。合意の証跡は合意履歴 (版・日時・回答者・理由) に残る",
  }, "図解");
  // 13. 誰がどのリストを見られるか
  {
    const s = content("図解 6: 誰がどのリストを見られるか (Power Apps 版)", "図解");
    const roles = [["希望者", R.app, "user"], ["受入部署", R.dept, "users"], ["働き方支援", R.hr, "hr"], ["管理者", R.admin, "admin"], ["Power Automate", TOOL.pa, "pa"]];
    const lists = ["社員情報", "再雇用申請", "部署募集", "写し (部署向け)", "調整台帳", "雇用条件・合意履歴", "契約書 (PDF)", "公開項目設定", "規程パターン・部署・受入担当", "監査ログ"];
    const M = [["-", "-", "e", "s", "w"], ["o", "-", "e", "s", "w"], ["-", "d", "e", "s", "w"], ["-", "p", "e", "s", "w"], ["-", "d", "e", "s", "w"], ["o", "-", "e", "s", "w"], ["o", "-", "e", "s", "w"], ["-", "-", "ew", "s", "e"], ["a", "a", "ew", "s", "e"], ["-", "-", "e", "s", "w"]];
    const cx0 = 3.6, cw = 1.85, ry0 = 2.15, rh = 0.43;
    roles.forEach(([n, c, k], j) => { icon(s, k, cx0 + j * cw + (cw - 0.55) / 2, 1.15, 0.55, c); T(s, n, { x: cx0 + j * cw, y: 1.72, w: cw, h: 0.3, fontSize: 11, bold: true, align: "center", color: c }); });
    lists.forEach((l, i) => {
      const y = ry0 + i * rh;
      box(s, 0.45, y, 3.1 + cw * 5, rh - 0.05, i % 2 ? "FFFFFF" : HEX.lt2, { square: true });
      T(s, l, { x: 0.6, y, w: 2.95, h: rh - 0.05, fontSize: 11, bold: true, valign: "middle" });
      M[i].forEach((v, j) => {
        const x = cx0 + j * cw;
        if (v === "-") { T(s, "-", { x, y, w: cw, h: rh - 0.05, fontSize: 12, align: "center", valign: "middle", color: "9AA8AD" }); return; }
        const label = { e: "見られる", o: "本人の行だけ", d: "自部署の行だけ", p: "提示された行だけ", a: "見られる (選択肢)", s: "管理 (構築・保守)", w: "書く", ew: "見る・直す" }[v];
        const col = { e: R.hr, o: R.app, d: R.dept, p: R.dept, a: "7D8E94", s: R.admin, w: TOOL.pa, ew: R.hr }[v];
        chip(s, x + 0.12, y + 0.05, label, col, cw - 0.24, 0.28, 9.5);
      });
    });
    T(s, "Forms 版との違い: 本人の行・自部署の行を、本人・部署が画面で読めるように、行ごとの権限を付けるリストが増える (Power Automate が付ける)", { x: 0.45, y: 6.6, w: 12.45, h: 0.4, fontSize: 12, bold: true, color: C.accent1 });
  }

  P.layers();
  P.auto();
  P.manual();
  P.check();

  /*============================================================ 文字情報 */
  pres.addSection({ title: "詳しい内容" });
  section("詳しい内容", "画面の部品・フロー・リスト・手作業・注意・決めてほしいこと", "詳しい内容");
  {
    const s = content("画面の部品 (3 画面)", "詳しい内容");
    table(s, [
      ["画面", "使う人", "部品", "読むリスト", "呼ぶフロー"],
      ["A 申請と状況", "希望者", "申請の入力欄 (選択肢はリストから)・状況の流れ・雇用条件と合意 / 否認のボタン・契約書のリンク", "再雇用申請 (本人の行)・雇用条件・合意履歴・契約書・規程パターン", "申請の受付・合意の記録"],
      ["B 募集と候補", "受入部署", "募集の入力欄・自部署の募集の一覧・提示された候補の一覧・承認 / 否認のボタンとコメント", "部署募集 (自部署)・写し (提示分)・調整台帳 (自部署)・規程パターン", "募集の登録・部署の回答"],
      ["C 進捗とマッチング", "働き方支援", "進捗ボード・申請の全項目・合う募集の一覧・部署へ提示・条件の入力・最終承認・働きかけのメール", "すべて", "部署へ提示・条件の提示・合意の記録"],
    ], { x: 0.45, y: 1.2, w: 12.45, colW: [1.9, 1.3, 4.3, 3.15, 1.8], fs: 12, hfs: 12 });
    box(s, 0.45, 4.6, 12.45, 2.2, HEX.lt2);
    T(s, "画面を増やさないための決めごと", { x: 0.65, y: 4.7, w: 6, h: 0.35, fontSize: 13, bold: true, color: C.accent1 });
    T(s, [
      { text: "役割で最初の画面を決める (メニューの画面を作らない)", options: { bullet: true, breakLine: true } },
      { text: "申請前・申請後、募集・候補、一覧・詳細は 1 つの画面の中で切り替える", options: { bullet: true, breakLine: true } },
      { text: "公開項目・規程パターン・受入担当の設定は画面を作らず、リストで直接直す (働き方支援担当)", options: { bullet: true, breakLine: true } },
      { text: "マッチングは点数を計算せず、規程パターンで絞って働き方支援担当が選ぶ", options: { bullet: true } },
    ], { x: 0.65, y: 5.05, w: 12.05, h: 1.7, fontSize: 12.5, paraSpaceAfter: 3 });
  }
  {
    const s = content("フローの一覧 (10 本)", "詳しい内容");
    table(s, [
      ["フロー", "きっかけ", "すること"],
      ["社員情報の取り込み", "取り込み用フォルダに Excel を置いたとき (または毎週)", "社員番号で探して更新・追加 → 結果を働き方支援へ"],
      ["申請の受付", "画面 A「申請する」", "社員情報で照合 → 氏名・所属を足して申請に入れる → 本人の行に閲覧 → メール"],
      ["募集の登録", "画面 B「登録する」", "呼んだ人の部署で募集を作る → 自部署に閲覧 → メール"],
      ["部署へ提示", "画面 C「部署へ提示」", "写しと調整台帳を作る → 提示先の部署に閲覧 → メール"],
      ["部署の回答", "画面 B「承認」「否認」", "部署と状態を確かめて回答を書く → 働き方支援へメール"],
      ["条件の提示", "画面 C「条件を提示」", "新しい版を作る → 本人の行に閲覧 → 本人へメール"],
      ["合意の記録", "画面 A「合意」「否認」/ 画面 C「最終承認」", "本人か働き方支援かを確かめて合意履歴に書く → 成約・条件見直し"],
      ["契約書の作成", "成約になったとき", "ひな形に差し込み → PDF → 本人に閲覧 → 本人へメール"],
      ["公開項目の再反映", "公開項目設定を変えたとき", "進行中の写しを削除して作り直す"],
      ["滞留の通知", "毎朝 8:00", "止まっている調整・未提示の申請を 1 通にまとめて働き方支援へ"],
    ], { x: 0.45, y: 1.2, w: 12.45, colW: [2.3, 4.0, 6.15], fs: 11.5, hfs: 12 });
    T(s, "Power Apps から呼ぶフローは、呼んだ人を Office 365 Users で確かめ、SharePoint にはフロー用アカウントで書く (アプリはリストを読むだけ)", { x: 0.45, y: 6.4, w: 12.45, h: 0.5, fontSize: 12, color: C.text1 });
  }
  {
    const s = content("働き方支援担当の手作業: 年 80 件で約 37 時間 (目安)", "詳しい内容");
    const tasks = [["マッチング (画面 C で選ぶ)", 13.3], ["状況の確認 (毎朝の一覧と画面 C)", 8.7], ["働きかけ (メール)", 6.7], ["社員情報の取り込み", 3.0], ["条件の提示 (画面 C)", 2.4], ["部署へ提示 (画面 C)", 1.3], ["照合エラーの確認", 1.3]];
    s.addChart(pres.charts.BAR, [{ name: "時間 / 年", labels: tasks.map((t) => t[0]), values: tasks.map((t) => t[1]) }], {
      x: 0.45, y: 1.2, w: 7.6, h: 5.5, barDir: "bar", chartColors: [HEX.accent2], showValue: true, dataLabelPosition: "outEnd", dataLabelFontSize: 11, dataLabelFontFace: "+mn-lt",
      catAxisLabelFontSize: 11, catAxisLabelFontFace: "+mn-lt", valAxisLabelFontSize: 10, valAxisLabelFontFace: "+mn-lt", catAxisLabelColor: "4A5A60", valAxisLabelColor: MUTED,
      valGridLine: { color: "D9E2E4", size: 0.5 }, catGridLine: { style: "none" }, showLegend: false, catAxisOrientation: "maxMin",
      showTitle: true, title: "手作業の時間 / 年 (1 回の分数は仮の値)", titleFontSize: 12, titleFontFace: "+mn-lt", titleColor: "1F2A30",
    });
    box(s, 8.35, 1.2, 4.55, 1.6, HEX.lt2);
    T(s, "約 37 時間 / 年", { x: 8.55, y: 1.3, w: 4.2, h: 0.8, fontSize: 32, bold: true, color: C.accent2 });
    T(s, "Forms 版は約 54 時間。差は、マッチングと状況の確認を画面でできること・契約書を手渡ししないこと", { x: 8.55, y: 2.05, w: 4.2, h: 0.7, fontSize: 10, color: MUTED });
    box(s, 8.35, 3.0, 4.55, 3.7, "FFFFFF", { line: "C9D6D9" });
    T(s, "置いた分数 (仮)", { x: 8.55, y: 3.1, w: 4.2, h: 0.35, fontSize: 13, bold: true, color: C.accent1 });
    T(s, [
      { text: "マッチング 10 分 / 件・状況の確認 10 分 / 週", options: { bullet: true, breakLine: true } },
      { text: "働きかけ 10 分 / 回・条件の提示 3 分 / 回", options: { bullet: true, breakLine: true } },
      { text: "部署へ提示 1 分 / 回・社員情報の取り込み 15 分 / 月", options: { bullet: true, breakLine: true } },
      { text: "実際の分数で置き換える", options: { bullet: true } },
    ], { x: 8.55, y: 3.5, w: 4.2, h: 3.1, fontSize: 12, paraSpaceAfter: 6 });
  }
  {
    const s = content("Power Apps 版で気をつけること", "詳しい内容");
    table(s, [
      ["事柄", "どうなるか", "この構成での扱い"],
      ["画面で隠すのは権限ではない", "Visible で隠しても、リストを直接開けば読める", "見せたくないものは写しや行の権限で分ける (図解 6)"],
      ["アプリの共有とリストの権限", "アプリを共有しても、リストの権限が無いと中身は出ない", "アプリは全社員に共有し、中身は SharePoint の権限で絞る"],
      ["一度に扱える件数 (委任)", "委任されない式は先頭の 500 件 (最大 2,000 件) だけで計算する", "一覧は委任できる式だけで作る (状態・部署・メールで絞る)"],
      ["画面を直すには", "Power Apps Studio で直して発行する", "変わりやすい選択肢・文言はリストに出し、リストで直せるようにする"],
      ["前の版に戻す", "アプリの版の履歴から戻せる (6 か月以内・所有者・戻した後に発行)", "大きな変更の前に版の名前を控える"],
      ["ライセンス", "E1 の Power Apps for Office 365 で使える (標準コネクタだけ)", "プレミアムのコネクタは使わない"],
      ["Word の差し込み・電子署名・Teams", "Word の差し込みはプレミアム、電子署名は別契約、Teams は今は使わない", "HTML → PDF・押印は今の手段・通知はメール"],
    ], { x: 0.45, y: 1.2, w: 12.45, colW: [2.8, 4.6, 5.05], fs: 12, hfs: 12 });
  }
  {
    const s = content("決めてほしいこと・検証で確かめること", "詳しい内容");
    box(s, 0.45, 1.25, 6.1, 5.55, HEX.lt2);
    T(s, "決めてほしいこと", { x: 0.7, y: 1.4, w: 5.6, h: 0.4, fontSize: 15, bold: true, color: C.accent1 });
    T(s, [
      { text: "Forms 版と Power Apps 版のどちらで見積を取るか (別紙「Power Apps と Forms の違い」)", options: { bullet: true, breakLine: true } },
      { text: "希望者・部署にアプリで状況を見せるか (Power Apps 版の一番の違い)", options: { bullet: true, breakLine: true } },
      { text: "部署に出す項目の初期値と、機微を出すときの決まり", options: { bullet: true, breakLine: true } },
      { text: "社員情報の列・頻度・対象", options: { bullet: true, breakLine: true } },
      { text: "受入担当 (部署ごとの正・副) の登録と、異動のときの更新", options: { bullet: true } },
    ], { x: 0.7, y: 1.9, w: 5.65, h: 4.8, fontSize: 13, paraSpaceAfter: 8 });
    box(s, 6.8, 1.25, 6.1, 5.55, "FBE9E0");
    T(s, "検証用の環境で先に確かめること", { x: 7.05, y: 1.4, w: 5.6, h: 0.4, fontSize: 15, bold: true, color: C.accent2 });
    T(s, [
      { text: "フローで呼んだ人を確かめ、違う役割の人が断られること", options: { bullet: true, breakLine: true } },
      { text: "本人・部署が画面で、自分の行・自部署の行だけを読めること", options: { bullet: true, breakLine: true } },
      { text: "版の表示を外した権限で、部署が写しを読めること", options: { bullet: true, breakLine: true } },
      { text: "社員情報の取り込みの件数と所要時間 (上限 6,000 / 日の内側か)", options: { bullet: true, breakLine: true } },
      { text: "契約書の体裁が PDF でどこまで保たれるか", options: { bullet: true } },
    ], { x: 7.05, y: 1.9, w: 5.65, h: 4.8, fontSize: 13, paraSpaceAfter: 8 });
  }

  await pres.writeFile({ fileName: OUT });
  await applyTheme(OUT, THEME);
  console.log("written", OUT);
})().catch((e) => { console.error(e); process.exit(1); });
