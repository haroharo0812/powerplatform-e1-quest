// 合意用スライドの共通部品 (テーマ・レイアウト・アイコン・図の型)
const pptxgen = require("pptxgenjs");
const React = require("react");
const RDS = require("react-dom/server");
const sharp = require("sharp");
const fa = require("react-icons/fa");
const bs = require("react-icons/bs");
const md = require("react-icons/md");

const THEME = {
  name: "Rehire Teal", headFontFace: "Meiryo", bodyFontFace: "Meiryo",
  colors: { dk1: "1F2A30", lt1: "FFFFFF", dk2: "0F4C5C", lt2: "EEF4F5", accent1: "0F4C5C", accent2: "E36414", accent3: "3E8E85", accent4: "6E4E9E", accent5: "B88A10", accent6: "B3261E", hlink: "0F6CBD", folHlink: "6E4E9E" },
};
const HEX = THEME.colors;
const R = { app: "6E4E9E", dept: "3E8E85", hr: "E36414", admin: "5B6770", flow: "0F6CBD" };
const TOOL = { forms: "2E7D32", pa: "0F6CBD", papps: "A33B8F", list: "0F4C5C", excel: "1D6F42", mail: "5B6770", appr: "B88A10", pdf: "B3261E", auto: "0F4C5C" };
const MUTED = "5F7076";
const ROLE_NAME = { app: "希望者", dept: "受入部署", hr: "働き方支援", admin: "管理者" };

const ICONS = {
  user: fa.FaUser, users: fa.FaUsers, hr: fa.FaUserTie, admin: fa.FaUserCog, forms: fa.FaWpforms, pa: bs.BsLightningChargeFill, list: bs.BsTable,
  csv: fa.FaFileCsv, pdf: fa.FaFilePdf, mail: md.MdEmail, appr: fa.FaCheckCircle, lock: fa.FaLock, eye: bs.BsEyeFill, print: fa.FaPrint,
  touch: md.MdOutlineTouchApp, clock: fa.FaClock, app: md.MdApps, edit: fa.FaPen, undo: fa.FaUndo, key: fa.FaKey, warn: fa.FaExclamationTriangle,
  ok: fa.FaCheck, ng: fa.FaTimes, share: fa.FaShareAlt, shield: fa.FaUserShield, site: fa.FaSitemap, layers: fa.FaLayerGroup, check: fa.FaClipboardCheck, ban: fa.FaBan, userplus: fa.FaUserPlus, play: fa.FaPlay, gear: fa.FaCog, history: fa.FaHistory, link: fa.FaLink, rocket: fa.FaRocket, yen: fa.FaYenSign,
  hand: fa.FaHandPaper, fileimport: fa.FaFileImport, sync: fa.FaSyncAlt, trash: fa.FaTrashAlt, doc: fa.FaFileAlt, id: fa.FaIdCard, search: fa.FaSearch, db: fa.FaDatabase, flag: fa.FaFlag, group: fa.FaUserFriends, server: fa.FaServer, cloud: fa.FaCloud, bell: fa.FaBell, filter: fa.FaFilter, list2: fa.FaListUl, cog: fa.FaCogs,
};

async function make(opts) {
  const PNG = {};
  for (const [k, Comp] of Object.entries(ICONS)) {
    const svg = RDS.renderToStaticMarkup(React.createElement(Comp, { color: "#FFFFFF", size: 256 }));
    PNG[k] = "image/png;base64," + (await sharp(Buffer.from(svg)).resize(256, 256).png().toBuffer()).toString("base64");
  }
  const pres = new pptxgen();
  pres.layout = "LAYOUT_WIDE";
  pres.title = opts.title;
  pres.subject = opts.subject || "";
  pres.theme = { headFontFace: THEME.headFontFace, bodyFontFace: THEME.bodyFontFace };
  const C = pres.SchemeColor;

  pres.defineSlideMaster({ title: "TITLE", background: { color: C.accent1 }, objects: [
    { placeholder: { options: { name: "title", type: "title", x: 0.8, y: 2.2, w: 11.7, h: 1.4, fontSize: 40, bold: true, color: C.background1, valign: "bottom", align: "left", margin: 0 }, text: "" } },
    { placeholder: { options: { name: "body", type: "body", x: 0.8, y: 3.8, w: 11.7, h: 1.8, fontSize: 20, color: "CFE3E6", valign: "top", align: "left", margin: 0 }, text: "" } },
  ] });
  pres.defineSlideMaster({ title: "SECTION", background: { color: C.accent1 }, objects: [
    { placeholder: { options: { name: "title", type: "title", x: 0.8, y: 2.6, w: 11.7, h: 1.1, fontSize: 36, bold: true, color: C.background1, valign: "bottom", align: "left", margin: 0 }, text: "" } },
    { placeholder: { options: { name: "body", type: "body", x: 0.8, y: 3.85, w: 11.7, h: 1.4, fontSize: 18, color: "CFE3E6", valign: "top", align: "left", margin: 0 }, text: "" } },
  ], slideNumber: { x: 12.4, y: 7.05, w: 0.6, h: 0.3, fontSize: 10, color: "CFE3E6", align: "right" } });
  pres.defineSlideMaster({ title: "CONTENT", background: { color: C.background1 }, objects: [
    { placeholder: { options: { name: "title", type: "title", x: 0.45, y: 0.25, w: 12.4, h: 0.75, fontSize: 26, bold: true, color: C.accent1, valign: "middle", align: "left", margin: 0 }, text: "" } },
    { text: { text: opts.footer, options: { x: 0.45, y: 7.05, w: 8, h: 0.3, fontSize: 10, color: MUTED, margin: 0 } } },
  ], slideNumber: { x: 12.4, y: 7.05, w: 0.6, h: 0.3, fontSize: 10, color: MUTED, align: "right" } });

  let seq = 0;
  const nm = (s) => `${s}-${++seq}`;
  const H = {};
  H.T = (s, text, o) => s.addText(text, Object.assign({ isTextBox: true, margin: 0, fontSize: 12, color: C.text1, valign: "top", lang: "ja-JP", objectName: nm("t") }, o));
  H.box = (s, x, y, w, h, fill, o = {}) => s.addShape(o.square ? pres.shapes.RECTANGLE : pres.shapes.ROUNDED_RECTANGLE, Object.assign({ x, y, w, h, rectRadius: o.square ? undefined : 0.08,
    fill: { color: fill }, line: o.line ? { color: o.line, width: o.lw || 1, dashType: o.dash || "solid" } : { type: "none" }, objectName: nm("box") }, o.shadow ? { shadow: { type: "outer", color: "000000", opacity: 0.18, blur: 4, offset: 2, angle: 90 } } : {}));
  H.icon = (s, key, x, y, d, bg) => {
    s.addShape(pres.shapes.OVAL, { x, y, w: d, h: d, fill: { color: bg }, line: { type: "none" }, objectName: nm("ic") });
    const p = d * 0.56;
    s.addImage({ data: PNG[key], x: x + (d - p) / 2, y: y + (d - p) / 2, w: p, h: p, objectName: nm("icimg"), altText: key });
  };
  H.arrow = (s, x1, y1, x2, y2, color = "7D8E94", o = {}) => s.addShape(pres.shapes.LINE, { x: Math.min(x1, x2), y: Math.min(y1, y2), w: Math.abs(x2 - x1) || 0.001, h: Math.abs(y2 - y1) || 0.001,
    flipH: x2 < x1, flipV: y2 < y1, line: { color, width: o.w || 2, endArrowType: o.noHead ? undefined : "triangle", dashType: o.dash || "solid" }, objectName: nm("ar") });
  H.chip = (s, x, y, text, color, w, h = 0.3, fs = 11) => {
    s.addShape(pres.shapes.ROUNDED_RECTANGLE, { x, y, w, h, rectRadius: h / 2, fill: { color }, line: { type: "none" }, objectName: nm("chip") });
    H.T(s, text, { x, y, w, h, fontSize: fs, bold: true, color: "FFFFFF", align: "center", valign: "middle" });
  };
  H.viewers = (s, x, y, roles, labels) => {
    H.icon(s, "eye", x, y, 0.26, "7D8E94");
    let cx = x + 0.32;
    roles.forEach((r) => { const lb = (labels && labels[r]) || ROLE_NAME[r]; const w = lb.length * 0.135 + 0.2; H.chip(s, cx, y - 0.01, lb, R[r], w, 0.28, 9.5); cx += w + 0.06; });
  };
  H.listCard = (s, x, y, w, h, name, cols, roles, labels) => {
    H.box(s, x, y, w, h, "FFFFFF", { line: TOOL.list, lw: 1.25, shadow: true });
    H.icon(s, name.startsWith("契約書") ? "pdf" : "list", x + 0.1, y + 0.08, 0.34, name.startsWith("契約書") ? TOOL.pdf : TOOL.list);
    H.T(s, name, { x: x + 0.5, y: y + 0.06, w: w - 0.6, h: 0.38, fontSize: 12, bold: true, color: C.accent1, valign: "middle" });
    H.T(s, cols, { x: x + 0.12, y: y + 0.5, w: w - 0.24, h: h - 0.88, fontSize: 10, color: C.text1 });
    H.viewers(s, x + 0.12, y + h - 0.36, roles, labels);
  };
  H.actor = (s, x, y, key, label, color, d = 0.62) => {
    H.icon(s, key, x, y, d, color);
    H.T(s, label, { x: x - 0.35, y: y + d + 0.04, w: d + 0.7, h: 0.3, fontSize: 11, bold: true, align: "center", color });
  };
  H.content = (title, section) => { const s = pres.addSlide({ masterName: "CONTENT", sectionTitle: section }); s.addText(title, { placeholder: "title" }); return s; };
  H.section = (title, body, section) => { const s = pres.addSlide({ masterName: "SECTION", sectionTitle: section }); s.addText(title, { placeholder: "title" }); s.addText(body, { placeholder: "body" }); return s; };
  H.table = (s, rows, o) => {
    const head = rows[0].map((h) => ({ text: h, options: { bold: true, color: "FFFFFF", fill: { color: HEX.dk2 }, fontSize: o.hfs || 12, valign: "middle", lang: "ja-JP" } }));
    const body = rows.slice(1).map((r, ri) => r.map((cell, ci) => {
      const t = typeof cell === "string" ? { text: cell, options: {} } : cell;
      return { text: t.text, options: Object.assign({ fontSize: o.fs || 12, color: HEX.dk1, fill: { color: ri % 2 ? "FFFFFF" : HEX.lt2 }, valign: "middle", bold: ci === 0, lang: "ja-JP" }, t.options) };
    }));
    s.addTable([head, ...body], { x: o.x, y: o.y, w: o.w, colW: o.colW, rowH: o.rowH, border: { type: "solid", pt: 0.75, color: "C9D6D9" }, margin: 0.06, objectName: nm("tbl") });
  };
  // 画面の模型
  H.win = (s, x, y, w, h, title, color) => {
    s.addShape(pres.shapes.RECTANGLE, { x, y, w, h, fill: { color: "FFFFFF" }, line: { color: "9FB3B8", width: 1 }, shadow: { type: "outer", color: "000000", opacity: 0.15, blur: 4, offset: 2, angle: 90 }, objectName: nm("win") });
    s.addShape(pres.shapes.RECTANGLE, { x, y, w, h: 0.36, fill: { color }, line: { type: "none" }, objectName: nm("winbar") });
    H.T(s, title, { x: x + 0.12, y, w: w - 0.24, h: 0.36, fontSize: 12, bold: true, color: "FFFFFF", valign: "middle" });
  };
  H.field = (s, x, y, w, label, value, o = {}) => {
    const lw = o.lw || 1.3;
    H.T(s, label, { x, y: y + 0.02, w: lw, h: 0.3, fontSize: 10.5, color: "4A5A60" });
    s.addShape(pres.shapes.RECTANGLE, { x: x + lw, y, w: w - lw, h: 0.3, fill: { color: o.disabled ? "F1F3F4" : "FFFFFF" }, line: { color: o.error ? HEX.accent6 : "9FB3B8", width: o.error ? 2 : 1 }, objectName: nm("field") });
    H.T(s, value, { x: x + lw + 0.08, y, w: w - lw - 0.16, h: 0.3, fontSize: 10.5, color: HEX.dk1, valign: "middle" });
  };
  H.button = (s, x, y, w, text, color, o = {}) => {
    s.addShape(pres.shapes.ROUNDED_RECTANGLE, { x, y, w, h: o.h || 0.32, rectRadius: 0.05, fill: { color: o.disabled ? "C9D2D5" : color }, line: { type: "none" }, objectName: nm("btn") });
    H.T(s, text, { x, y, w, h: o.h || 0.32, fontSize: 10.5, bold: true, color: o.disabled ? "7A878C" : "FFFFFF", align: "center", valign: "middle" });
  };
  H.num = (s, x, y, n, color, d = 0.34) => {
    s.addShape(pres.shapes.OVAL, { x, y, w: d, h: d, fill: { color }, line: { type: "none" }, objectName: nm("n") });
    H.T(s, String(n), { x, y, w: d, h: d, fontSize: 11, bold: true, color: "FFFFFF", align: "center", valign: "middle" });
  };
  H.note = (s, x, y, n, text, w, color) => { H.num(s, x, y, n, color); H.T(s, text, { x: x + 0.45, y: y - 0.02, w: w - 0.45, h: 0.75, fontSize: 12 }); };
  // 記号: 手作業 (hand) / 自動 (pa) / 画面 (app) / 見られる人 (eye) / 通知 (mail)
  const MARK = { manual: ["hand", "B45309"], auto: ["pa", "0F6CBD"], screen: ["app", "A33B8F"], view: ["eye", "7D8E94"], mail: ["mail", "5B6770"], list: ["list", "0F4C5C"] };
  H.mark = (s, x, y, kind, d = 0.34) => H.icon(s, kind === "manual" ? "hand" : MARK[kind][0], x, y, d, MARK[kind][1]);
  H.legend = (s, y, kinds = ["manual", "auto", "screen", "view", "mail"], x0 = 0.45) => {
    const label = { manual: "手作業 (人がする)", auto: "自動 (Power Automate)", screen: "画面 (Power Apps)", view: "見られる人", mail: "通知メール", list: "SharePoint リスト" };
    let x = x0;
    kinds.forEach((k) => { H.mark(s, x, y, k, 0.3); H.T(s, label[k], { x: x + 0.36, y, w: 2.3, h: 0.3, fontSize: 10.5, valign: "middle", color: MUTED }); x += 2.55; });
  };
  // 手作業の印つきの行 (番号の代わりに手の印)
  H.step = (s, x, y, w, n, text, kind, fs = 11) => {
    if (kind === "manual") H.mark(s, x, y + 0.02, "manual", 0.3); else H.num(s, x, y + 0.02, n, kind === "screen" ? "A33B8F" : "0F6CBD", 0.3);
    H.T(s, text, { x: x + 0.4, y, w: w - 0.4, h: 0.36, fontSize: fs, valign: "middle" });
  };

  // 業務の流れの図 (誰が → 何に → 何を → Power Automate → リスト → 知らせる)
  // 出典: [ページ名, URL, この資料で使った事実] を 1 枚 7 件ずつ
  H.sources = (items, section, per = 10, when = "2026-10-12") => {
    for (let p = 0; p * per < items.length; p++) {
      const page = items.slice(p * per, (p + 1) * per);
      const total = Math.ceil(items.length / per);
      const s = H.content(total > 1 ? `出典 (${p + 1}/${total}) — 公式文書で確かめた事実` : "出典 — 公式文書で確かめた事実", section);
      page.forEach(([name, url, fact], i) => {
        const y = 1.15 + i * 0.55;
        H.box(s, 0.45, y, 12.45, 0.52, i % 2 ? "FFFFFF" : HEX.lt2, { square: true });
        H.T(s, [{ text: name, options: { hyperlink: { url }, bold: true, color: C.accent1 } }], { x: 0.6, y: y + 0.01, w: 4.3, h: 0.5, fontSize: 11, valign: "middle" });
        H.T(s, fact, { x: 5.0, y: y + 0.01, w: 7.8, h: 0.5, fontSize: 10.5, valign: "middle" });
      });
      H.T(s, when + " に確認。名前を押すと Microsoft の公式ページが開く", { x: 0.45, y: 6.72, w: 12.45, h: 0.3, fontSize: 10, color: MUTED });
    }
  };
  H.processSlide = (sp, section) => {
    const s = H.content(sp.title, section);
    const top = 1.25;
    [["誰が", 0.45, 1.55], ["何に", 2.15, 1.45], ["何を入れるか", 3.75, 2.2], ["Power Automate がすること", 6.1, 2.85], ["できるリストと見られる人", 9.1, 2.6], ["知らせる", 11.85, 1.1]]
      .forEach(([h, x, w]) => H.T(s, h, { x, y: top, w, h: 0.3, fontSize: 11, bold: true, color: MUTED }));
    const y0 = top + 0.4, ih = sp.inputH || 4.6;
    H.actor(s, 0.85, y0 + 0.2, sp.who.icon, sp.who.name, sp.who.color, 0.72);
    if (sp.who.sub) H.T(s, sp.who.sub, { x: 0.45, y: y0 + 1.35, w: 1.55, h: 0.9, fontSize: 10, color: MUTED, align: "center" });
    H.arrow(s, 1.75, y0 + 0.56, 2.2, y0 + 0.56);
    H.icon(s, sp.tool.icon, 2.45, y0 + 0.2, 0.72, sp.tool.color);
    H.T(s, sp.tool.name, { x: 2.1, y: y0 + 0.98, w: 1.45, h: 0.75, fontSize: 11, bold: true, align: "center", color: sp.tool.color });
    H.arrow(s, 3.3, y0 + 0.56, 3.72, y0 + 0.56);
    H.box(s, 3.75, y0, 2.2, ih, sp.inputFill || "F3F7F4", { line: sp.tool.color, lw: 1 });
    const gap = sp.inputs.length > 10 ? 0.3 : 0.36;
    sp.inputs.forEach((t, i) => {
      const req = t.includes("*");
      H.T(s, (req ? "● " : "○ ") + t.replace("*", ""), { x: 3.88, y: y0 + 0.12 + i * gap, w: 2.0, h: gap - 0.02, fontSize: 11, color: req ? C.text1 : MUTED, bold: req });
    });
    H.T(s, "● 必須  ○ 任意", { x: 3.88, y: y0 + ih - 0.92, w: 2.0, h: 0.25, fontSize: 9, color: MUTED });
    if (sp.inputNote) H.T(s, sp.inputNote, { x: 3.88, y: y0 + ih - 0.62, w: 2.0, h: 0.55, fontSize: 9, color: MUTED });
    H.arrow(s, 5.95, y0 + 0.56, 6.15, y0 + 0.56);
    H.box(s, 6.15, y0, 2.75, ih, "EAF2FB", { line: TOOL.pa, lw: 1.25 });
    H.icon(s, "pa", 6.25, y0 + 0.1, 0.42, TOOL.pa);
    H.T(s, sp.flowName, { x: 6.73, y: y0 + 0.1, w: 2.1, h: 0.42, fontSize: 11, bold: true, color: TOOL.pa, valign: "middle" });
    const sg = sp.stepGap || 0.62;
    sp.steps.forEach((t, i) => {
      const yy = y0 + 0.65 + i * sg;
      H.num(s, 6.27, yy + 0.02, i + 1, TOOL.pa, 0.26);
      H.T(s, t, { x: 6.6, y: yy, w: 2.25, h: sg - 0.04, fontSize: 10.5 });
    });
    let ly = y0;
    sp.lists.forEach((l) => { H.arrow(s, 8.9, ly + 0.3, 9.1, ly + 0.3, TOOL.pa); H.listCard(s, 9.1, ly, 2.6, l.h, l.name, l.cols, l.roles, l.labels); ly += l.h + 0.15; });
    sp.notify.forEach((n, i) => {
      const yy = y0 + i * 1.15;
      H.icon(s, n.icon || "mail", 12.05, yy + 0.05, 0.5, n.color || TOOL.mail);
      H.T(s, n.text, { x: 11.82, y: yy + 0.58, w: 1.1, h: 0.55, fontSize: 9.5, align: "center" });
    });
    if (sp.foot) { H.box(s, 0.45, 6.45, 12.45, 0.5, "FBE9E0"); H.T(s, sp.foot, { x: 0.6, y: 6.45, w: 12.2, h: 0.5, fontSize: 12, bold: true, color: C.accent2, valign: "middle" }); }
    return s;
  };
  return { pres, C, H, HEX, R, TOOL, MUTED, THEME, ROLE_NAME, nm };
}

module.exports = { make, THEME };
