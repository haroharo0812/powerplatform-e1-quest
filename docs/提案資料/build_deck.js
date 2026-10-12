// 再雇用支援ポータル 構成案のご説明 (働き方支援担当との合意用)
const pptxgen = require("pptxgenjs");
const path = require("path");
const { applyTheme } = require(process.env.SKILL_DIR + "/scripts/apply_theme.js");

const OUT = process.argv[2] || "deck.pptx";

const THEME = {
  name: "Rehire Teal",
  headFontFace: "Meiryo",
  bodyFontFace: "Meiryo",
  colors: {
    dk1: "1F2A30", lt1: "FFFFFF", dk2: "0F4C5C", lt2: "EEF4F5",
    accent1: "0F4C5C", accent2: "E36414", accent3: "3E8E85", accent4: "6E4E9E", accent5: "B88A10", accent6: "B3261E",
    hlink: "0F6CBD", folHlink: "6E4E9E",
  },
};
const HEX = THEME.colors;

const pres = new pptxgen();
pres.layout = "LAYOUT_WIDE"; // 13.33 x 7.5
pres.title = "再雇用支援ポータル 構成案のご説明";
pres.subject = "推奨・標準・ミニマムの 3 案で何を作ってもらうか";
pres.theme = { headFontFace: THEME.headFontFace, bodyFontFace: THEME.bodyFontFace };
const C = pres.SchemeColor;

// 役割と案の色
const ROLE = { hr: C.accent2, dept: C.accent3, app: C.accent4 };
const PLAN = { full: C.accent1, std: C.accent3, min: C.accent5 };
const W = 13.333;

/*------------------------------------------------------------ レイアウト */
pres.defineSlideMaster({
  title: "TITLE",
  background: { color: C.accent1 },
  objects: [
    { placeholder: { options: { name: "title", type: "title", x: 0.8, y: 2.2, w: 11.7, h: 1.4, fontSize: 40, bold: true, color: C.background1, valign: "bottom", align: "left", margin: 0 }, text: "" } },
    { placeholder: { options: { name: "body", type: "body", x: 0.8, y: 3.8, w: 11.7, h: 1.6, fontSize: 20, color: "CFE3E6", valign: "top", margin: 0 }, text: "" } },
  ],
});
pres.defineSlideMaster({
  title: "SECTION",
  background: { color: C.accent1 },
  objects: [
    { placeholder: { options: { name: "title", type: "title", x: 0.8, y: 2.6, w: 11.7, h: 1.1, fontSize: 36, bold: true, color: C.background1, valign: "bottom", align: "left", margin: 0 }, text: "" } },
    { placeholder: { options: { name: "body", type: "body", x: 0.8, y: 3.85, w: 11.7, h: 1.4, fontSize: 18, color: "CFE3E6", valign: "top", margin: 0 }, text: "" } },
  ],
  slideNumber: { x: 12.4, y: 7.0, w: 0.6, h: 0.3, fontSize: 10, color: "CFE3E6", align: "right" },
});
pres.defineSlideMaster({
  title: "CONTENT",
  background: { color: C.background1 },
  objects: [
    { placeholder: { options: { name: "title", type: "title", x: 0.55, y: 0.3, w: 12.2, h: 0.8, fontSize: 28, bold: true, color: C.accent1, valign: "middle", align: "left", margin: 0 }, text: "" } },
    { text: { text: "再雇用支援ポータル 構成案のご説明 (検討用)", options: { x: 0.55, y: 7.0, w: 8, h: 0.3, fontSize: 10, color: "6B7C83", margin: 0 } } },
  ],
  slideNumber: { x: 12.4, y: 7.0, w: 0.6, h: 0.3, fontSize: 10, color: "6B7C83", align: "right" },
});

/*------------------------------------------------------------ 部品 */
let seq = 0;
const nm = (s) => `${s}-${++seq}`;

function T(slide, text, o) {
  slide.addText(text, Object.assign({ isTextBox: true, margin: 0, fontSize: 14, color: C.text1, valign: "top", objectName: nm("text") }, o));
}

function box(slide, x, y, w, h, o = {}) {
  slide.addShape(o.round === false ? pres.shapes.RECTANGLE : pres.shapes.ROUNDED_RECTANGLE, Object.assign({
    x, y, w, h, rectRadius: o.round === false ? undefined : 0.08,
    fill: { color: o.fill || C.background2 }, line: o.line ? { color: o.line, width: o.lineW || 1 } : { type: "none" },
    objectName: nm("box"),
  }, o.extra || {}));
}

function chip(slide, x, y, text, color, o = {}) {
  const w = o.w || Math.max(0.9, text.length * 0.17 + 0.3);
  slide.addShape(pres.shapes.ROUNDED_RECTANGLE, { x, y, w, h: o.h || 0.34, rectRadius: 0.17, fill: { color }, line: { type: "none" }, objectName: nm("chip") });
  T(slide, text, { x, y, w, h: o.h || 0.34, fontSize: o.fs || 12, bold: true, color: C.background1, align: "center", valign: "middle" });
  return w;
}

function arrow(slide, x1, y1, x2, y2, color = C.text2, o = {}) {
  slide.addShape(pres.shapes.LINE, { x: Math.min(x1, x2), y: Math.min(y1, y2), w: Math.abs(x2 - x1) || 0.001, h: Math.abs(y2 - y1) || 0.001,
    flipH: x2 < x1, flipV: y2 < y1, line: { color, width: o.width || 2, endArrowType: "triangle", dashType: o.dash || "solid" }, objectName: nm("arrow") });
}

function circleNum(slide, x, y, n, color) {
  slide.addShape(pres.shapes.OVAL, { x, y, w: 0.42, h: 0.42, fill: { color }, line: { type: "none" }, objectName: nm("num") });
  T(slide, String(n), { x, y, w: 0.42, h: 0.42, fontSize: 14, bold: true, color: C.background1, align: "center", valign: "middle" });
}

// 画面の模型 (ウィンドウ)
function win(slide, x, y, w, h, title, color) {
  slide.addShape(pres.shapes.RECTANGLE, { x, y, w, h, fill: { color: C.background1 }, line: { color: "9FB3B8", width: 1 }, shadow: { type: "outer", color: "000000", opacity: 0.15, blur: 4, offset: 2, angle: 90 }, objectName: nm("win") });
  slide.addShape(pres.shapes.RECTANGLE, { x, y, w, h: 0.36, fill: { color }, line: { type: "none" }, objectName: nm("winbar") });
  T(slide, title, { x: x + 0.12, y, w: w - 0.24, h: 0.36, fontSize: 12, bold: true, color: C.background1, valign: "middle" });
}
function field(slide, x, y, w, label, value, o = {}) {
  T(slide, label, { x, y: y + 0.02, w: o.lw || 1.3, h: 0.3, fontSize: 11, color: "4A5A60" });
  const fx = x + (o.lw || 1.3);
  slide.addShape(pres.shapes.RECTANGLE, { x: fx, y, w: w - (o.lw || 1.3), h: 0.3, fill: { color: o.disabled ? "F1F3F4" : C.background1 }, line: { color: o.error ? HEX.accent6 : "9FB3B8", width: o.error ? 2 : 1 }, objectName: nm("field") });
  T(slide, value, { x: fx + 0.08, y, w: w - (o.lw || 1.3) - 0.16, h: 0.3, fontSize: 11, color: o.placeholder ? "8A9AA0" : C.text1, valign: "middle" });
}
function button(slide, x, y, w, text, color, o = {}) {
  slide.addShape(pres.shapes.ROUNDED_RECTANGLE, { x, y, w, h: 0.34, rectRadius: 0.05, fill: { color: o.disabled ? "C9D2D5" : color }, line: { type: "none" }, objectName: nm("btn") });
  T(slide, text, { x, y, w, h: 0.34, fontSize: 11, bold: true, color: o.disabled ? "7A878C" : C.background1, align: "center", valign: "middle" });
}
function note(slide, x, y, n, text, w = 3.6, color = C.accent2) {
  circleNum(slide, x, y, n, color);
  T(slide, text, { x: x + 0.55, y: y - 0.02, w: w - 0.55, h: 0.75, fontSize: 13 });
}

function table(slide, rows, o) {
  const head = rows[0].map((h, i) => ({ text: h, options: { bold: true, color: C.background1, fill: { color: (o.headFill && o.headFill[i]) || C.accent1 }, fontSize: o.hfs || 13, valign: "middle" } }));
  const body = rows.slice(1).map((r, ri) => r.map((cell, ci) => {
    const t = typeof cell === "string" ? { text: cell, options: {} } : cell;
    return { text: t.text, options: Object.assign({ fontSize: o.fs || 13, color: C.text1, fill: { color: ri % 2 ? C.background1 : C.background2 }, valign: "middle", bold: ci === 0 && o.boldFirst !== false }, t.options) };
  }));
  slide.addTable([head, ...body], { x: o.x, y: o.y, w: o.w, colW: o.colW, rowH: o.rowH, border: { type: "solid", pt: 0.75, color: "C9D6D9" }, margin: 0.06, objectName: nm("table") });
}

function content(title, section) {
  const s = pres.addSlide({ masterName: "CONTENT", sectionTitle: section });
  s.addText(title, { placeholder: "title" });
  return s;
}

/*============================================================ 1. 表紙 */
pres.addSection({ title: "はじめに" });
{
  const s = pres.addSlide({ masterName: "TITLE", sectionTitle: "はじめに" });
  s.addText("再雇用支援ポータル 構成案のご説明", { placeholder: "title" });
  s.addText("推奨・標準・ミニマムの 3 案で「何を作ってもらうか」\n働き方支援担当との合意用 (ベンダーの見積の前に) / 2026-10-12 検討用", { placeholder: "body" });
  s.addNotes("この資料は、開発ベンダーに見積を頼む前に、働き方支援担当と「何を作ってもらうか」をそろえるためのものです。金額は入れていません。");
}

/*============================================================ 2. 決めたいこと */
{
  const s = content("この打合せで決めたい 3 つのこと", "はじめに");
  const items = [
    ["どの案で見積を取るか", "推奨・標準・ミニマムのどれか、またはミニマムから始めて段階的に足すか", PLAN.full],
    ["手作業をどこまで受け持つか", "ミニマムでは、マッチング・状況の確認・働きかけ・契約書が働き方支援担当の手作業 (年 80 件で約 72 時間の目安)", C.accent2],
    ["権限の守り方に同意するか", "どの案でも同じ守り方にする。画面で隠すのではなく SharePoint の権限で守る", C.accent6],
  ];
  items.forEach(([h, d, col], i) => {
    const x = 0.55 + i * 4.15;
    box(s, x, 1.45, 3.9, 3.2, { fill: C.background2 });
    circleNum(s, x + 0.3, 1.75, i + 1, col);
    T(s, h, { x: x + 0.3, y: 2.3, w: 3.3, h: 0.45, fontSize: 18, bold: true, color: C.accent1 });
    T(s, d, { x: x + 0.3, y: 2.9, w: 3.3, h: 1.65, fontSize: 14 });
  });
  box(s, 0.55, 4.95, 12.2, 1.75, { fill: C.background1, line: "C9D6D9" });
  T(s, "前提", { x: 0.85, y: 5.1, w: 2, h: 0.4, fontSize: 16, bold: true, color: C.accent1 });
  T(s, [
    { text: "Office 365 E1 のライセンスの範囲だけで作る (プレミアムは使わない)", options: { bullet: true, breakLine: true } },
    { text: "部品は Power Apps・Power Automate・SharePoint リストが中心 (補助に Outlook・Office 365 Users・承認・OneDrive・Forms)", options: { bullet: true, breakLine: true } },
    { text: "Teams は今は別のツールを使っているので構成から外す。開発は専門ベンダー、金額はベンダーの見積で決まる", options: { bullet: true } },
  ], { x: 0.85, y: 5.5, w: 11.6, h: 1.1, fontSize: 14, paraSpaceAfter: 4 });
}

/*============================================================ 3. 3 案ひと目で */
{
  const s = content("3 つの案をひと目で", "はじめに");
  const rows = [
    ["", "推奨 (フル)", "標準", "ミニマム"],
    ["アプリ", "1 本・13 画面 (全員)", "1 本・8 画面 (働き方支援だけ)", "なし"],
    ["申請・募集の入力", "アプリの画面", "Microsoft Forms", "Microsoft Forms"],
    ["部署の回答・本人の合意", "アプリ + 承認", "承認 (メール・承認センター)", "承認 (メール・承認センター)"],
    ["フロー", "9 本", "8 本", "5 本"],
    ["行ごとに権限を付けるリスト", "7", "1 (写しだけ)", "1 (写しだけ)"],
    ["契約書", "フローで PDF", "フローで PDF (本人へは印刷)", "Word の様式から手で作る"],
    ["マッチング・状況・働きかけ", "アプリ", "アプリ", "リストのビューと手作業"],
    ["手作業 (年 80 件・目安)", "約 10 時間", "約 11 時間", "約 72 時間"],
    ["権限の漏れ (模型の検査)", "0", "0", "0"],
  ];
  table(s, rows, { x: 0.55, y: 1.35, w: 12.2, colW: [3.2, 3.0, 3.0, 3.0], rowH: 0.5, fs: 14, hfs: 15, headFill: [HEX.dk2, HEX.accent1, HEX.accent3, HEX.accent5] });
  T(s, "権限の守り方は 3 案で同じ。違うのは「画面を作るか、Forms・メール・手作業で代えるか」", { x: 0.55, y: 6.5, w: 12.2, h: 0.4, fontSize: 15, bold: true, color: C.accent2 });
}

/*============================================================ 権限 */
pres.addSection({ title: "権限の担保" });
{
  const s = pres.addSlide({ masterName: "SECTION", sectionTitle: "権限の担保" });
  s.addText("権限をどうやって担保するか", { placeholder: "title" });
  s.addText("3 案で共通。人事の情報なので、画面で隠すのではなく SharePoint の権限で守る", { placeholder: "body" });
}
{
  const s = content("SharePoint には「列ごとの権限」が無い → 写しを作る", "権限の担保");
  // 左: 申請リスト
  box(s, 0.55, 1.4, 4.45, 4.2, { fill: C.background2 });
  T(s, "再雇用申請 (元のリスト)", { x: 0.8, y: 1.55, w: 4.2, h: 0.4, fontSize: 16, bold: true, color: C.accent1 });
  T(s, "本人と働き方支援担当だけが読める", { x: 0.8, y: 1.95, w: 4.2, h: 0.3, fontSize: 12, color: "4A5A60" });
  const cols = [["氏名", 0], ["職種", 0], ["勤務地", 0], ["日数", 0], ["スキル", 0], ["賃金", 1], ["健康", 1], ["家庭", 1], ["評価", 1]];
  cols.forEach(([c, sens], i) => {
    const x = 0.8 + (i % 3) * 1.4, y = 2.45 + Math.floor(i / 3) * 0.75;
    box(s, x, y, 1.3, 0.6, { fill: sens ? "F6D6D3" : "D3ECE9", round: false });
    T(s, c, { x, y, w: 1.3, h: 0.6, fontSize: 13, bold: true, align: "center", valign: "middle", color: sens ? C.accent6 : C.accent1 });
  });
  T(s, "赤 = 機微 (既定で部署に出さない)", { x: 0.8, y: 4.8, w: 4.2, h: 0.3, fontSize: 12, color: C.accent6 });
  // 矢印
  arrow(s, 5.15, 3.4, 7.25, 3.4, C.accent2, { width: 3 });
  T(s, "フローが公開してよい項目だけを写す", { x: 5.15, y: 2.45, w: 2.1, h: 0.85, fontSize: 13, bold: true, color: C.accent2, align: "center" });
  T(s, "どれを公開するかは働き方支援担当が「公開項目設定」で決める", { x: 5.15, y: 3.6, w: 2.1, h: 1.0, fontSize: 12, color: "4A5A60", align: "center" });
  // 右: 写し
  box(s, 7.35, 1.4, 5.4, 4.2, { fill: "E4F1EF" });
  T(s, "部署向け申請情報 (写し)", { x: 7.6, y: 1.55, w: 5, h: 0.4, fontSize: 16, bold: true, color: C.accent3 });
  T(s, "提示した部署のグループだけが、その行だけ読める", { x: 7.6, y: 1.95, w: 5, h: 0.3, fontSize: 12, color: "4A5A60" });
  ["氏名", "職種", "勤務地", "日数", "スキル"].forEach((c, i) => {
    const x = 7.6 + (i % 3) * 1.6, y = 2.45 + Math.floor(i / 3) * 0.75;
    box(s, x, y, 1.5, 0.6, { fill: "D3ECE9", round: false });
    T(s, c, { x, y, w: 1.5, h: 0.6, fontSize: 13, bold: true, align: "center", valign: "middle", color: C.accent1 });
  });
  T(s, "賃金・健康・家庭・評価の列は写しに「無い」ので、リストを直接開いても見えない", { x: 7.6, y: 4.05, w: 4.9, h: 0.8, fontSize: 13, bold: true, color: C.accent3 });
  // 下
  box(s, 0.55, 5.85, 12.2, 0.95, { fill: C.background1, line: "C9D6D9" });
  T(s, [
    { text: "写しは版の履歴をオフ: ", options: { bold: true, color: C.accent2 } },
    { text: "閲覧の権限には「版の表示」が入るため、非公開にした値が過去の版に残らないようにする。非公開にしたときは写しを削除して作り直す (フロー「公開項目の再反映」)。" },
  ], { x: 0.8, y: 5.95, w: 11.8, h: 0.8, fontSize: 14, valign: "middle" });
}
{
  const s = content("誰がどのリストを読めるか", "権限の担保");
  const g = { color: C.accent3, bold: true }, r = { color: "8A9AA0" };
  const cell = (t) => ({ text: t, options: t === "-" ? r : g });
  const rows = [
    ["リスト", "希望者 (推奨)", "受入部署 (推奨)", "希望者 (標準・ミニマム)", "受入部署 (標準・ミニマム)", "働き方支援 (全案)"],
    ["再雇用申請", cell("本人の行"), cell("-"), cell("-"), cell("-"), cell("閲覧")],
    ["社員照合", cell("-"), cell("-"), cell("-"), cell("-"), cell("閲覧")],
    ["部署募集", cell("-"), cell("自部署の行"), cell("-"), cell("-"), cell("閲覧")],
    ["部署向け申請情報 (写し)", cell("-"), cell("自部署の行"), cell("-"), cell("自部署の行"), cell("閲覧")],
    ["調整台帳", cell("-"), cell("自部署の行"), cell("-"), cell("-"), cell("閲覧")],
    ["雇用条件・合意履歴", cell("本人の行"), cell("-"), cell("-"), cell("-"), cell("閲覧")],
    ["契約書", cell("本人の行"), cell("-"), cell("-"), cell("-"), cell("閲覧")],
    ["公開項目設定", cell("-"), cell("-"), cell("-"), cell("-"), cell("投稿")],
    ["監査ログ・連絡履歴", cell("-"), cell("-"), cell("-"), cell("-"), cell("閲覧")],
    ["規程パターン・部署マスタ・再雇用役割", cell("閲覧"), cell("閲覧"), cell("閲覧"), cell("閲覧"), cell("閲覧")],
  ];
  table(s, rows, { x: 0.55, y: 1.3, w: 12.2, colW: [3.4, 1.65, 1.75, 1.85, 1.95, 1.6], rowH: 0.42, fs: 13, hfs: 12,
    headFill: [HEX.dk2, HEX.accent4, HEX.accent3, HEX.accent4, HEX.accent3, HEX.accent2] });
  T(s, "標準・ミニマムの希望者はリストを読まない (自分の申請は Forms の回答の控え、条件は承認の依頼のメールで見る)。どの役割もリストへ直接は書けない (書くのはフロー)", { x: 0.55, y: 6.3, w: 12.2, h: 0.6, fontSize: 13, color: C.text1 });
}
{
  const s = content("書き込みはすべてフロー経由 — 呼んだ人の役割を確かめてから書く", "権限の担保");
  const lanes = [["希望者", ROLE.app, "アプリ / Forms"], ["受入部署", ROLE.dept, "アプリ / Forms / 承認"], ["働き方支援", ROLE.hr, "アプリ / リストの自動化"]];
  lanes.forEach(([n, col, via], i) => {
    const y = 1.55 + i * 1.25;
    chip(s, 0.55, y + 0.15, n, col, { w: 1.6, h: 0.45, fs: 14 });
    T(s, via, { x: 2.3, y: y + 0.18, w: 2.2, h: 0.4, fontSize: 13, color: "4A5A60" });
    arrow(s, 4.35, y + 0.38, 5.15, 2.85, C.text2);
  });
  box(s, 5.25, 1.45, 3.7, 3.4, { fill: C.background2, line: C.accent1, lineW: 1.5 });
  T(s, "フロー (Power Automate)", { x: 5.45, y: 1.6, w: 3.3, h: 0.4, fontSize: 16, bold: true, color: C.accent1 });
  [["①", "誰が呼んだか確かめる (Office 365 Users・Get my profile)"], ["②", "役割と対象を確かめる (再雇用役割リスト・提示先の部署・本人か)"], ["③", "合えば書いて行に権限を付ける。違えば理由を返して断る"]].forEach(([n, t], i) =>
    T(s, [{ text: n + " ", options: { bold: true, color: C.accent2 } }, { text: t }], { x: 5.45, y: 2.1 + i * 0.85, w: 3.35, h: 0.8, fontSize: 13 }));
  arrow(s, 8.95, 3.15, 9.85, 3.15, C.accent1, { width: 3 });
  box(s, 9.95, 2.3, 2.8, 1.7, { fill: "E4F1EF" });
  T(s, "SharePoint リスト", { x: 10.1, y: 2.45, w: 2.5, h: 0.4, fontSize: 15, bold: true, color: C.accent3 });
  T(s, "書けるのはフロー用アカウントだけ。利用者は読み取りだけ", { x: 10.1, y: 2.9, w: 2.5, h: 1.0, fontSize: 13 });
  box(s, 0.55, 5.15, 12.2, 1.6, { fill: "FBE9E0" });
  T(s, "フローが断る例", { x: 0.8, y: 5.25, w: 4, h: 0.4, fontSize: 15, bold: true, color: C.accent2 });
  T(s, [
    { text: "働き方支援担当が、部署の代わりに候補へ回答しようとした", options: { bullet: true, breakLine: true } },
    { text: "他部署の担当者が、自部署でない候補に回答しようとした・他部署の名前で募集を作ろうとした", options: { bullet: true, breakLine: true } },
    { text: "本人以外が雇用条件に合意しようとした・否認の理由が空", options: { bullet: true } },
  ], { x: 0.8, y: 5.65, w: 11.7, h: 1.05, fontSize: 13, paraSpaceAfter: 2 });
}
{
  const s = content("「画面で隠す」では守れない — 模型で数えた漏れ", "権限の担保");
  const stats = [["56,883", "隠すだけ", "リストは全社員が読める。アプリの Visible で隠す", C.accent6],
    ["16,275", "作成者のみ読み取り", "部署に全件を読ませる必要があり、機微まで読める", C.accent6],
    ["33", "写し (版の履歴あり)", "非公開にした項目が過去の版に残る", C.accent2],
    ["0", "推奨・標準・ミニマム", "写し + 行の権限 + 版なし + 書き込みはフロー", C.accent3]];
  stats.forEach(([n, h, d, col], i) => {
    const x = 0.55 + i * 3.08;
    box(s, x, 1.5, 2.9, 3.7, { fill: C.background2 });
    T(s, n, { x: x + 0.2, y: 1.75, w: 2.5, h: 1.1, fontSize: 48, bold: true, color: col, align: "left" });
    T(s, h, { x: x + 0.2, y: 2.95, w: 2.5, h: 0.5, fontSize: 16, bold: true, color: C.accent1 });
    T(s, d, { x: x + 0.2, y: 3.5, w: 2.5, h: 1.5, fontSize: 13 });
  });
  T(s, "数え方: 利用者 57 人 × 全リスト × 全行 × 全項目について「本来読めないのに、リストを直接開くと読めてしまう組」を数えた。題材の申請 48 件の模型による値で、実際のテナントで測ったものではない", { x: 0.55, y: 5.5, w: 12.2, h: 0.9, fontSize: 13, color: "4A5A60" });
}
{
  const s = content("部署の情報はどこから取るか", "権限の担保");
  const rows = [
    ["知りたいこと", "取り方 (正本)", "誰が保守するか", "決めてほしいこと"],
    ["希望者の氏名・所属・職種・定年到達日", "社員照合リスト (人事システムの CSV を取り込む)。申請時にフローが社員番号とメールで照合して自動で入れる。本人には入れさせない", "働き方支援担当 (取り込み)", "取り込みの頻度 (月 1 回・異動の都度など) と担当"],
    ["受入部署の担当者 (誰がどの部署か)", "再雇用役割リスト。フローは呼んだ人のメールでここを引き、部署を決める (画面で部署を選ばせない)", "働き方支援担当", "部署ごとの担当者 (正・副)"],
    ["部署に写しを読ませる範囲", "SharePoint グループ「再雇用_受入_〇〇部」。写しの行にこのグループの閲覧を付ける", "働き方支援担当 (メンバー)", "異動のときに更新する手順"],
    ["部署の一覧", "部署マスタリスト (参照列の参照先)", "働き方支援担当", "組織変更のときの扱い"],
    ["(代わりの手段)", "Entra ID の部署 (Office 365 Users の department) でも取れる。ただしディレクトリが正しく保守されている場合だけ", "情報システム部門", "部署の属性が正しく保守されているか"],
  ];
  table(s, rows, { x: 0.55, y: 1.3, w: 12.2, colW: [2.7, 5.0, 2.1, 2.4], rowH: [0.45, 0.95, 0.85, 0.75, 0.5, 0.85], fs: 13, hfs: 14 });
}

/*============================================================ 推奨 */
pres.addSection({ title: "推奨 (フル)" });
{
  const s = pres.addSlide({ masterName: "SECTION", sectionTitle: "推奨 (フル)" });
  s.addText("推奨 (フル): 全員がアプリを使う", { placeholder: "title" });
  s.addText("アプリ 1 本 (13 画面)・フロー 9 本・リスト 13 本・ライブラリ 2 個。手作業は判断と確認だけ", { placeholder: "body" });
}
{
  const s = content("推奨: 誰がどの画面を使うか", "推奨 (フル)");
  const lanes = [
    ["希望者", ROLE.app, ["再雇用の申請", "自分の申請と条件", "ホーム (対応待ち)"]],
    ["受入部署", ROLE.dept, ["募集の登録", "提示された候補と回答", "ホーム (対応待ち)"]],
    ["働き方支援", ROLE.hr, ["進捗ボード", "申請の一覧と詳細", "マッチング", "公開項目の設定", "雇用条件と合意", "働きかけ", "経過の記録", "規程パターン・役割の管理"]],
  ];
  lanes.forEach(([n, col, scr], i) => {
    const y = 1.4 + i * 1.25;
    box(s, 0.55, y, 8.0, 1.05, { fill: C.background2 });
    chip(s, 0.75, y + 0.33, n, col, { w: 1.5, h: 0.4, fs: 13 });
    const cw = scr.length <= 3 ? 2.0 : 1.53;
    scr.forEach((t, k) => {
      const col2 = k % 4, row = Math.floor(k / 4);
      T(s, t, { x: 2.45 + col2 * cw, y: y + 0.12 + row * 0.45, w: cw - 0.05, h: 0.4, fontSize: 11, color: C.text1, valign: "middle" });
    });
  });
  box(s, 8.85, 1.4, 3.9, 3.55, { fill: "E4F1EF" });
  T(s, "裏側", { x: 9.05, y: 1.5, w: 3.5, h: 0.4, fontSize: 16, bold: true, color: C.accent3 });
  T(s, [
    { text: "保存はすべてフロー (9 本)", options: { bullet: true, breakLine: true } },
    { text: "リスト 13 本 + ライブラリ 2 個", options: { bullet: true, breakLine: true } },
    { text: "行ごとの権限は 7 つのリストで付ける", options: { bullet: true, breakLine: true } },
    { text: "通知は共有メールボックスからのメール", options: { bullet: true } },
  ], { x: 9.05, y: 1.95, w: 3.55, h: 2.9, fontSize: 14, paraSpaceAfter: 6 });
  box(s, 0.55, 5.3, 12.2, 1.4, { fill: C.background1, line: "C9D6D9" });
  T(s, "ホームの「あなたの対応待ち」で、各人が次にやることが分かる (部署: 候補への回答 / 希望者: 条件の確認 / 働き方支援: 条件の提示・最終承認・契約書の発行)。最初の画面は役割で変わる", { x: 0.8, y: 5.45, w: 11.7, h: 1.1, fontSize: 14 });
}
// 画面例: 希望者
{
  const s = content("推奨の画面例 1: 希望者 — 申請と自分の状況", "推奨 (フル)");
  win(s, 0.55, 1.3, 4.6, 4.7, "再雇用の申請", HEX.accent4);
  field(s, 0.75, 1.85, 4.2, "規程パターン *", "C: 短日勤務 (週 3〜4 日)  ▼");
  field(s, 0.75, 2.3, 4.2, "社員番号 *", "10013", { error: true });
  T(s, "6 桁の数字で入れてください", { x: 2.05, y: 2.62, w: 2.9, h: 0.25, fontSize: 10, color: C.accent6 });
  field(s, 0.75, 2.95, 4.2, "週の日数", "● 3 日   ○ 4 日");
  field(s, 0.75, 3.4, 4.2, "希望職種", "事務  ▼");
  field(s, 0.75, 3.85, 4.2, "希望勤務地", "本社  ▼");
  field(s, 0.75, 4.3, 4.2, "スキル・経験", "Excel、顧客対応");
  T(s, "☑ 内容は働き方支援担当と、提示した部署 (公開項目だけ) が見ます", { x: 0.75, y: 4.8, w: 4.2, h: 0.5, fontSize: 11 });
  button(s, 0.75, 5.4, 1.6, "申請する", HEX.accent4, { disabled: true });
  T(s, "社員番号がそろうまで押せない", { x: 2.5, y: 5.43, w: 2.5, h: 0.3, fontSize: 10, color: "6B7C83" });

  win(s, 5.4, 1.3, 3.6, 4.7, "自分の申請と条件", HEX.accent4);
  T(s, "申請 #37  調整中", { x: 5.6, y: 1.8, w: 3.2, h: 0.3, fontSize: 12, bold: true });
  ["申請を受け付けました 9/2", "部署へ提示しました 9/10", "部署が承認しました 9/14", "雇用条件 (第 2 版) の確認待ち"].forEach((t, i) => {
    s.addShape(pres.shapes.OVAL, { x: 5.65, y: 2.25 + i * 0.45, w: 0.16, h: 0.16, fill: { color: i < 3 ? HEX.accent3 : HEX.accent2 }, line: { type: "none" }, objectName: nm("dot") });
    T(s, t, { x: 5.9, y: 2.17 + i * 0.45, w: 3, h: 0.3, fontSize: 11 });
  });
  box(s, 5.6, 4.15, 3.2, 1.05, { fill: C.background2, round: false });
  T(s, "第 2 版: 週 4 日・7.5 時間・月額 228,000 円・12 か月", { x: 5.7, y: 4.2, w: 3.0, h: 0.55, fontSize: 11 });
  button(s, 5.7, 4.75, 1.4, "合意する", HEX.accent3);
  button(s, 7.25, 4.75, 1.4, "否認する", HEX.accent6);
  T(s, "契約書 (PDF) は発行後にここから開く", { x: 5.6, y: 5.4, w: 3.3, h: 0.3, fontSize: 10, color: "6B7C83" });

  note(s, 9.3, 1.4, 1, "規程パターンは選択式。廃止されたパターンは出さない", 3.5, C.accent4);
  note(s, 9.3, 2.35, 2, "社員番号は必須・6 桁。本人の番号かはフローが社員照合で確かめる", 3.5, C.accent4);
  note(s, 9.3, 3.3, 3, "週の日数は、選んだパターンの範囲しか選べない", 3.5, C.accent4);
  note(s, 9.3, 4.25, 4, "見えるのは自分の申請・条件・契約書だけ (SharePoint の行の権限)", 3.5, C.accent4);
  note(s, 9.3, 5.2, 5, "氏名・所属は本人に入れさせず、社員照合からフローが入れる", 3.5, C.accent4);
}
// 画面例: 部署
{
  const s = content("推奨の画面例 2: 受入部署 — 募集の登録と候補への回答", "推奨 (フル)");
  win(s, 0.55, 1.3, 4.3, 4.6, "募集の登録 (製造部)", HEX.accent3);
  field(s, 0.75, 1.85, 3.9, "職種", "設備保全  ▼");
  field(s, 0.75, 2.3, 3.9, "業務内容", "設備の点検・修理");
  field(s, 0.75, 2.75, 3.9, "勤務地", "工場  ▼");
  T(s, "受入れ可能な規程パターン", { x: 0.75, y: 3.2, w: 3.9, h: 0.3, fontSize: 11, color: "4A5A60" });
  ["A", "B", "C", "D", "E"].forEach((c, i) => {
    const on = c === "A" || c === "D";
    s.addShape(pres.shapes.ROUNDED_RECTANGLE, { x: 0.75 + i * 0.6, y: 3.5, w: 0.5, h: 0.32, rectRadius: 0.05, fill: { color: on ? HEX.accent3 : "E1E7E9" }, line: { type: "none" }, objectName: nm("pat") });
    T(s, c, { x: 0.75 + i * 0.6, y: 3.5, w: 0.5, h: 0.32, fontSize: 12, bold: true, align: "center", valign: "middle", color: on ? C.background1 : "6B7C83" });
  });
  field(s, 0.75, 4.0, 3.9, "週の日数", "2 〜 5 日");
  field(s, 0.75, 4.45, 3.9, "必要なスキル", "保全、電気");
  button(s, 0.75, 5.2, 1.6, "登録する", HEX.accent3);

  win(s, 5.05, 1.3, 4.0, 4.6, "提示された候補", HEX.accent3);
  box(s, 5.25, 1.85, 3.6, 1.55, { fill: C.background2, round: false });
  T(s, "候補者 #12 (氏名を伏せる設定のとき)", { x: 5.35, y: 1.9, w: 3.4, h: 0.3, fontSize: 11, bold: true });
  T(s, "職種: 設備保全 / 勤務地: 工場\n週 3 日 / 規程パターン: D\nスキル: 保全、安全衛生", { x: 5.35, y: 2.22, w: 3.4, h: 1.1, fontSize: 11 });
  T(s, "コメント (否認は必須)", { x: 5.25, y: 3.55, w: 3.6, h: 0.3, fontSize: 11, color: "4A5A60" });
  s.addShape(pres.shapes.RECTANGLE, { x: 5.25, y: 3.85, w: 3.6, h: 0.6, fill: { color: C.background1 }, line: { color: "9FB3B8", width: 1 }, objectName: nm("memo") });
  button(s, 5.25, 4.7, 1.7, "承認", HEX.accent3);
  button(s, 7.15, 4.7, 1.7, "否認", HEX.accent6, { disabled: true });
  T(s, "理由が空なので否認は押せない", { x: 5.25, y: 5.15, w: 3.6, h: 0.3, fontSize: 10, color: "6B7C83" });

  note(s, 9.35, 1.4, 1, "部署は画面で選ばせない。呼んだ人の部署 (再雇用役割) で決まる", 3.45, C.accent3);
  note(s, 9.35, 2.45, 2, "見えるのは「写し」の公開項目だけ。賃金・健康などは欄自体が無い", 3.45, C.accent3);
  note(s, 9.35, 3.5, 3, "見えるのは自部署に提示された候補だけ", 3.45, C.accent3);
  note(s, 9.35, 4.55, 4, "回答はフローが部署と状態を確かめて書く。二重の回答・他部署の回答は断る", 3.45, C.accent3);
}
// 画面例: 働き方支援
{
  const s = content("推奨の画面例 3: 働き方支援担当 — 進捗ボードとマッチング", "推奨 (フル)");
  win(s, 0.55, 1.3, 6.2, 4.6, "進捗ボード", HEX.accent2);
  const head = ["申請", "状況", "止まって", "次に動く人"];
  [0.75, 1.75, 3.65, 4.75].forEach((x, i) => T(s, head[i], { x, y: 1.8, w: 1.8, h: 0.3, fontSize: 11, bold: true, color: "4A5A60" }));
  [["#5 清水 正", "部署回答待ち", "9 日", "受入部署", HEX.accent5],
   ["#8 池田 幸子", "本人回答待ち", "6 日", "希望者", HEX.accent4],
   ["#7 森 恵子", "条件調整中", "2 日", "働き方支援", HEX.accent3],
   ["#9 橋本 典子", "最終確認待ち", "1 日", "働き方支援", HEX.accent1],
   ["#38 井上 隆", "未提示", "8 日", "働き方支援", HEX.accent2],
   ["#10 石川 博", "契約済", "-", "-", "8A9AA0"]].forEach((r, i) => {
    const y = 2.15 + i * 0.5;
    box(s, 0.7, y, 5.9, 0.44, { fill: i % 2 ? C.background1 : C.background2, round: false });
    T(s, r[0], { x: 0.8, y, w: 1.0, h: 0.44, fontSize: 11, valign: "middle" });
    chip(s, 1.75, y + 0.06, r[1], r[4], { w: 1.75, h: 0.32, fs: 10 });
    T(s, r[2], { x: 3.65, y, w: 1, h: 0.44, fontSize: 11, valign: "middle", bold: r[2] === "9 日" || r[2] === "8 日", color: r[2] === "9 日" || r[2] === "8 日" ? C.accent6 : C.text1 });
    T(s, r[3], { x: 4.75, y, w: 1.8, h: 0.44, fontSize: 11, valign: "middle" });
  });
  button(s, 0.75, 5.3, 2.2, "働きかけを送る", HEX.accent2);

  win(s, 7.0, 1.3, 5.75, 4.6, "マッチング (申請 #38 井上 隆・規程 D)", HEX.accent2);
  [["製造部 設備保全", 75, true], ["製造部 品質管理", 45, true], ["製造部 技能伝承", 45, true], ["総務部 設備保全", 25, true], ["経理部 経理", 0, false]].forEach(([t, sc, ok], i) => {
    const y = 1.85 + i * 0.55;
    T(s, t, { x: 7.2, y, w: 2.2, h: 0.4, fontSize: 11, valign: "middle", color: ok ? C.text1 : "8A9AA0" });
    if (ok) {
      box(s, 9.45, y + 0.12, 2.2, 0.18, { fill: "E1E7E9", round: false });
      box(s, 9.45, y + 0.12, 2.2 * sc / 100, 0.18, { fill: HEX.accent3, round: false });
      T(s, String(sc), { x: 11.75, y, w: 0.6, h: 0.4, fontSize: 11, bold: true, valign: "middle" });
    } else T(s, "× パターン D は対象外", { x: 9.45, y, w: 2.9, h: 0.4, fontSize: 11, color: C.accent6, valign: "middle" });
  });
  T(s, "点数: 職種 30・勤務地 25・日数 20・スキル 最大 25 (規程パターンが合わない募集は出さない)", { x: 7.2, y: 4.65, w: 5.4, h: 0.5, fontSize: 10, color: "6B7C83" });
  button(s, 7.2, 5.3, 2.4, "製造部へ提示する", HEX.accent2);
  T(s, "ほかに: 申請の一覧・公開項目の設定 (機微は理由が必須)・雇用条件と合意・働きかけ・経過の記録・規程パターンと役割の管理", { x: 0.55, y: 6.15, w: 12.2, h: 0.6, fontSize: 13, color: C.text1 });
}
// フロー表
function flowTable(s, rows, y = 1.3) {
  table(s, [["フロー", "きっかけ", "何をするか", "権限の扱い"], ...rows], { x: 0.55, y, w: 12.2, colW: [2.2, 2.6, 4.8, 2.6], fs: 12, hfs: 13 });
}
{
  const s = content("推奨のフロー 9 本が何をするか (1/2)", "推奨 (フル)");
  flowTable(s, [
    ["申請の受付", "希望者が申請画面の「申請する」", "社員番号を社員照合で本人と照合・重複と規程の範囲を確認 → 申請を作る (氏名・所属は照合から) → 本人と支援担当へメール", "行の継承を切り、本人と働き方支援に閲覧"],
    ["募集の登録", "部署が募集画面の「登録する」", "呼んだ人の部署 (再雇用役割) で募集を作る → 支援担当へメール", "自部署のグループと働き方支援に閲覧"],
    ["部署へ提示", "支援担当がマッチング画面の「提示する」", "公開項目だけの写しと調整台帳の行を作る → 部署の担当者へメール (公開項目は書かずリンクだけ)", "提示先の部署だけ閲覧 (写しは版なし)"],
    ["部署の回答", "部署が候補画面の「承認」「否認」", "部署と状態を確かめて回答を書く (否認は理由が必須) → 支援担当へメール", "書くのはフロー用アカウントだけ"],
    ["条件の提示と合意", "支援担当が雇用条件画面の「提示する」", "新しい版を作る → 本人に承認の依頼 (合意 / 否認) → 合意なら支援担当の最終承認 → すべて合意履歴へ", "雇用条件・合意履歴は本人と支援担当だけ"],
  ]);
}
{
  const s = content("推奨のフロー 9 本が何をするか (2/2)", "推奨 (フル)");
  flowTable(s, [
    ["契約書の作成", "調整台帳が「成約」になったとき (自動)", "HTML のひな形に 20 項目を差し込む → OneDrive で PDF に変換 (2MB まで) → 契約書ライブラリへ → 本人へメール", "本人と働き方支援だけ"],
    ["働きかけの送信", "支援担当が働きかけ画面の「送信」", "共有メールボックスから本人または部署の担当者へ送る → 連絡履歴に残す", "連絡履歴は働き方支援だけ"],
    ["滞留の通知", "毎朝 8:00 (自動)", "5 日以上止まっている調整と、7 日以上未提示の申請を、支援担当へ 1 通にまとめて送る (0 件なら送らない)", "-"],
    ["公開項目の再反映", "公開項目設定を変えたとき (自動)", "進行中の写しを削除して、公開してよい項目だけで作り直す (非公開にした値を残さない)", "写しの権限を付け直す"],
  ]);
  box(s, 0.55, 4.6, 12.2, 1.5, { fill: C.background2 });
  T(s, [
    { text: "どのフローも標準コネクタだけ ", options: { bold: true, color: C.accent3 } },
    { text: "(SharePoint・Office 365 Outlook・Office 365 Users・承認・OneDrive・Power Apps)。1 日の要求数の見込みは上限 6,000 の内側。機微を扱う手順は「セキュリティで保護された入力 / 出力」をオンにし、フローの所有者はフロー用アカウントと働き方支援担当だけにする" },
  ], { x: 0.8, y: 4.75, w: 11.7, h: 1.25, fontSize: 14 });
}

/*============================================================ 標準 */
pres.addSection({ title: "標準" });
{
  const s = pres.addSlide({ masterName: "SECTION", sectionTitle: "標準" });
  s.addText("標準: アプリは働き方支援担当だけ", { placeholder: "title" });
  s.addText("希望者の申請と部署の募集は Forms、部署の回答と本人の合意は承認のメール。働き方支援担当のアプリ 8 画面・フロー 8 本", { placeholder: "body" });
}
{
  const s = content("標準: 誰が何を使うか (推奨との違い)", "標準");
  const lanes = [
    ["希望者", ROLE.app, "Forms で申請 → 受付のメール。雇用条件は承認の依頼で見て合意 / 否認。契約書は印刷して受け取る"],
    ["受入部署", ROLE.dept, "Forms で募集を登録。提示は承認の依頼 (メール・承認センター) で届き、写しへのリンクで候補を見て承認 / 否認"],
    ["働き方支援", ROLE.hr, "アプリ 8 画面 (進捗ボード・申請の一覧・マッチング・公開項目・雇用条件・働きかけ・経過の記録・ホーム)"],
  ];
  lanes.forEach(([n, col, d], i) => {
    const y = 1.4 + i * 1.1;
    box(s, 0.55, y, 7.6, 0.95, { fill: C.background2 });
    chip(s, 0.75, y + 0.27, n, col, { w: 1.5, h: 0.4, fs: 13 });
    T(s, d, { x: 2.45, y: y + 0.1, w: 5.55, h: 0.8, fontSize: 13, valign: "middle" });
  });
  box(s, 8.4, 1.4, 4.35, 2.05, { fill: "E4F1EF" });
  T(s, "減るもの", { x: 8.6, y: 1.5, w: 4, h: 0.4, fontSize: 15, bold: true, color: C.accent3 });
  T(s, [
    { text: "希望者・部署の画面 5 つ (申請・自分の状況・募集・候補・ホーム)", options: { bullet: true, breakLine: true } },
    { text: "行ごとの権限が 7 → 1 リスト (写しだけ)", options: { bullet: true } },
  ], { x: 8.6, y: 1.9, w: 4, h: 1.5, fontSize: 13, paraSpaceAfter: 4 });
  box(s, 8.4, 3.65, 4.35, 1.85, { fill: "FBE9E0" });
  T(s, "増えるもの・変わるもの", { x: 8.6, y: 3.75, w: 4, h: 0.4, fontSize: 15, bold: true, color: C.accent2 });
  T(s, [
    { text: "Forms 2 つ (申請・募集) と、その回答の管理", options: { bullet: true, breakLine: true } },
    { text: "希望者・部署は状況をアプリで見られない (メールで知る)", options: { bullet: true } },
  ], { x: 8.6, y: 4.15, w: 4, h: 1.3, fontSize: 13, paraSpaceAfter: 4 });
  T(s, "権限の守り方は推奨と同じ (模型の漏れ 0)。手作業は年 約 11 時間の目安", { x: 0.55, y: 5.85, w: 12.2, h: 0.5, fontSize: 15, bold: true, color: C.accent1 });
}
{
  const s = content("標準・ミニマムの画面例: Forms と承認のメール", "標準");
  win(s, 0.55, 1.3, 4.0, 5.2, "Forms: 再雇用の申請", "2E7D32");
  [["社員番号 * (数値)", "100212"], ["規程パターン *", "○ A 嘱託 フルタイム  ● D シフト勤務"], ["希望職種 *", "設備保全"], ["希望勤務地 *", "工場"], ["希望勤務日数 *", "3"], ["スキル・経験", "保全、安全衛生"]].forEach(([q, a], i) => {
    T(s, q, { x: 0.75, y: 1.8 + i * 0.68, w: 3.6, h: 0.28, fontSize: 11, bold: true });
    T(s, a, { x: 0.75, y: 2.08 + i * 0.68, w: 3.6, h: 0.3, fontSize: 11, color: "4A5A60" });
  });
  button(s, 0.75, 5.95, 1.4, "送信", "2E7D32");
  T(s, "組織内だけ・名前を記録", { x: 2.3, y: 5.98, w: 2.2, h: 0.3, fontSize: 10, color: "6B7C83" });

  win(s, 4.75, 1.3, 4.0, 5.2, "承認の依頼 (受入部署へ)", HEX.accent3);
  T(s, "【再雇用支援】候補者の提示 (調整 #41)", { x: 4.95, y: 1.8, w: 3.6, h: 0.5, fontSize: 11, bold: true });
  T(s, "候補者 #38\n職種: 設備保全 / 勤務地: 工場\n週 3 日 / 規程パターン: D\nスキル: 保全、安全衛生\n\n写しを開く (リンク)", { x: 4.95, y: 2.35, w: 3.6, h: 2.1, fontSize: 11 });
  T(s, "コメント (否認のときは理由)", { x: 4.95, y: 4.5, w: 3.6, h: 0.3, fontSize: 10, color: "4A5A60" });
  s.addShape(pres.shapes.RECTANGLE, { x: 4.95, y: 4.8, w: 3.6, h: 0.5, fill: { color: C.background1 }, line: { color: "9FB3B8", width: 1 }, objectName: nm("memo") });
  button(s, 4.95, 5.6, 1.7, "承認", HEX.accent3);
  button(s, 6.85, 5.6, 1.7, "否認", HEX.accent6);

  win(s, 8.95, 1.3, 3.8, 5.2, "承認の依頼 (本人へ)", HEX.accent4);
  T(s, "【再雇用支援】雇用条件の確認のお願い", { x: 9.15, y: 1.8, w: 3.4, h: 0.5, fontSize: 11, bold: true });
  T(s, "第 2 版\n週 3 日・7.5 時間\n月額 216,000 円 (時給の換算)\n契約 6 か月 (2027/2/2〜)\n業務: 設備の点検・修理\n勤務地: 工場", { x: 9.15, y: 2.35, w: 3.4, h: 2.2, fontSize: 11 });
  button(s, 9.15, 5.6, 1.6, "合意", HEX.accent3);
  button(s, 10.95, 5.6, 1.6, "否認", HEX.accent6);
  T(s, "承認の詳細はメールにも載る → 部署向けには公開項目だけ、本人向けには本人の条件だけを入れる", { x: 0.55, y: 6.6, w: 12.2, h: 0.35, fontSize: 12, color: C.accent2, bold: true });
}
{
  const s = content("標準のフロー 8 本", "標準");
  flowTable(s, [
    ["申請の受付 (Forms)", "Forms に回答が届いたとき", "回答者のメールと社員番号を社員照合で照合 → 申請を作る (合わなければ「照合エラー」で支援担当へ)", "申請リストはリスト単位で働き方支援だけ"],
    ["募集の登録 (Forms)", "Forms に回答が届いたとき", "回答者の部署 (再雇用役割) で募集を作る → 支援担当へメール", "募集リストは働き方支援だけ"],
    ["部署へ提示と回答", "支援担当が申請の行を選んで実行", "写しを作って部署に権限 → 部署の担当者に承認の依頼 → 答えを調整台帳へ", "写しだけ提示先の部署に閲覧"],
    ["条件の合意", "支援担当が調整台帳の行を選んで実行", "新しい版 → 本人に承認の依頼 → 支援担当の最終承認 → 合意履歴", "条件・履歴は働き方支援だけ"],
    ["契約書の作成", "成約になったとき (自動)", "HTML → PDF → 契約書ライブラリ (本人へは印刷して渡す)", "働き方支援だけ"],
    ["働きかけ・滞留の通知・公開項目の再反映", "推奨と同じ", "推奨と同じ", "推奨と同じ"],
  ]);
}

/*============================================================ ミニマム */
pres.addSection({ title: "ミニマム" });
{
  const s = pres.addSlide({ masterName: "SECTION", sectionTitle: "ミニマム" });
  s.addText("ミニマム: アプリを作らない", { placeholder: "title" });
  s.addText("Forms 2 つ・リストのビュー 5 つ・フロー 5 本。権限と合意の記録が要るところだけ自動にし、ほかは働き方支援担当の手作業", { placeholder: "body" });
}
{
  const s = content("ミニマム: 自動にするところと手作業のところ", "ミニマム");
  box(s, 0.55, 1.35, 5.9, 4.5, { fill: "E4F1EF" });
  T(s, "自動 (フロー 5 本) — 権限と記録に関わるところ", { x: 0.8, y: 1.5, w: 5.5, h: 0.45, fontSize: 15, bold: true, color: C.accent3 });
  T(s, [
    { text: "申請の受付 (Forms → 照合 → 申請リスト)", options: { bullet: true, breakLine: true } },
    { text: "募集の登録 (Forms → 部署募集リスト)", options: { bullet: true, breakLine: true } },
    { text: "部署へ提示と回答 (写しと部署の権限・承認の依頼)", options: { bullet: true, breakLine: true } },
    { text: "条件の合意 (本人 → 支援担当の 2 段・合意履歴)", options: { bullet: true, breakLine: true } },
    { text: "公開項目の再反映 (非公開にした値を写しから消す)", options: { bullet: true } },
  ], { x: 0.8, y: 2.05, w: 5.5, h: 3.6, fontSize: 14, paraSpaceAfter: 8 });
  box(s, 6.85, 1.35, 5.9, 4.5, { fill: "FBE9E0" });
  T(s, "手作業 (働き方支援担当)", { x: 7.1, y: 1.5, w: 5.5, h: 0.45, fontSize: 15, bold: true, color: C.accent2 });
  T(s, [
    { text: "マッチング: 部署募集のビューで合う募集を探す", options: { bullet: true, breakLine: true } },
    { text: "提示・条件の提示: リストの行を選び「自動化」から実行", options: { bullet: true, breakLine: true } },
    { text: "状況の確認: 調整台帳のビューを週 1 回見る", options: { bullet: true, breakLine: true } },
    { text: "働きかけ: 共有メールボックスから手でメール", options: { bullet: true, breakLine: true } },
    { text: "契約書: Word の様式に手で入れて PDF に", options: { bullet: true } },
  ], { x: 7.1, y: 2.05, w: 5.5, h: 3.6, fontSize: 14, paraSpaceAfter: 8 });
  T(s, "手作業に入れないもの: 人が手で権限を付けること (付け忘れ・付け間違いがそのまま漏れになる)", { x: 0.55, y: 6.1, w: 12.2, h: 0.5, fontSize: 15, bold: true, color: C.accent6 });
}
{
  const s = content("ミニマムの画面例: リストのビューと「自動化」メニュー", "ミニマム");
  win(s, 0.55, 1.3, 7.6, 4.0, "Microsoft Lists: 再雇用申請 — ビュー「状態ごと」", HEX.accent1);
  button(s, 0.75, 1.82, 1.3, "＋ 新規", "8A9AA0", { disabled: true });
  button(s, 2.2, 1.82, 1.5, "自動化  ▼", HEX.accent1);
  ["#37 松本 茂", "#38 井上 隆", "#39 木村 実", "#40 林 光男"].forEach((n, i) => {
    const y = 2.35 + i * 0.48, sel = i === 1;
    box(s, 0.7, y, 7.3, 0.42, { fill: sel ? "CDE6EA" : (i % 2 ? C.background1 : C.background2), round: false });
    T(s, `${n}    規程 ${["A", "D", "C", "E"][i]}    ${["事務", "設備保全", "経理", "教育・技能伝承"][i]}    受付`, { x: 0.85, y, w: 7, h: 0.42, fontSize: 11, valign: "middle", bold: sel });
  });
  box(s, 2.2, 2.2, 2.6, 1.0, { fill: C.background1, line: "9FB3B8", round: false, extra: { shadow: { type: "outer", color: "000000", opacity: 0.2, blur: 4, offset: 2, angle: 90 } } });
  T(s, "部署へ提示と回答\n条件の合意", { x: 2.35, y: 2.28, w: 2.4, h: 0.85, fontSize: 12, valign: "middle" });
  box(s, 5.0, 3.4, 3.0, 1.75, { fill: C.background1, line: HEX.accent2, lineW: 1.5, round: false });
  T(s, "フローの実行: 部署へ提示と回答", { x: 5.1, y: 3.45, w: 2.8, h: 0.3, fontSize: 11, bold: true });
  field(s, 5.1, 3.85, 2.8, "募集ID", "9", { lw: 0.9 });
  button(s, 5.1, 4.55, 1.3, "実行", HEX.accent2);

  win(s, 8.4, 1.3, 4.35, 4.0, "契約書 (Word の様式から手で)", "2B579A");
  T(s, "再雇用契約書", { x: 8.6, y: 1.8, w: 3.95, h: 0.4, fontSize: 14, bold: true, align: "center" });
  ["氏名: ＿＿＿＿", "契約期間: ＿＿＿＿", "勤務日数・時間: ＿＿＿＿", "賃金: 月額 ＿＿＿＿ 円", "条件の版: 第 ＿ 版 (合意日 ＿＿)"].forEach((t, i) =>
    T(s, t, { x: 8.7, y: 2.35 + i * 0.45, w: 3.8, h: 0.35, fontSize: 11 }));
  T(s, "合意履歴の版と突き合わせて 2 人で確かめる", { x: 8.6, y: 4.7, w: 3.95, h: 0.4, fontSize: 10, color: C.accent2, bold: true });

  note(s, 0.6, 5.55, 1, "行を選んで「自動化」からフローを実行 (SharePoint の「選択したアイテムに対して」・標準)", 4.2, C.accent2);
  note(s, 4.9, 5.55, 2, "実行した人が働き方支援か・規程パターンが合うかはフローが確かめる", 3.9, C.accent2);
  note(s, 8.9, 5.55, 3, "メニューに出るのは既定の環境のフローだけ (フローは既定の環境に作る)", 3.85, C.accent2);
}
{
  const s = content("ミニマムのフロー 5 本", "ミニマム");
  flowTable(s, [
    ["申請の受付 (Forms)", "Forms に回答が届いたとき", "社員照合で照合 → 申請を作る (氏名・所属は照合から) → 本人と支援担当へメール", "申請リストはリスト単位で働き方支援だけ"],
    ["募集の登録 (Forms)", "Forms に回答が届いたとき", "回答者の部署 (再雇用役割) で募集を作る", "募集リストは働き方支援だけ"],
    ["部署へ提示と回答", "支援担当が申請の行を選んで実行 (入力: 募集ID)", "写しを作って部署に権限 → 部署に承認の依頼 → 答えを調整台帳へ", "写しだけ提示先の部署に閲覧 (版なし)"],
    ["条件の合意", "支援担当が調整台帳の行を選んで実行 (入力: 条件)", "新しい版 → 本人の合意 → 支援担当の承認 → 合意履歴", "条件・履歴は働き方支援だけ"],
    ["公開項目の再反映", "公開項目設定を変えたとき (自動)", "写しを削除して作り直す (非公開の値を残さない)", "写しの権限を付け直す"],
  ]);
  T(s, "作らないもの: アプリ・契約書の自動作成・働きかけの送信・滞留の通知 (これらは手作業)", { x: 0.55, y: 5.2, w: 12.2, h: 0.5, fontSize: 15, bold: true, color: C.accent2 });
}
{
  const s = content("ミニマムの手作業: 年 80 件で約 72 時間 (目安)", "ミニマム");
  const tasks = [["状況の確認 (週 1 回)", 26.0], ["マッチング (ビューで探す)", 20.0], ["契約書の作成", 11.7], ["働きかけ (メール)", 6.7], ["条件の提示 (フローを実行)", 4.0], ["部署へ提示 (フローを実行)", 2.5], ["照合エラーの確認", 1.3]];
  s.addChart(pres.charts.BAR, [{ name: "年の時間", labels: tasks.map((t) => t[0]), values: tasks.map((t) => t[1]) }], {
    x: 0.55, y: 1.3, w: 7.4, h: 5.3, barDir: "bar", chartColors: [HEX.accent2], showValue: true, dataLabelPosition: "outEnd", dataLabelFontSize: 12, dataLabelFontFace: "+mn-lt",
    catAxisLabelFontSize: 12, catAxisLabelFontFace: "+mn-lt", valAxisLabelFontSize: 10, valAxisLabelFontFace: "+mn-lt", catAxisLabelColor: "4A5A60", valAxisLabelColor: "6B7C83",
    valGridLine: { color: "D9E2E4", size: 0.5 }, catGridLine: { style: "none" }, showLegend: false, catAxisOrientation: "maxMin",
    showTitle: true, title: "働き方支援担当の手作業 (時間 / 年)", titleFontSize: 13, titleFontFace: "+mn-lt", titleColor: "1F2A30", objectName: nm("chart"),
  });
  box(s, 8.25, 1.3, 4.5, 1.6, { fill: C.background2 });
  T(s, "約 72 時間", { x: 8.45, y: 1.4, w: 4.1, h: 0.9, fontSize: 40, bold: true, color: C.accent2 });
  T(s, "推奨 約 10 時間・標準 約 11 時間", { x: 8.45, y: 2.35, w: 4.1, h: 0.4, fontSize: 14 });
  box(s, 8.25, 3.1, 4.5, 3.5, { fill: C.background1, line: "C9D6D9" });
  T(s, "起きやすいことと防ぎ方", { x: 8.45, y: 3.2, w: 4.1, h: 0.4, fontSize: 15, bold: true, color: C.accent1 });
  T(s, [
    { text: "マッチングの見落とし → 規程パターンが合わない提示はフローが断る・2 人で確かめる", options: { bullet: true, breakLine: true } },
    { text: "契約書の転記の誤り → 合意履歴の版と突き合わせて 2 人で確かめる", options: { bullet: true, breakLine: true } },
    { text: "止まった調整に気づくのが遅れる → ビューを見る曜日を決める", options: { bullet: true } },
  ], { x: 8.45, y: 3.65, w: 4.15, h: 2.9, fontSize: 13, paraSpaceAfter: 6 });
  T(s, "1 回あたりの分数は仮の値 (例: マッチング 15 分・契約書 30 分)。実際の分数で置き換える", { x: 0.55, y: 6.65, w: 7.4, h: 0.3, fontSize: 11, color: "6B7C83" });
}

/*============================================================ まとめ */
pres.addSection({ title: "まとめ" });
{
  const s = content("仕様上できないこと (どの案でも)", "まとめ");
  const items = [
    ["Word テンプレートへの差し込み", "Word Online (Business) コネクタはプレミアム", "HTML のひな形 → PDF (推奨・標準) / Word の様式に手で (ミニマム)"],
    ["Power Apps の PDF 関数", "試験的な機能。日本語などが出ないことがある", "契約書はフローか手作業で作る"],
    ["電子署名", "SharePoint eSignature は従量課金の別契約", "署名・押印は今の手段のまま。合意の証跡は承認の記録と合意履歴"],
    ["列 (項目) ごとの権限", "SharePoint の権限は行まで", "見せてよい項目だけの写しを作る"],
    ["Teams での通知・承認", "今は別のツールを使っているので構成から外す", "共有メールボックスからのメールと承認センター"],
  ];
  items.forEach(([h, why, inst], i) => {
    const y = 1.35 + i * 1.07;
    box(s, 0.55, y, 12.2, 0.92, { fill: i % 2 ? C.background1 : C.background2, line: i % 2 ? "C9D6D9" : undefined });
    chip(s, 0.75, y + 0.27, i < 3 ? "不可" : "代替", i < 3 ? C.accent6 : C.accent2, { w: 0.85, h: 0.38, fs: 12 });
    T(s, h, { x: 1.8, y: y + 0.08, w: 3.4, h: 0.76, fontSize: 15, bold: true, valign: "middle", color: C.accent1 });
    T(s, why, { x: 5.25, y: y + 0.08, w: 3.4, h: 0.76, fontSize: 13, valign: "middle" });
    T(s, "→ " + inst, { x: 8.75, y: y + 0.08, w: 3.85, h: 0.76, fontSize: 13, valign: "middle", color: C.accent3, bold: true });
  });
}
{
  const s = content("段階的に足す進め方 — リストの形は 3 案で共通", "まとめ");
  const steps = [["段階 1", "ミニマム", "リスト・権限・Forms 2 つ・フロー 5 本。手作業で回しながら項目と運用を固める", PLAN.min, 1.6],
    ["段階 2", "標準へ", "働き方支援担当のアプリ 8 画面と、契約書・働きかけ・滞留の通知のフローを足す", PLAN.std, 2.6],
    ["段階 3", "推奨へ", "希望者・部署の画面 5 つを足し、Forms をアプリの申請・募集画面に置き換える", PLAN.full, 3.6]];
  steps.forEach(([n, h, d, col, hh], i) => {
    const x = 0.55 + i * 4.15, y = 5.6 - hh;
    s.addShape(pres.shapes.RECTANGLE, { x, y, w: 3.9, h: hh, fill: { color: col }, line: { type: "none" }, objectName: nm("step") });
    T(s, `${n}: ${h}`, { x: x + 0.2, y: y + 0.15, w: 3.5, h: 0.45, fontSize: 18, bold: true, color: C.background1 });
    T(s, d, { x: x + 0.2, y: y + 0.65, w: 3.5, h: hh - 0.75, fontSize: 13, color: C.background1 });
  });
  T(s, "リストと権限の設計は同じなので、足すときに作り直しにならない。見積も段階ごとに分けて頼める", { x: 0.55, y: 5.9, w: 12.2, h: 0.6, fontSize: 15, bold: true, color: C.accent1 });
}
{
  const s = content("合意したいこと・ベンダーへの依頼で渡すもの", "まとめ");
  box(s, 0.55, 1.35, 6.0, 5.3, { fill: C.background2 });
  T(s, "この場で合意したいこと", { x: 0.8, y: 1.5, w: 5.5, h: 0.45, fontSize: 16, bold: true, color: C.accent1 });
  T(s, [
    { text: "見積を取る案 (推奨・標準・ミニマム、または段階導入)", options: { bullet: true, breakLine: true } },
    { text: "手作業を受け持つ人と時期 (定年の到達が集まる時期を含めて)", options: { bullet: true, breakLine: true } },
    { text: "権限の守り方 (写し・行の権限・書き込みはフロー) への同意", options: { bullet: true, breakLine: true } },
    { text: "部署に出す項目の初期値 (公開項目設定) と、機微を出すときの決まり", options: { bullet: true, breakLine: true } },
    { text: "社員照合の取り込み (頻度・担当) と、受入部署の担当者の登録", options: { bullet: true } },
  ], { x: 0.8, y: 2.0, w: 5.55, h: 4.5, fontSize: 14, paraSpaceAfter: 8 });
  box(s, 6.75, 1.35, 6.0, 2.85, { fill: "E4F1EF" });
  T(s, "ベンダーに渡すもの (構築キット)", { x: 7.0, y: 1.5, w: 5.5, h: 0.45, fontSize: 16, bold: true, color: C.accent3 });
  T(s, [
    { text: "15 権限設計書 / 17 移行と見積の資料 / 19 構成案の比較", options: { bullet: true, breakLine: true } },
    { text: "11 リスト作成スクリプト / 12・13 アプリの式 / 14 フロー設計", options: { bullet: true, breakLine: true } },
    { text: "16 契約書のひな形 / 18 テスト観点 (133 件)", options: { bullet: true } },
  ], { x: 7.0, y: 2.0, w: 5.55, h: 2.1, fontSize: 13, paraSpaceAfter: 6 });
  box(s, 6.75, 4.4, 6.0, 2.25, { fill: "FBE9E0" });
  T(s, "検証環境で先に確かめること", { x: 7.0, y: 4.5, w: 5.5, h: 0.45, fontSize: 16, bold: true, color: C.accent2 });
  T(s, [
    { text: "フローで「呼んだ人」を確かめて、違う役割の人が断られること", options: { bullet: true, breakLine: true } },
    { text: "版の表示を外した権限で、写しを読めること", options: { bullet: true, breakLine: true } },
    { text: "契約書の体裁が PDF でどこまで保たれるか", options: { bullet: true } },
  ], { x: 7.0, y: 4.95, w: 5.55, h: 1.65, fontSize: 13, paraSpaceAfter: 4 });
}

(async () => {
  await pres.writeFile({ fileName: OUT });
  await applyTheme(OUT, THEME);
  console.log("written", OUT);
})();
