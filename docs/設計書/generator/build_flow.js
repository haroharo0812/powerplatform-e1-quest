// 再雇用支援 再設計 — 業務フロー説明書 (図を中心に) — レビュー反映版
const { make, THEME } = require("./common");
const D = require("./rd_data");
const { applyTheme } = require(process.env.SKILL_DIR + "/scripts/apply_theme.js");
const OUT = process.argv[2] || "deck8.pptx";

(async () => {
  const ctx = await make({ title: "再雇用支援 業務フロー説明書", subject: "Power Platform での新しい業務の流れ (③〜⑧ と補足)", footer: "再雇用支援 業務フロー説明書 (Power Platform 版)" });
  const { pres, C, H, HEX, R, TOOL, MUTED, nm } = ctx;
  const { T, box, icon, arrow, chip, actor, content, section, table, num, mark, legend, listCard } = H;
  const APP = TOOL.papps, PA = TOOL.pa, LST = TOOL.list, MAN = D.MAN;

  // 業務の 1 歩の図: 誰が (手作業) → 画面 → フロー (自動) → リスト → 見られる人 / 通知
  const stepSlide = (sp) => {
    const s = content(sp.title, sp.sec);
    const top = 1.2;
    [["誰が・どこで", 0.45, 2.1], ["手作業 (人がすること)", 2.7, 2.6], ["自動 (Power Automate)", 5.5, 3.0], ["残るデータと見られる人", 8.7, 2.7], ["知らせる", 11.6, 1.3]].forEach(([h, x, w]) => T(s, h, { x, y: top, w, h: 0.3, fontSize: 11, bold: true, color: MUTED }));
    const y0 = top + 0.4;
    actor(s, 0.75, y0 + 0.15, sp.who.icon, sp.who.name, sp.who.color, 0.72);
    mark(s, 1.55, y0 + 0.05, "screen", 0.38);
    T(s, sp.screen, { x: 0.45, y: y0 + 1.25, w: 2.0, h: 0.6, fontSize: 11, bold: true, color: APP, align: "center" });
    if (sp.whoNote) T(s, sp.whoNote, { x: 0.45, y: y0 + 1.9, w: 2.0, h: 1.2, fontSize: 9.5, color: MUTED, align: "center" });
    arrow(s, 2.45, y0 + 0.5, 2.7, y0 + 0.5);
    box(s, 2.7, y0, 2.6, sp.h || 4.5, "FDF3E7", { line: MAN, lw: 1.25 });
    mark(s, 2.8, y0 + 0.1, "manual", 0.4);
    T(s, "手作業", { x: 3.25, y: y0 + 0.1, w: 1.9, h: 0.4, fontSize: 11, bold: true, color: MAN, valign: "middle" });
    const mg = sp.manualGap || 0.62;
    sp.manual.forEach((t, i) => { mark(s, 2.82, y0 + 0.65 + i * mg + 0.02, "manual", 0.26); T(s, t, { x: 3.15, y: y0 + 0.62 + i * mg, w: 2.05, h: mg - 0.04, fontSize: 10, valign: "middle" }); });
    if (sp.manualNote) T(s, sp.manualNote, { x: 2.82, y: y0 + (sp.h || 4.5) - 0.6, w: 2.4, h: 0.55, fontSize: 9, color: MUTED });
    arrow(s, 5.3, y0 + 0.5, 5.5, y0 + 0.5, MAN);
    box(s, 5.5, y0, 3.0, sp.h || 4.5, "EAF2FB", { line: PA, lw: 1.25 });
    mark(s, 5.6, y0 + 0.1, "auto", 0.4);
    T(s, sp.flow, { x: 6.05, y: y0 + 0.1, w: 2.4, h: 0.4, fontSize: 11, bold: true, color: PA, valign: "middle" });
    const ag = sp.autoGap || 0.62;
    sp.auto.forEach((t, i) => { num(s, 5.62, y0 + 0.67 + i * ag, i + 1, PA, 0.26); T(s, t, { x: 5.95, y: y0 + 0.62 + i * ag, w: 2.5, h: ag - 0.04, fontSize: 10, valign: "middle" }); });
    arrow(s, 8.5, y0 + 0.5, 8.7, y0 + 0.5, PA);
    let ly = y0;
    sp.lists.forEach((l) => { listCard(s, 8.7, ly, 2.7, l.h, l.name, l.cols, l.roles, l.labels); ly += l.h + 0.15; });
    sp.notify.forEach((n, i) => { const yy = y0 + i * 1.2; mark(s, 11.9, yy + 0.05, "mail", 0.5); T(s, n.text, { x: 11.55, y: yy + 0.6, w: 1.4, h: 0.55, fontSize: 9.5, align: "center", color: n.color || HEX.dk1 }); });
    if (sp.foot) { box(s, 0.45, 6.4, 12.45, 0.55, "FBE9E0"); T(s, sp.foot, { x: 0.6, y: 6.4, w: 12.2, h: 0.55, fontSize: 12, bold: true, color: C.accent2, valign: "middle" }); }
    return s;
  };

  /* ============================================================ はじめに */
  pres.addSection({ title: "はじめに" });
  {
    const s = pres.addSlide({ masterName: "TITLE", sectionTitle: "はじめに" });
    s.addText("再雇用支援 業務フロー説明書", { placeholder: "title" });
    s.addText("Power Platform での新しい業務の流れ — ③ 申請 〜 ⑧ 契約書 と補足 (募集・往復の記録・CSV 取り込み・移行)\n誰が・どの画面で・何を手でして、何が自動で動き、どこに残り、誰に見えるか (2026-10-15)", { placeholder: "body" });
    s.addNotes("設計書と対で読む説明書です。各ページは「誰が (手作業) → 自動 → 残るデータと見られる人 → 知らせる」の同じ型で描いています。");
  }
  {
    const s = content("この文書の記号と登場人物", "はじめに");
    T(s, "記号", { x: 0.45, y: 1.15, w: 3, h: 0.35, fontSize: 13, bold: true, color: C.accent1 });
    const L = [["manual", "手作業", "人が判断して入れる・置く・押す"], ["auto", "自動", "Power Automate のフローがする (人は待つだけ)"], ["screen", "画面", "Power Apps の画面 (A・B・C)"], ["view", "見られる人", "SharePoint の権限で読める人 (画面で隠すのとは違う)"], ["mail", "通知", "共有メールボックスからのメール (本文はリンクだけ)"]];
    L.forEach(([k, h, d], i) => { const y = 1.55 + i * 0.68; mark(s, 0.55, y, k, 0.5); T(s, h, { x: 1.2, y, w: 1.4, h: 0.5, fontSize: 13, bold: true, valign: "middle" }); T(s, d, { x: 2.6, y, w: 3.6, h: 0.5, fontSize: 10.5, valign: "middle" }); });
    T(s, "登場人物と画面", { x: 6.7, y: 1.15, w: 6, h: 0.35, fontSize: 13, bold: true, color: C.accent1 });
    const P = [["user", "本人 (対象者)", R.app, "画面 A 申請と条件確認", "申請する・条件に答える・契約書を開く"], ["users", "受入部署 (受入担当)", R.dept, "画面 B 募集と採用判断", "募集を入れる・公開された申請に採用可否を入れる"], ["hr", "働き方支援担当", R.hr, "画面 C 審査と条件", "審査・非表示項目・受入部署の決定・条件の提示・契約書"], ["admin", "管理者", R.admin, "(画面なし)", "構築・フロー用アカウントと共有メールボックスの設定"]];
    P.forEach(([k, n, c, sc, d], i) => {
      const y = 1.55 + i * 1.2;
      box(s, 6.7, y, 6.2, 1.05, "FFFFFF", { line: c, lw: 1.25, shadow: true });
      icon(s, k, 6.85, y + 0.22, 0.6, c);
      T(s, n, { x: 7.6, y: y + 0.08, w: 2.6, h: 0.35, fontSize: 12.5, bold: true, color: c });
      chip(s, 10.3, y + 0.12, sc, c === R.admin ? "9AA8AD" : APP, 2.45, 0.28, 9);
      T(s, d, { x: 7.6, y: y + 0.48, w: 5.2, h: 0.5, fontSize: 10.5 });
    });
    box(s, 0.45, 5.15, 5.9, 1.7, HEX.lt2);
    T(s, "見える範囲 (一番大事なこと)", { x: 0.65, y: 5.25, w: 5.5, h: 0.35, fontSize: 12.5, bold: true, color: C.accent1 });
    T(s, "本人: 自分の申請・条件・契約書だけ\n受入部署: 自部署の募集と、自部署に公開中の申請の公開項目だけ\n働き方支援: すべて", { x: 0.65, y: 5.65, w: 5.5, h: 1.15, fontSize: 11 });
    T(s, "画面は 3 つ。役割で最初の画面が決まる (役割を持つ人も「自分の申請へ」で A を開ける)。判断は人が、記録と権限はフローが行う", { x: 6.7, y: 6.4, w: 6.2, h: 0.5, fontSize: 10.5, bold: true, color: C.accent2 });
  }
  {
    const s = content("業務フロー全体 (①② は今までどおり、③〜⑧ を Power Platform で)", "はじめに");
    const steps = [["①", "対象者の抽出", "hr", false], ["②", "希望のヒアリング", "hr", false], ["⓪", "募集の登録 (随時)", "dept", true], ["③", "申請", "app", true], ["④", "審査・非表示設定", "hr", true], ["⑤", "部署の採用可否", "dept", true], ["⑥", "受入部署の決定・条件依頼", "hr", true], ["⑦", "本人の諾否", "app", true], ["⑧", "契約書", "hr", true]];
    const w = 1.33, colOf = { app: R.app, dept: R.dept, hr: R.hr };
    const screenOf = { "⓪": "画面 B", "③": "画面 A", "④": "画面 C", "⑤": "画面 B", "⑥": "画面 C", "⑦": "画面 A", "⑧": "画面 C" };
    steps.forEach(([n, t, who, on], i) => {
      const x = 0.45 + i * (w + 0.06), c = on ? colOf[who] : "B8C2C6";
      s.addShape(pres.shapes.CHEVRON, { x, y: 1.5, w, h: 0.85, fill: { color: c }, line: { type: "none" }, objectName: nm("ch") });
      T(s, n, { x: x + 0.25, y: 1.5, w: w - 0.45, h: 0.85, fontSize: 18, bold: true, color: "FFFFFF", align: "center", valign: "middle" });
      T(s, t, { x: x - 0.08, y: 2.45, w: w + 0.16, h: 0.6, fontSize: 9.5, bold: true, align: "center", color: on ? colOf[who] : "8A9AA0" });
      if (on) { mark(s, x + 0.12, 3.1, "manual", 0.28); mark(s, x + 0.52, 3.1, "screen", 0.28); mark(s, x + 0.92, 3.1, "auto", 0.28); T(s, screenOf[n], { x: x - 0.08, y: 3.42, w: w + 0.16, h: 0.3, fontSize: 9.5, color: APP, align: "center", bold: true }); }
      else T(s, "対象外 (今までどおり)", { x: x - 0.08, y: 3.1, w: w + 0.16, h: 0.4, fontSize: 8.5, color: "8A9AA0", align: "center" });
    });
    arrow(s, 10.9, 2.35, 9.0, 2.35, HEX.accent2, { w: 1.5 });
    T(s, "⑦ 否認なら ⑥ へ戻る (版を重ねて記録)", { x: 8.3, y: 3.8, w: 3.6, h: 0.3, fontSize: 9.5, bold: true, color: HEX.accent2, align: "center" });
    T(s, "⓪ は流れの外で随時。④ で申請と照らし合わせる", { x: 2.1, y: 3.8, w: 4.0, h: 0.3, fontSize: 9.5, bold: true, color: R.dept, align: "center" });
    T(s, "補足 (流れの外で動くもの)", { x: 0.45, y: 4.25, w: 6, h: 0.35, fontSize: 13, bold: true, color: C.accent1 });
    const sup = [["history", R.hr, "往復の記録", "⑥⑦ は版ごとに条件履歴に残る (何度でも・取消も残る)"], ["fileimport", TOOL.excel, "マスターの CSV 取り込み", "部署・役割・規程を CSV で入れ替える (F8)"], ["db", R.admin, "AppSuite からの移行", "過去と進行中の申請・条件・募集を CSV → PnP PowerShell で移す"], ["group", R.hr, "役割とグループ", "役割リストを直すと、グループは F9 が自動で合わせる"]];
    sup.forEach(([k, c, h, d], i) => {
      const x = 0.45 + i * 3.15;
      box(s, x, 4.65, 2.95, 1.5, "FFFFFF", { line: c, lw: 1.25, shadow: true });
      icon(s, k, x + 0.15, 4.77, 0.5, c);
      T(s, h, { x: x + 0.75, y: 4.77, w: 2.15, h: 0.5, fontSize: 11, bold: true, color: c, valign: "middle" });
      T(s, d, { x: x + 0.15, y: 5.32, w: 2.7, h: 0.8, fontSize: 9.5 });
    });
    legend(s, 6.35, ["manual", "screen", "auto", "view", "mail"], 0.45);
    T(s, "各歩の中身は次のページから、同じ型 (誰が → 手作業 → 自動 → 残るデータ → 知らせる) で描く", { x: 0.45, y: 6.75, w: 12.45, h: 0.3, fontSize: 10.5, color: C.accent1, bold: true });
  }

  /* ============================================================ ③〜⑧ */
  pres.addSection({ title: "③〜⑧ の流れ" });
  stepSlide({
    sec: "③〜⑧ の流れ", title: "③ 本人が申請する", who: { icon: "user", name: "本人", color: R.app }, screen: "画面 A\n申請と条件確認", whoNote: "氏名とアカウントは自動。社員番号・所属部署・希望部署・規程パターン・日数は本人が入れる",
    manual: ["社員番号を入れる (数字 6 桁)", "所属部署と、希望部署 (募集ありの部署から複数可) を選ぶ", "規程パターン・希望勤務日数を入れる", "資格・スキル・自己PR・希望賃金・健康・家庭・連絡先 (任意)", "「申請する」を押す"], manualNote: "必須がそろうまで押せない",
    flow: "F1 申請の受付", auto: ["呼んだ人のアカウントを取り、進行中の申請が無いか確かめる", "社員番号の桁・部署・規程・日数を検証", "申請リストに書く (状態 = 審査待ち)。非表示項目の既定を審査メモに", "本人だけ読めるように行の権限を付ける", "監査ログに残す"],
    lists: [{ name: "申請", h: 2.6, cols: "本人の全項目 / 状態\n\n本人は自分の行だけ。部署はこのリストを開けない", roles: ["app", "hr"], labels: { app: "本人の行" } }, { name: "審査メモ", h: 1.75, cols: "非表示項目の既定 (働き方支援だけ)", roles: ["hr"] }],
    notify: [{ text: "本人へ: 受付", color: R.app }, { text: "働き方支援へ: 新しい申請", color: R.hr }],
    foot: "差戻しのときは同じ画面に理由が出て、直して「再提出する」(同じ行を更新・状態 = 審査待ち)",
  });
  stepSlide({
    sec: "③〜⑧ の流れ", title: "④ 働き方支援が審査し、部署に見せる項目を決めて公開する", who: { icon: "hr", name: "働き方支援", color: R.hr }, screen: "画面 C\n審査と条件", whoNote: "「審査待ち」の申請を選ぶ",
    manual: ["全項目を目で確かめる", "部署に非表示にする項目を付け外しする (既定: 社員番号・賃金・健康・家庭・連絡先)", "「部署に見える内容」と応募条件のチェック (希望部署の募集と照合) を見る", "「公開」か「差戻し (理由)」を押す"], manualNote: "判断は人。表示はフローと画面が助ける",
    flow: "F2 審査結果の反映", auto: ["呼んだ人が働き方支援か、状態が合うか確かめる", "非表示にする項目を審査メモに保存", "希望部署ごとに、公開してよい項目だけの写しを作る", "写しの行に、その部署のグループだけ閲覧を付ける", "状態 = 部署判断待ち。監査ログに残す", "差戻し: 写しは作らず 状態 = 差戻し"],
    lists: [{ name: "部署向け写し", h: 2.6, cols: "公開された項目の値だけ (部署ごと 1 行)。版は残さない。採用可否はこの行に入る", roles: ["dept", "hr"], labels: { dept: "公開先の部署" } }, { name: "審査メモ", h: 1.75, cols: "非表示項目・チェック結果 (働き方支援だけ)", roles: ["hr"] }],
    notify: [{ text: "受入担当へ: 公開 (部署ごと)", color: R.dept }, { text: "本人へ: 差戻し (理由はアプリ)", color: R.app }],
    foot: "非表示にした項目は、部署の写しに欄ごと無い。あとで変えたら「再公開」で未判断の部署の写しに入れ直す",
  });
  stepSlide({
    sec: "③〜⑧ の流れ", title: "⑤ 受入部署が採用可否を入れる", who: { icon: "users", name: "受入部署", color: R.dept }, screen: "画面 B\n募集と採用判断", whoNote: "自部署に公開された申請だけ出る",
    manual: ["公開された申請の内容 (公開項目だけ) を見る", "自部署の募集 (応募条件) と見比べる", "採用可なら対象の募集 (職種) を選ぶ。コメントを入れる (採用否は理由が必須)", "「採用可」か「採用否」を押す"], manualNote: "判断済みの行はボタンが押せない",
    flow: "F4 部署の採用可否の記録", auto: ["呼んだ人の部署を役割リストで決める", "その部署に公開され、未判断の写しが 1 件だけあるか確かめる", "写しに 採用可否・対象の募集・判断者・日時・コメント を書く", "採用否: その写しを閉じる (値を消し、閲覧を外す)", "申請の状態: 採用可が 1 つでも → 条件作成待ち / 全部署が否 → 不採用", "監査ログに残す"],
    lists: [{ name: "部署向け写し", h: 2.2, cols: "採用可否・対象の募集・判断者・判断日時・コメント", roles: ["dept", "hr"], labels: { dept: "自部署の行" } }, { name: "申請", h: 2.15, cols: "状態 = 条件作成待ち / 不採用 / 部署判断待ちのまま", roles: ["app", "hr"], labels: { app: "本人の行" } }],
    notify: [{ text: "働き方支援へ: 部署の判断", color: R.hr }, { text: "本人へ: 不採用のとき", color: R.app }],
    foot: "希望部署が 2 つなら、どちらかが採用可で次へ進む (未回答の部署が残っていてもよい)。採用否の部署からは見えなくなる",
  });
  stepSlide({
    sec: "③〜⑧ の流れ", title: "⑥ 働き方支援が確かめ、受入部署を決めて条件確認の依頼に変える", who: { icon: "hr", name: "働き方支援", color: R.hr }, screen: "画面 C\n審査と条件", whoNote: "「条件作成待ち」または「条件見直し」の申請",
    manual: ["部署ごとの判断・コメントを見る", "採用可が複数なら受入部署を 1 つ決める (初回)", "雇用条件 (日数・時間・月額・期間・業務・勤務地・開始日) を入れる", "(2 回目以降) 本人の否認理由を見て直す。「条件確認を依頼」を押す"], manualNote: "版は自動で 1 つ増える",
    flow: "F5 条件確認の依頼", auto: ["呼んだ人が働き方支援か、状態が合うか確かめる", "受入部署が採用可の部署か確かめ、申請に書く", "初回: 受入部署以外の写しを閉じる (他部署で決定)", "条件履歴に新しい版 (版 n+1) を作り、本人だけ読めるように権限を付ける", "状態 = 本人確認待ち。監査ログに残す"],
    lists: [{ name: "条件履歴", h: 2.6, cols: "版 / 受入部署 / 週日数 / 時間 / 月額 / 期間 / 業務 / 勤務地 / 開始日 / 提示者・提示日時 / 本人の回答 (提示中)\n前の版はそのまま残る", roles: ["app", "hr"], labels: { app: "本人の行" } }, { name: "部署向け写し", h: 1.75, cols: "受入部署以外: 他部署で決定 (閲覧を外す)", roles: ["hr"] }],
    notify: [{ text: "本人へ: 条件の確認依頼 (内容はアプリ)", color: R.app }],
    foot: "部署には条件・賃金は見えない (条件履歴は本人と働き方支援だけ)。回答前に直したいときは「取消して作り直す」(取消も版として残る)",
  });
  stepSlide({
    sec: "③〜⑧ の流れ", title: "⑦ 本人が条件を確かめ、諾否を選ぶ", who: { icon: "user", name: "本人", color: R.app }, screen: "画面 A\n申請と条件確認", whoNote: "最新の版だけに 承諾 / 否認 が出る (過去の版は閲覧だけ)",
    manual: ["届いた条件 (最新の版) を読む", "承諾するか、否認して理由を書く", "「承諾する」か「否認する」を押す"], manualNote: "否認は理由が必須",
    flow: "F6 本人の諾否の記録", auto: ["呼んだ人が申請者本人か確かめる", "その版が最新で提示中か確かめる (二重回答・古い版への回答を断る)", "版の行に 回答・回答日時・否認理由 を書く", "状態を 合意 / 条件見直し に更新", "監査ログに残す"],
    lists: [{ name: "条件履歴", h: 4.5, cols: "版 n: 本人の回答 = 承諾 / 否認、回答日時、否認理由\n\n版 1・版 2・… と往復がすべて残る。合意 = 最新の版を承諾した時点", roles: ["app", "hr"], labels: { app: "本人の行" } }],
    notify: [{ text: "働き方支援へ: 本人の回答", color: R.hr }],
    foot: "否認なら ⑥ に戻り、働き方支援が次の版を出す。何度往復しても版ごとに記録が残る (次のページ)。会社側で打ち切るときは取下げ (理由区分: 条件不一致)",
  });
  {
    const s = content("⑥⑦ の往復 — 版ごとに記録が残る", "③〜⑧ の流れ");
    const rounds = [["版 1", "週 4 日・月額 228,000 円", "否認 (9/16)「週 3 日を希望」", "ng"], ["版 2", "週 3 日・月額 216,000 円", "取消 (9/17) 働き方支援が入力ミスで作り直し", "cancel"], ["版 3", "週 3 日・月額 216,000 円・5/1 開始", "承諾 (9/22)", "ok"]];
    actor(s, 0.9, 1.55, "hr", "働き方支援", R.hr, 0.7); T(s, "画面 C で条件を入れる", { x: 0.3, y: 2.55, w: 1.9, h: 0.5, fontSize: 9.5, color: MUTED, align: "center" });
    actor(s, 11.7, 1.55, "user", "本人", R.app, 0.7); T(s, "画面 A で諾否を答える", { x: 11.1, y: 2.55, w: 1.9, h: 0.5, fontSize: 9.5, color: MUTED, align: "center" });
    rounds.forEach(([v, cond, ans, kind], i) => {
      const y = 1.4 + i * 1.45;
      arrow(s, 2.3, y + 0.35, 10.9, y + 0.35, R.hr, { w: 2.5 });
      box(s, 3.0, y + 0.0, 4.2, 0.7, "FFFFFF", { line: R.hr, lw: 1.25, shadow: true });
      chip(s, 3.1, y + 0.2, v, R.hr, 0.8, 0.3, 10.5);
      T(s, "F5 条件を提示: " + cond, { x: 4.0, y, w: 3.1, h: 0.7, fontSize: 10, valign: "middle" });
      mark(s, 2.45, y + 0.05, "manual", 0.3);
      const col = kind === "ok" ? "2E7D32" : kind === "ng" ? HEX.accent6 : "8A9AA0";
      if (kind === "ng") arrow(s, 10.9, y + 1.05, 2.3, y + 1.05, HEX.accent6, { w: 2.5 });
      if (kind === "ok") arrow(s, 10.9, y + 1.05, 2.3, y + 1.05, "2E7D32", { w: 2.5 });
      if (kind === "cancel") arrow(s, 2.6, y + 1.05, 2.6, y + 1.42, "8A9AA0", { w: 2 });
      box(s, kind === "cancel" ? 3.0 : 7.6, y + 0.7, kind === "cancel" ? 4.2 : 3.2, 0.7, kind === "ok" ? "E6F4EA" : kind === "ng" ? "FDECEA" : "F1F3F4", { line: col, lw: 1.25, shadow: true });
      T(s, (kind === "cancel" ? "F5 " : "F6 本人の回答: ") + ans, { x: kind === "cancel" ? 3.1 : 7.7, y: y + 0.7, w: kind === "cancel" ? 4.05 : 3.05, h: 0.7, fontSize: 10, valign: "middle", color: col, bold: true });
      mark(s, kind === "cancel" ? 2.45 : 11.0, y + 0.75, "manual", 0.3);
    });
    listCard(s, 3.0, 5.85, 7.8, 1.1, "条件履歴 (3 行 = 3 版)", "版 1 否認 (理由) / 版 2 取消 / 版 3 承諾 — それぞれ 受入部署・提示者・提示日時・回答・回答日時 つき。消さない", ["app", "hr"], { app: "本人の行" });
    T(s, "合意の証跡は条件履歴そのもの (版・日時・回答)。電子署名は使わない (別契約のため)", { x: 0.45, y: 5.55, w: 2.4, h: 1.4, fontSize: 10, bold: true, color: C.accent1 });
  }
  stepSlide({
    sec: "③〜⑧ の流れ", title: "⑧ 合意したら契約書を作る", who: { icon: "hr", name: "働き方支援", color: R.hr }, screen: "画面 C\n審査と条件", whoNote: "状態が「合意」の申請",
    manual: ["合意した版の条件を確かめる", "「契約書を作成」を押す", "できた PDF を印刷し、押印して本人に渡す (今までどおり)"], manualNote: "署名・押印は今の手段のまま",
    flow: "F7 契約書の作成", auto: ["呼んだ人が働き方支援か、状態が合意か確かめる", "ひな形 (HTML) に条件・氏名・社員番号・所属・受入部署を差し込む", "OneDrive の変換で PDF にし、途中のファイルは消す", "契約書ライブラリに置き、本人だけ読めるように権限を付ける", "受入部署の写しを閉じる (終了)。状態 = 契約書発行済。監査ログに残す"],
    lists: [{ name: "契約書 (ライブラリ)", h: 2.2, cols: "再雇用契約書_申請ID_版.pdf", roles: ["app", "hr"], labels: { app: "本人の分" } }, { name: "申請", h: 2.15, cols: "状態 = 契約書発行済 (終了)。部署に見える写しは 0 件", roles: ["app", "hr"], labels: { app: "本人の行" } }],
    notify: [{ text: "本人へ: 契約書ができました", color: R.app }, { text: "働き方支援へ: 控え", color: R.hr }],
    foot: "本人は画面 A から PDF を開ける。部署には契約書は見えない",
  });

  /* ============================================================ 補足 */
  pres.addSection({ title: "補足" });
  stepSlide({
    sec: "補足", title: "補足 1 (⓪): 受入部署が募集 (応募条件) を入れ、④ で照らし合わせる", who: { icon: "users", name: "受入部署", color: R.dept }, screen: "画面 B\n募集と採用判断", whoNote: "部署は選ばない (役割リストの部署で決まる)",
    manual: ["職種・業務内容・勤務地を入れる", "受入れ可能な規程パターン・週の日数 (下限〜上限) を入れる", "人数・受入開始日・募集状態を入れる", "「登録する」「更新する」を押す"], manualNote: "募集は職種ごとに何件でも",
    flow: "F3 募集の登録・更新", auto: ["呼んだ人の部署を役割リストで決める", "規程パターンと日数の範囲を検証", "募集リストに自部署の行として書く", "自部署のグループだけ閲覧を付ける", "部署マスターに「募集あり」を付ける", "監査ログに残す"],
    lists: [{ name: "部署募集", h: 2.6, cols: "部署 / 職種 / 業務内容 / 勤務地 / 規程パターン / 週日数 / 必要なスキル / 人数 / 受入開始日 / 募集状態", roles: ["dept", "hr"], labels: { dept: "自部署の行" } }, { name: "部署マスター", h: 1.75, cols: "募集あり = はい → 本人が希望部署に選べる", roles: ["app", "dept", "hr"], labels: { app: "本人", dept: "部署" } }],
    notify: [{ text: "働き方支援へ: 新しい募集", color: R.hr }],
    foot: "本人は募集の中身を見ない (募集ありの部署から希望部署を選ぶだけ)。他部署の募集は見えない",
  });
  {
    const s = content("補足 2: マスターの CSV 取り込み (部署・役割・規程)", "補足");
    const st = [["manual", MAN, "CSV を用意する", "部署マスター_ / 役割_ / 規程パターン_ の名前で、設計の列名どおりに (UTF-8・値にカンマや改行を含めない)", "働き方支援"], ["manual", MAN, "「取込」フォルダーに置く", "CSV 取込ライブラリの取込フォルダーにファイルを置く (画面は無い)", "働き方支援"], ["auto", PA, "F8 が取り込む", "名前で取込先を決め、1 行ずつキーで探して更新・作成。エラー行は飛ばす。CSV は消す", "自動"], ["auto", PA, "結果を書く・知らせる", "取込結果_日時.txt (行番号・キー・理由だけ) を「結果」フォルダーに置き、メールする", "自動"], ["manual", MAN, "結果を確かめる", "エラーがあれば CSV を直して置き直す (再取り込み)", "働き方支援"]];
    st.forEach(([k, c, h, d, who], i) => {
      const x = 0.45 + i * 2.52;
      box(s, x, 1.4, 2.35, 2.9, "FFFFFF", { line: c, lw: 1.5, shadow: true });
      mark(s, x + 0.85, 1.55, k, 0.65);
      T(s, h, { x: x + 0.1, y: 2.3, w: 2.15, h: 0.45, fontSize: 12.5, bold: true, align: "center", color: c });
      T(s, d, { x: x + 0.1, y: 2.75, w: 2.15, h: 1.2, fontSize: 9.5, align: "center" });
      chip(s, x + 0.55, 3.95, who, k === "manual" ? R.hr : PA, 1.25, 0.28, 9.5);
      if (i < 4) arrow(s, x + 2.35, 2.85, x + 2.52, 2.85);
    });
    box(s, 0.45, 4.6, 12.45, 2.2, HEX.lt2);
    T(s, "決めごと", { x: 0.65, y: 4.7, w: 5, h: 0.35, fontSize: 13, bold: true, color: C.accent1 });
    T(s, [
      { text: "F8 で取り込むのはマスター 3 種だけ。1 ファイル 1,000 行・1 日 1 ファイルまで (フロー用アカウントの要求の上限 1 日 6,000 の内側)", options: { bullet: true, breakLine: true } },
      { text: "自由記述を含む移行データ (申請・条件履歴・募集) は、カンマや改行で列がずれるので PnP PowerShell で取り込む (次のページ)", options: { bullet: true, breakLine: true } },
      { text: "役割の CSV を取り込むと、グループは F9 が自動で合わせる。少量ならリストを直接直してもよい", options: { bullet: true } },
    ], { x: 0.65, y: 5.1, w: 12.1, h: 1.6, fontSize: 11.5, paraSpaceAfter: 6 });
  }
  {
    const s = content("補足 3: AppSuite からの移行 (PnP PowerShell)", "補足");
    const st = [["manual", R.hr, "書き出す・対応表を作る", "AppSuite から申請・条件履歴・募集を CSV に書き出し、設計の列名に合わせる。申請者の M365 アカウントを対応表で埋める", "働き方支援"], ["manual", R.hr, "取り込む", "フロー用アカウントの保持者 (働き方支援の責任者) が PnP PowerShell で取り込む。IT 管理者はデータに触れない", "責任者"], ["auto", PA, "本人の閲覧が付く", "アカウントがある行は本人だけ読める。無い行は働き方支援だけが見る参照データ", "スクリプト"], ["manual", R.hr, "進行中は申請し直す", "移すのは完了した記録だけ。切替日に進行中の案件は本人が新システムで申請し直す (働き方支援が案内)。以降、新しい申請は新システムだけ", "働き方支援"]];
    st.forEach(([k, c, h, d, who], i) => {
      const x = 0.45 + i * 3.15;
      box(s, x, 1.4, 2.95, 3.0, "FFFFFF", { line: c, lw: 1.5, shadow: true });
      mark(s, x + 1.15, 1.55, k, 0.65);
      T(s, h, { x: x + 0.1, y: 2.3, w: 2.75, h: 0.45, fontSize: 12.5, bold: true, align: "center", color: c });
      T(s, d, { x: x + 0.1, y: 2.78, w: 2.75, h: 1.2, fontSize: 10, align: "center" });
      chip(s, x + 0.65, 4.0, who, k === "manual" ? R.hr : PA, 1.65, 0.28, 9.5);
      if (i < 3) arrow(s, x + 2.95, 2.9, x + 3.15, 2.9);
    });
    box(s, 0.45, 4.7, 12.45, 2.1, "FBE9E0");
    T(s, "本人と結び付ける決めごと", { x: 0.65, y: 4.8, w: 6, h: 0.35, fontSize: 13, bold: true, color: C.accent2 });
    T(s, "Entra ID に社員番号が無いので、AppSuite の申請者と M365 アカウントは働き方支援が対応表で結び付ける (手作業)。人が手で行の権限を付けることはせず、スクリプトが対応表から付ける。対応が無い行は本人には見せず、移行元ID で AppSuite の記録と突き合わせる", { x: 0.65, y: 5.2, w: 12.1, h: 1.5, fontSize: 12 });
  }
  {
    const s = content("補足 4: 役割の登録とグループ (手で直すのは 1 か所)", "補足");
    const st = [["manual", R.hr, "役割リストを直す", "受入担当・働き方支援の追加・異動・退職を役割リストに書く (有効 = いいえ で外す)。CSV でも可", "働き方支援"], ["auto", PA, "F9 がグループを合わせる", "役割リストの変更のたび + 毎日 1 回、働き方支援グループと部署ごとのグループのメンバーを足す・外す。部署が増えたらグループも作る", "自動"], ["view", "7D8E94", "見える範囲が変わる", "外した人は、その部署の募集・写しがすぐ見えなくなる (行に付けているのは人ではなくグループ)", "SharePoint"], ["auto", PA, "記録と通知", "誰を足した・外したかを監査ログに残し、働き方支援にメール", "自動"]];
    st.forEach(([k, c, h, d, who], i) => {
      const x = 0.45 + i * 3.15;
      box(s, x, 1.4, 2.95, 3.0, "FFFFFF", { line: c, lw: 1.5, shadow: true });
      mark(s, x + 1.15, 1.55, k, 0.65);
      T(s, h, { x: x + 0.1, y: 2.3, w: 2.75, h: 0.45, fontSize: 12.5, bold: true, align: "center", color: c });
      T(s, d, { x: x + 0.1, y: 2.78, w: 2.75, h: 1.2, fontSize: 10, align: "center" });
      chip(s, x + 0.65, 4.0, who, k === "manual" ? R.hr : k === "view" ? "7D8E94" : PA, 1.65, 0.28, 9.5);
      if (i < 3) arrow(s, x + 2.95, 2.9, x + 3.15, 2.9);
    });
    box(s, 0.45, 4.7, 12.45, 2.1, HEX.lt2);
    T(s, "なぜ 1 か所にするか", { x: 0.65, y: 4.8, w: 6, h: 0.35, fontSize: 13, bold: true, color: C.accent1 });
    T(s, "役割リスト (フローが操作を許す相手) と SharePoint グループ (行を読める相手) を別々に手で直すと、片方だけ直して「操作はできるのに見えない」「見えるのに操作が断られる」「異動した人に見え続ける」が起きる。正本を役割リストに 1 つにし、グループはフローが合わせる", { x: 0.65, y: 5.2, w: 12.1, h: 1.5, fontSize: 12 });
  }

  /* ============================================================ まとめ */
  pres.addSection({ title: "まとめ" });
  {
    const s = content("1 件の申請が流れる順番と、分かれ道", "まとめ");
    const st = [["審査待ち", R.app, "③ 本人が申請", "A"], ["部署判断待ち", R.hr, "④ 働き方支援が公開", "C"], ["条件作成待ち", R.dept, "⑤ 部署が採用可", "B"], ["本人確認待ち", R.hr, "⑥ 受入部署を決め条件を提示", "C"], ["合意", R.app, "⑦ 本人が承諾", "A"], ["契約書発行済", R.hr, "⑧ 契約書を作成", "C"]];
    const w = 2.0;
    st.forEach(([n, c, who, sc], i) => {
      const x = 0.45 + i * (w + 0.09);
      s.addShape(pres.shapes.CHEVRON, { x, y: 1.5, w, h: 0.85, fill: { color: c }, line: { type: "none" }, objectName: nm("ch") });
      T(s, n, { x: x + 0.25, y: 1.5, w: w - 0.45, h: 0.85, fontSize: 11, bold: true, color: "FFFFFF", align: "center", valign: "middle" });
      T(s, who, { x, y: 2.45, w, h: 0.5, fontSize: 10.5, align: "center" });
      mark(s, x + w / 2 - 0.5, 3.0, "manual", 0.3); mark(s, x + w / 2 - 0.1, 3.0, "screen", 0.3); mark(s, x + w / 2 + 0.3, 3.0, "auto", 0.3);
      T(s, "画面 " + sc, { x, y: 3.35, w, h: 0.3, fontSize: 10, align: "center", color: APP, bold: true });
    });
    T(s, "分かれ道", { x: 0.45, y: 3.9, w: 3, h: 0.35, fontSize: 13, bold: true, color: C.accent2 });
    const br = [["差戻し", "④ で応募条件に合わないときなど (公開後でも)。本人が直して再提出 → 審査待ちへ"], ["不採用", "⑤ で希望部署がすべて採用否のとき (終了)。再び希望するときは働き方支援が差戻しで再提出に戻す"], ["条件見直し", "⑦ で本人が否認したとき。⑥ に戻り次の版を出す (何度でも)。会社側で打ち切るときは取下げ"], ["取下げ", "本人の希望 / 条件不一致。働き方支援が止める (契約書発行済以外のどの状態からも)"]];
    br.forEach(([h, d], i) => {
      const x = 0.45 + (i % 2) * 6.25, y = 4.35 + Math.floor(i / 2) * 0.95;
      chip(s, x, y + 0.15, h, i === 3 ? "8A9AA0" : HEX.accent6, 1.7, 0.36, 11);
      T(s, d, { x: x + 1.85, y, w: 4.3, h: 0.75, fontSize: 11, valign: "middle" });
    });
    T(s, "状態は申請の 1 列で持ち (11 個)、どの変化もフローが書いて監査ログに残す。終了状態では部署に見える写しは 0 件", { x: 0.45, y: 6.3, w: 12.45, h: 0.35, fontSize: 11, color: MUTED });
    legend(s, 6.65, ["manual", "screen", "auto"], 0.45);
  }
  {
    const s = content("誰が何を見られるか (SharePoint の権限で決まる)", "まとめ");
    const roles = [["本人", R.app, "user"], ["受入部署", R.dept, "users"], ["働き方支援", R.hr, "hr"]];
    const rows = [["申請 (全項目・状態)", "自分の申請だけ", "見えない (写しだけ)", "すべて"], ["部署向け写し (公開項目・採用可否)", "見えない", "自部署に公開中の分だけ", "すべて"], ["条件履歴 (条件・諾否)", "自分の分だけ", "見えない", "すべて"], ["部署募集", "見えない (募集ありの部署名だけ)", "自部署の分だけ", "すべて"], ["審査メモ (非表示項目・メモ)", "見えない", "見えない", "見る・直す"], ["契約書 (PDF)", "自分の分だけ", "見えない", "すべて"], ["部署・役割・規程 (選択肢)", "見られる", "見られる", "見る・直す"], ["公開項目設定・CSV 取込", "見えない", "見えない", "見る・直す"], ["監査ログ", "見えない", "見えない", "見られる (書くのはフロー)"]];
    const cx0 = 3.6, cw = 3.1;
    roles.forEach(([n, c, k], j) => { icon(s, k, cx0 + j * cw + (cw - 0.55) / 2, 1.15, 0.55, c); T(s, n, { x: cx0 + j * cw, y: 1.72, w: cw, h: 0.3, fontSize: 11.5, bold: true, align: "center", color: c }); });
    rows.forEach((r, i) => {
      const y = 2.15 + i * 0.47;
      box(s, 0.45, y, 12.45, 0.42, i % 2 ? "FFFFFF" : HEX.lt2, { square: true });
      T(s, r[0], { x: 0.6, y, w: 2.95, h: 0.42, fontSize: 11, bold: true, valign: "middle" });
      r.slice(1).forEach((v, j) => { const bad = v.startsWith("見えない"); T(s, v, { x: cx0 + j * cw, y, w: cw, h: 0.42, fontSize: 10.5, align: "center", valign: "middle", color: bad ? "9AA8AD" : roles[j][1], bold: !bad }); });
    });
    T(s, "「見えない」はリストを直接開いても出ない (行が無い / 開けない)。画面で隠しているのではない。本人・部署はどのリストにも書けない (書くのはフロー)", { x: 0.45, y: 6.45, w: 12.45, h: 0.5, fontSize: 11.5, bold: true, color: C.accent1 });
  }
  {
    const s = content("役割ごとの手作業 (自動でないこと)", "まとめ");
    const groups = [["本人", R.app, "user", ["本人"]], ["受入部署", R.dept, "users", ["受入部署"]], ["働き方支援", R.hr, "hr", ["働き方支援", "働き方支援 (責任者)"]], ["管理者", R.admin, "admin", ["管理者"]]];
    groups.forEach(([who, c, k, keys], j) => {
      const x = 0.45 + j * 3.15;
      const items = D.MANUAL.filter((m) => keys.includes(m[0]));
      box(s, x, 1.55, 2.95, 5.4, "FFFFFF", { line: c, lw: 1.5, shadow: true });
      icon(s, k, x + 0.15, 1.67, 0.5, c);
      T(s, who, { x: x + 0.75, y: 1.67, w: 2.1, h: 0.5, fontSize: 14, bold: true, color: c, valign: "middle" });
      const gap = Math.min(0.62, 4.55 / Math.max(items.length, 1));
      items.forEach(([, what, when], i) => { mark(s, x + 0.15, 2.3 + i * gap, "manual", 0.26); T(s, `${["運用", "構築", "移行", "随時", "補足"].includes(when) ? "" : when + " "}${what}`, { x: x + 0.48, y: 2.25 + i * gap, w: 2.37, h: gap - 0.02, fontSize: items.length > 8 ? 8.5 : 9.5, valign: "middle" }); });
    });
    T(s, "権限を付ける・外す、グループを直す、記録する、知らせる、写しを作る・閉じる は人がしない (フローがする)", { x: 0.45, y: 1.12, w: 12.45, h: 0.35, fontSize: 11, bold: true, color: C.accent1 });
  }

  await pres.writeFile({ fileName: OUT });
  await applyTheme(OUT, THEME);
  console.log("written", OUT);
})().catch((e) => { console.error(e); process.exit(1); });
