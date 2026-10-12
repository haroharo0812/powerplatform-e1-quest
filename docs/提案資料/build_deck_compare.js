// Power Apps と Forms の違い — 今後の変更のしやすさと、働き方支援担当が仕様を統制しやすいか
const { make, THEME } = require("./deck_common");
const { applyTheme } = require(process.env.SKILL_DIR + "/scripts/apply_theme.js");
const OUT = process.argv[2] || "deck4.pptx";

(async () => {
  const { pres, C, H, HEX, R, TOOL, MUTED } = await make({ title: "Power Apps と Forms の違い", subject: "変更のしやすさと仕様の統制", footer: "Power Apps と Forms の違い (再雇用支援・検討用)" });
  const { T, box, icon, arrow, chip, actor, content, section, table, num } = H;
  const F = TOOL.forms, P = TOOL.papps, W = R.hr, A = R.admin, OK = "2E7D32", MID = "B88A10", NG = HEX.accent6;

  // 2 列の比べ (左 Forms・右 Power Apps)
  function twoCols(s, y, h) {
    box(s, 0.45, y, 6.1, h, "F3F7F4");
    box(s, 6.8, y, 6.1, h, "F7EEF5");
    icon(s, "forms", 0.65, y + 0.15, 0.55, F);
    T(s, "Forms", { x: 1.3, y: y + 0.15, w: 4, h: 0.55, fontSize: 18, bold: true, color: F, valign: "middle" });
    icon(s, "app", 7.0, y + 0.15, 0.55, P);
    T(s, "Power Apps", { x: 7.65, y: y + 0.15, w: 4, h: 0.55, fontSize: 18, bold: true, color: P, valign: "middle" });
  }
  // 手順の列 (誰がやるかのアイコン付き)
  function steps(s, x, y, items, w = 5.7) {
    items.forEach(([who, text, warn], i) => {
      const yy = y + i * 0.78;
      const ic = { w: ["hr", W], a: ["admin", A], "!": ["warn", NG], "+": ["ok", OK] }[who];
      icon(s, ic[0], x, yy, 0.5, ic[1]);
      box(s, x + 0.62, yy - 0.02, w - 0.62, 0.62, warn ? "FDECEA" : "FFFFFF", { line: warn ? NG : "C9D6D9" });
      T(s, text, { x: x + 0.75, y: yy - 0.02, w: w - 0.85, h: 0.62, fontSize: 12, valign: "middle", color: warn ? NG : HEX.dk1, bold: !!warn });
    });
  }
  function legendWho(s, y) {
    icon(s, "hr", 0.45, y, 0.34, W); T(s, "働き方支援担当が自分で", { x: 0.85, y, w: 2.6, h: 0.34, fontSize: 11, valign: "middle" });
    icon(s, "admin", 3.4, y, 0.34, A); T(s, "管理者・ベンダーに頼む", { x: 3.8, y, w: 2.6, h: 0.34, fontSize: 11, valign: "middle" });
    icon(s, "warn", 6.35, y, 0.34, NG); T(s, "起きやすい事故", { x: 6.75, y, w: 2.0, h: 0.34, fontSize: 11, valign: "middle" });
    icon(s, "ok", 8.75, y, 0.34, OK); T(s, "仕組みで防げること", { x: 9.15, y, w: 2.4, h: 0.34, fontSize: 11, valign: "middle" });
  }

  pres.addSection({ title: "図解" });
  {
    const s = pres.addSlide({ masterName: "TITLE", sectionTitle: "図解" });
    s.addText("Power Apps と Forms の違い", { placeholder: "title" });
    s.addText("今後の変更のしやすさと、働き方支援担当が仕様を統制しやすいか\n再雇用支援の入力画面をどちらで作るかを決めるための資料 / 2026-10-12 検討用", { placeholder: "body" });
  }
  // 2. ひと目で
  {
    const s = content("ひと目で: 最初の手軽さと、あとからの統制のしやすさ", "図解");
    twoCols(s, 1.25, 4.6);
    const fl = [["rocket", OK, "最初は早く安く作れる", "フォームを作るだけ。画面の作り込みが要らない"],
      ["edit", OK, "文言は自分ですぐ直せる", "説明・質問の言い回しはその場で直せる"],
      ["warn", NG, "仕様が 3 か所に分かれる", "質問は Forms、選択肢は Forms とリスト、細かい確認はフロー"]];
    const pl = [["gear", MID, "最初は作る手間がかかる", "画面と式を作る (ベンダーの作業が増える)"],
      ["list", OK, "選択肢・規程はリスト 1 か所", "規程パターンの行を足すと画面に出る"],
      ["history", OK, "発行するまで出ない・戻せる", "直しても発行前に確かめられ、前の版に戻せる"]];
    [[fl, 0.65], [pl, 7.0]].forEach(([items, x]) => items.forEach(([k, c, h, d], i) => {
      const y = 2.15 + i * 1.2;
      icon(s, k, x, y, 0.62, c);
      T(s, h, { x: x + 0.8, y: y - 0.05, w: 4.9, h: 0.4, fontSize: 15, bold: true, color: c });
      T(s, d, { x: x + 0.8, y: y + 0.35, w: 4.9, h: 0.5, fontSize: 12, color: HEX.dk1 });
    }));
    box(s, 0.45, 6.05, 12.45, 0.85, HEX.lt2);
    T(s, "変わりやすいもの (規程パターン・選択肢・文言・部署に見せる項目) をリストに出しておくと、働き方支援担当がリストで統制できる。リストを画面に直接つなげられるのは Power Apps だけ", { x: 0.65, y: 6.05, w: 12.1, h: 0.85, fontSize: 13, bold: true, color: C.accent1, valign: "middle" });
  }
  // 2b. 作るものの数
  {
    const s = content("作るものの数 (画面の数)", "図解");
    const rows = [["app", P, "Power Apps の画面", "0", "3"], ["forms", F, "Forms", "2", "0"], ["list", TOOL.list, "リストのビュー (働き方支援)", "5", "なし"], ["pa", TOOL.pa, "Power Automate のフロー", "8", "10"],
      ["list", TOOL.list, "SharePoint リスト + ライブラリ", "12+3", "12+3"], ["shield", NG, "行ごとの権限を付けるリスト", "1", "7"], ["clock", R.hr, "働き方支援担当の手作業 (年・目安)", "約 54 時間", "約 37 時間"]];
    T(s, "Forms 版", { x: 6.6, y: 1.2, w: 2.9, h: 0.45, fontSize: 16, bold: true, color: F, align: "center" });
    T(s, "Power Apps 版", { x: 9.7, y: 1.2, w: 3.1, h: 0.45, fontSize: 16, bold: true, color: P, align: "center" });
    rows.forEach(([k, c, n, f, a], i) => {
      const y = 1.75 + i * 0.68;
      box(s, 0.45, y, 12.45, 0.6, i % 2 ? "FFFFFF" : HEX.lt2, { square: true });
      icon(s, k, 0.6, y + 0.07, 0.46, c);
      T(s, n, { x: 1.2, y, w: 5.3, h: 0.6, fontSize: 14, bold: true, valign: "middle" });
      T(s, f, { x: 6.6, y, w: 2.9, h: 0.6, fontSize: 18, bold: true, color: F, align: "center", valign: "middle" });
      T(s, a, { x: 9.7, y, w: 3.1, h: 0.6, fontSize: 18, bold: true, color: P, align: "center", valign: "middle" });
    });
    T(s, "Power Apps 版: 画面 3 つで本人・部署が状況を見られ、手作業が減る。行の権限を付けるリストは増える (付けるのは自動)", { x: 0.45, y: 6.6, w: 12.45, h: 0.4, fontSize: 12, bold: true, color: C.accent1 });
  }
  // 3. 仕様がどこにあるか
  {
    const s = content("仕様がどこにあるか", "図解");
    twoCols(s, 1.25, 5.0);
    // Forms 側
    const fb = [["forms", F, "Forms", "質問・必須・選択肢"], ["list", TOOL.list, "SharePoint リスト", "規程パターン・項目・公開項目"], ["pa", TOOL.pa, "Power Automate", "6 桁・範囲・本人かの確認"]];
    fb.forEach(([k, c, n, d], i) => {
      const y = 2.15 + i * 1.3;
      box(s, 0.8, y, 5.4, 1.0, "FFFFFF", { line: c, lw: 1.25, shadow: true });
      icon(s, k, 0.95, y + 0.2, 0.6, c);
      T(s, n, { x: 1.7, y: y + 0.1, w: 4.4, h: 0.4, fontSize: 14, bold: true, color: c });
      T(s, d, { x: 1.7, y: y + 0.5, w: 4.4, h: 0.4, fontSize: 12 });
    });
    arrow(s, 6.0, 2.85, 6.0, 3.3, NG, { dash: "dash", noHead: true });
    T(s, "選択肢が 2 か所", { x: 4.3, y: 2.95, w: 1.6, h: 0.3, fontSize: 10, bold: true, color: NG, align: "right" });
    arrow(s, 6.0, 4.15, 6.0, 4.6, NG, { dash: "dash", noHead: true });
    T(s, "確認は後から", { x: 4.3, y: 4.25, w: 1.6, h: 0.3, fontSize: 10, bold: true, color: NG, align: "right" });
    // Power Apps 側
    box(s, 7.15, 2.15, 5.4, 1.0, "FFFFFF", { line: P, lw: 1.25, shadow: true });
    icon(s, "app", 7.3, 2.35, 0.6, P);
    T(s, "Power Apps (画面)", { x: 8.05, y: 2.25, w: 4.4, h: 0.4, fontSize: 14, bold: true, color: P });
    T(s, "入力欄・その場の確認 (6 桁・範囲)", { x: 8.05, y: 2.65, w: 4.4, h: 0.4, fontSize: 12 });
    arrow(s, 9.85, 3.45, 9.85, 3.15, TOOL.list, { w: 2.5 });
    T(s, "画面がリストを読む", { x: 10.0, y: 3.17, w: 2.5, h: 0.3, fontSize: 10, bold: true, color: TOOL.list });
    box(s, 7.15, 3.45, 5.4, 1.0, "FFFFFF", { line: TOOL.list, lw: 1.25, shadow: true });
    icon(s, "list", 7.3, 3.65, 0.6, TOOL.list);
    T(s, "SharePoint リスト", { x: 8.05, y: 3.55, w: 4.4, h: 0.4, fontSize: 14, bold: true, color: TOOL.list });
    T(s, "選択肢・規程パターン・文言・公開項目 (1 か所)", { x: 8.05, y: 3.95, w: 4.4, h: 0.4, fontSize: 12 });
    box(s, 7.15, 4.75, 5.4, 1.0, "FFFFFF", { line: TOOL.pa, lw: 1.25, shadow: true });
    icon(s, "pa", 7.3, 4.95, 0.6, TOOL.pa);
    T(s, "Power Automate", { x: 8.05, y: 4.85, w: 4.4, h: 0.4, fontSize: 14, bold: true, color: TOOL.pa });
    T(s, "本人かの照合・書き込み・権限 (Forms 版と同じ)", { x: 8.05, y: 5.25, w: 4.4, h: 0.4, fontSize: 12 });
    T(s, "どちらも、書き込みと権限は Power Automate とリストで同じ。違うのは「入力欄と選択肢をどこで持つか」", { x: 0.45, y: 6.45, w: 12.45, h: 0.45, fontSize: 13, bold: true, color: C.accent2 });
  }
  // 4〜7. 変更の例
  function changeSlide(title, fItems, pItems, fFoot, pFoot) {
    const s = content(title, "図解");
    twoCols(s, 1.25, 4.95);
    steps(s, 0.7, 2.1, fItems, 5.65);
    steps(s, 7.05, 2.1, pItems, 5.65);
    T(s, fFoot, { x: 0.7, y: 5.55, w: 5.65, h: 0.6, fontSize: 12, bold: true, color: F });
    T(s, pFoot, { x: 7.05, y: 5.55, w: 5.65, h: 0.6, fontSize: 12, bold: true, color: P });
    legendWho(s, 6.5);
    return s;
  }
  changeSlide("変更の例 1: 規程パターンを 1 つ足す",
    [["w", "規程パターンのリストに行を足す"], ["w", "Forms の「規程パターン」の選択肢にも足す"], ["a", "週の日数の範囲が変わるなら、フローの確認も直す"], ["!", "片方を忘れると、選べない・照合エラーになる", true]],
    [["w", "規程パターンのリストに行を足す"], ["+", "画面のドロップダウンとスライダーの範囲に自動で出る"]],
    "直す場所: 2〜3 か所 (ずれると気づきにくい)", "直す場所: 1 か所 (働き方支援担当だけで済む)");
  changeSlide("変更の例 2: 申請の項目を 1 つ足す (例: 通勤の手段)",
    [["w", "Forms に質問を足す (すぐ公開される)"], ["a", "リストに列を足す"], ["a", "フローで、新しい質問の答えを列に入れる"], ["!", "質問だけ先に足すと、答えがリストに入らず捨てられる", true]],
    [["a", "リストに列を足す"], ["a", "画面に入力欄を置く (Power Apps Studio)"], ["a", "フローで受け取る値を足す"], ["+", "発行するまで利用者には出ないので、順番を守れる"]],
    "管理者の作業が要る。質問の追加だけが先走る危険", "管理者の作業が要る。全部そろえてから発行できる");
  changeSlide("変更の例 3: 説明文・言い回しを直す",
    [["w", "Forms の説明・質問の文をその場で直す"], ["!", "保存した時点で、回答中の人にも変わって出る", true]],
    [["w", "文言を設定のリストに出しておけば、リストを直すだけ"], ["a", "リストに出していない文は Studio で直して発行する"]],
    "いちばん手軽 (働き方支援担当だけで済む)", "設計しだい: 文言をリストに出しておくと手軽");
  changeSlide("変更の例 4: 入力の決まりを厳しくする (例: 週の日数)",
    [["w", "Forms でできるのは「必須」「数値かどうか」まで"], ["a", "規程ごとの範囲・6 桁はフローで後から確かめる"], ["!", "合わないと「照合エラー」→ 本人に後から連絡", true]],
    [["w", "規程パターンのリストの範囲を直す"], ["+", "画面のスライダーがその範囲しか選べなくなる (その場で)"]],
    "間違いは出した後に分かる (手戻りが出る)", "間違いはその場で防げる (手戻りが少ない)");
  // 8. 統制 1
  {
    const s = content("統制 1: 誰が変えられるか・変えたらすぐ出るか", "図解");
    twoCols(s, 1.25, 4.95);
    const rows = [
      [["link", F, "共同作業のリンクを持つ人は編集できる"], ["key", P, "編集できるのは共同所有者として登録した人だけ"]],
      [["warn", NG, "保存した瞬間に、公開中のフォームが変わる"], ["ok", OK, "保存しても発行するまで利用者には出ない"]],
      [["edit", MID, "対策: 所有者を働き方支援のグループにし、共同作業のリンクを配らない"], ["edit", MID, "対策: 共同所有者は働き方支援担当と管理者だけにする"]],
    ];
    rows.forEach(([l, r], i) => {
      const y = 2.15 + i * 1.25;
      [[l, 0.7], [r, 7.05]].forEach(([[k, c, t], x]) => {
        icon(s, k, x, y, 0.6, c);
        T(s, t, { x: x + 0.8, y, w: 4.85, h: 0.9, fontSize: 14, valign: "middle", bold: c === NG, color: c === NG ? NG : HEX.dk1 });
      });
    });
    T(s, "どちらも、フローとリストの権限 (誰が何を見られるか) は別に守られる。ここで比べているのは「入力欄の仕様」を誰が変えられるか", { x: 0.45, y: 6.4, w: 12.45, h: 0.5, fontSize: 12, bold: true, color: C.accent1 });
  }
  // 9. 統制 2
  {
    const s = content("統制 2: 前の形に戻せるか・記録が残るか", "図解");
    twoCols(s, 1.25, 4.95);
    const fl = [["undo", NG, "前の形に戻す機能は、公式の説明が見つからない (要確認)"], ["warn", NG, "質問を消すと、その質問の回答の集計も消えることがある"], ["edit", MID, "対策: 大きく変える前にフォームを複製しておく"]];
    const pl = [["history", OK, "アプリの版の履歴から戻せる (6 か月以内)"], ["key", MID, "戻せるのは所有者。戻した後に発行が要る"], ["edit", MID, "対策: 大きく変える前に版の名前を控える"]];
    [[fl, 0.7], [pl, 7.05]].forEach(([items, x]) => items.forEach(([k, c, t], i) => {
      const y = 2.15 + i * 1.25;
      icon(s, k, x, y, 0.6, c);
      T(s, t, { x: x + 0.8, y, w: 4.85, h: 0.9, fontSize: 14, valign: "middle", bold: c === NG, color: c === NG ? NG : HEX.dk1 });
    }));
    box(s, 0.45, 6.35, 12.45, 0.55, HEX.lt2);
    icon(s, "list", 0.6, 6.4, 0.45, TOOL.list);
    T(s, "どちらでも、リストに入った値は SharePoint の版の履歴と監査ログで追える", { x: 1.2, y: 6.35, w: 11.6, h: 0.55, fontSize: 12.5, bold: true, color: C.accent1, valign: "middle" });
  }
  // 10. 壊れ方
  {
    const s = content("統制 3: 変更でどう壊れるか・いつ気づけるか", "図解");
    const lanes = [[F, "forms", "Forms", [["edit", "質問を作り直す・消す"], ["pa", "フローがその質問を見失う"], ["list", "リストに値が入らない"], ["warn", "気づくのは後 (空の申請)"]]],
      [P, "app", "Power Apps", [["edit", "リストの列の名前を変える"], ["app", "画面の式が赤くなる"], ["ok", "発行の前に気づいて直す"], ["history", "だめなら前の版に戻す"]]]];
    lanes.forEach(([c, k, n, st], i) => {
      const y = 1.45 + i * 2.55;
      box(s, 0.45, y, 12.45, 2.25, i ? "F7EEF5" : "F3F7F4");
      icon(s, k, 0.7, y + 0.75, 0.75, c);
      T(s, n, { x: 0.45, y: y + 1.55, w: 1.25, h: 0.35, fontSize: 13, bold: true, align: "center", color: c });
      st.forEach(([ik, t], j) => {
        const x = 2.0 + j * 2.75;
        const bad = ik === "warn", good = ik === "ok";
        box(s, x, y + 0.5, 2.4, 1.3, "FFFFFF", { line: bad ? NG : good ? OK : "C9D6D9", lw: bad || good ? 2 : 1, shadow: true });
        icon(s, ik, x + 0.9, y + 0.6, 0.55, bad ? NG : good ? OK : j === 1 ? (i ? P : TOOL.pa) : TOOL.list);
        T(s, t, { x: x + 0.1, y: y + 1.2, w: 2.2, h: 0.55, fontSize: 12, bold: true, align: "center", color: bad ? NG : good ? OK : HEX.dk1 });
        if (j < 3) arrow(s, x + 2.4, y + 1.15, x + 2.75, y + 1.15);
      });
    });
    T(s, "どちらでも、フローを直すのは管理者。Power Apps は「画面で先に気づける」分だけ、変更の事故が起きにくい", { x: 0.45, y: 6.5, w: 12.45, h: 0.4, fontSize: 12, bold: true, color: C.accent1 });
  }
  // 10b. 権限の確実性
  {
    const s = content("権限の確実性はどちらも同じ — 違うのは自動で付ける量", "図解");
    const common = [["site", "3 段で守る", "サイト・リストは最初に 1 回 (管理者)、行はそのつど自動 (Power Automate)"], ["shield", "新しい行は、まず働き方支援担当にしか見えない", "途中で止まっても本人・部署には見えないまま"], ["ban", "人が手で行の権限を付けない", "「共有」ボタンも使わせない (所有者だけが共有できる設定)"], ["check", "リストを直接開いて確かめる", "役割ごとの確認用アカウントと、月 1 回の点検"]];
    box(s, 0.45, 1.25, 6.2, 5.2, HEX.lt2);
    T(s, "どちらも同じ", { x: 0.7, y: 1.35, w: 5.7, h: 0.45, fontSize: 16, bold: true, color: C.accent1 });
    common.forEach(([k, h, d], i) => {
      const y = 1.95 + i * 1.1;
      icon(s, k, 0.7, y, 0.6, i === 2 ? NG : HEX.dk2);
      T(s, h, { x: 1.45, y: y - 0.05, w: 5.05, h: 0.4, fontSize: 14, bold: true, color: i === 2 ? NG : HEX.dk1 });
      T(s, d, { x: 1.45, y: y + 0.35, w: 5.05, h: 0.6, fontSize: 11.5, color: MUTED });
    });
    const cols = [["Forms 版", F, "forms", ["写し (部署向け申請情報)"], "希望者はリストを一切開けない。部署は写しの自部署の行だけ"], ["Power Apps 版", P, "app", ["再雇用申請", "部署募集", "写し", "調整台帳", "雇用条件", "合意履歴", "契約書"], "本人は自分の行、部署は自部署の行を画面で読む"]];
    cols.forEach(([h, c, k, lists, note], j) => {
      const x = 6.9 + j * 3.05;
      box(s, x, 1.25, 2.9, 5.2, "FFFFFF", { line: c, lw: 1.5 });
      icon(s, k, x + 0.15, 1.38, 0.5, c);
      T(s, h, { x: x + 0.75, y: 1.38, w: 2.1, h: 0.5, fontSize: 14, bold: true, color: c, valign: "middle" });
      T(s, "行の権限を自動で付けるリスト", { x: x + 0.15, y: 2.0, w: 2.6, h: 0.3, fontSize: 10, color: MUTED });
      lists.forEach((l, i) => { icon(s, "list", x + 0.2, 2.38 + i * 0.42, 0.32, TOOL.list); T(s, l, { x: x + 0.6, y: 2.36 + i * 0.42, w: 2.2, h: 0.36, fontSize: 11.5, bold: true, valign: "middle" }); });
      T(s, note, { x: x + 0.15, y: 5.4, w: 2.6, h: 0.95, fontSize: 11 });
    });
    T(s, "Power Apps 版は権限を付ける場面が多いので、テストと点検で確かめる行が増える (付ける作業は自動なので、手間は増えない)", { x: 0.45, y: 6.6, w: 12.45, h: 0.4, fontSize: 12, bold: true, color: C.accent2 });
  }
  // 11. 観点ごとのまとめ (図)
  {
    const s = content("観点ごとの比べ", "図解");
    const marks = { "◎": [OK, "とても向く"], "○": ["3E8E85", "向く"], "△": [MID, "手間・注意が要る"] };
    const rows = [["最初に作る手間・費用", "◎", "△", "Forms は質問を並べるだけ"], ["説明文・言い回しの変更", "◎", "○", "Power Apps は文言をリストに出せば手軽"], ["規程パターン・選択肢の変更", "△", "◎", "Forms はリストと 2 か所"], ["申請の項目の追加", "○", "△", "どちらも管理者の作業が要る"],
      ["入力の決まり (範囲・桁)", "△", "◎", "Forms は出した後に分かる"], ["勝手に変えられない", "△", "◎", "Power Apps は発行まで出ない"], ["前の形に戻す", "△", "○", "Power Apps は版の履歴 6 か月"], ["本人・部署に状況を見せる", "△", "◎", "Forms はメールと承認だけ"], ["見えてはいけないものを見せない", "◎", "◎", "どちらも SharePoint の権限で守る (同じ)"], ["権限の設定と点検の量", "◎", "○", "Power Apps は行の権限のリストが 7 (自動)"]];
    T(s, "Forms", { x: 5.0, y: 1.2, w: 1.6, h: 0.4, fontSize: 15, bold: true, color: F, align: "center" });
    T(s, "Power Apps", { x: 6.75, y: 1.2, w: 1.8, h: 0.4, fontSize: 15, bold: true, color: P, align: "center" });
    rows.forEach(([n, f, p, d], i) => {
      const y = 1.65 + i * 0.48;
      box(s, 0.45, y, 12.45, 0.44, i % 2 ? "FFFFFF" : HEX.lt2, { square: true });
      T(s, n, { x: 0.6, y, w: 4.3, h: 0.44, fontSize: 13, bold: true, valign: "middle" });
      [[f, 5.0, 1.6], [p, 6.75, 1.8]].forEach(([m, x, w]) => T(s, m, { x, y, w, h: 0.44, fontSize: 20, bold: true, color: marks[m][0], align: "center", valign: "middle" }));
      T(s, d, { x: 8.75, y, w: 4.05, h: 0.44, fontSize: 11.5, valign: "middle", color: MUTED });
    });
    let lx = 0.45;
    Object.entries(marks).forEach(([m, [c, t]]) => { T(s, `${m} ${t}`, { x: lx, y: 6.6, w: 2.5, h: 0.35, fontSize: 12, bold: true, color: c }); lx += 2.6; });
  }
  // 12. 判断の目安
  {
    const s = content("どちらを選ぶかの目安", "図解");
    const qs = [["規程パターン・選択肢・入力の決まりは、年に何度も変わるか", "Power Apps", P], ["本人・部署に、アプリで状況を見せたいか", "Power Apps", P], ["最初の費用を最小にし、入力の項目はほぼ固定か", "Forms", F]];
    qs.forEach(([q, a, c], i) => {
      const y = 1.35 + i * 1.45;
      box(s, 0.45, y, 7.6, 1.15, "FFFFFF", { line: "9FB3B8", shadow: true });
      num(s, 0.65, y + 0.38, i + 1, C.accent1 === undefined ? HEX.dk2 : HEX.dk2, 0.42);
      T(s, q, { x: 1.25, y, w: 6.7, h: 1.15, fontSize: 15, valign: "middle" });
      arrow(s, 8.05, y + 0.58, 8.75, y + 0.58, c, { w: 3 });
      T(s, "はい", { x: 8.1, y: y + 0.66, w: 0.6, h: 0.3, fontSize: 10, color: MUTED, align: "center" });
      icon(s, a === "Forms" ? "forms" : "app", 8.85, y + 0.25, 0.65, c);
      T(s, a, { x: 9.6, y, w: 2.2, h: 1.15, fontSize: 18, bold: true, color: c, valign: "middle" });
    });
    box(s, 0.45, 5.75, 12.45, 1.15, HEX.lt2);
    icon(s, "rocket", 0.65, 5.98, 0.65, HEX.accent2);
    T(s, "段階で進める道もある: Forms で始めて、あとから Power Apps の画面を足す。リストと権限はそのまま使え、作り替えるのはフローの「きっかけ」(Forms の回答 → アプリのボタン) の部分", { x: 1.5, y: 5.75, w: 11.3, h: 1.15, fontSize: 13, valign: "middle" });
  }
  // 13. 誰が何をできるか
  {
    const s = content("働き方支援担当が自分でできること・頼むこと", "図解");
    twoCols(s, 1.25, 5.2);
    const f = [["w", "質問の文・説明を直す"], ["w", "Forms の選択肢を直す (リストもそろえる)"], ["w", "規程パターン・公開項目のリストを直す"], ["a", "項目を足す (リスト・フロー)"], ["a", "入力の決まりを変える (フロー)"]];
    const p = [["w", "規程パターン・選択肢のリストを直す (画面に出る)"], ["w", "文言のリストを直す (出しておいた分)"], ["w", "公開項目のリストを直す"], ["a", "項目を足す (リスト・画面・フロー)"], ["a", "画面の並び・見た目を変える (Studio)"]];
    steps(s, 0.7, 2.1, f.map(([w, t]) => [w, t]), 5.65);
    steps(s, 7.05, 2.1, p.map(([w, t]) => [w, t]), 5.65);
    legendWho(s, 6.6);
  }

  /*============================================================ 文字情報 */
  pres.addSection({ title: "詳しい内容" });
  section("詳しい内容", "比べた内容のまとめと出典", "詳しい内容");
  {
    const s = content("まとめ (文字)", "詳しい内容");
    table(s, [
      ["観点", "Forms", "Power Apps"],
      ["画面の数", "Power Apps の画面 0・Forms 2・リストのビュー 5", "Power Apps の画面 3 (Forms・ビューは無し)"],
      ["最初に作る手間", "フォームを作るだけ。画面の作り込みが要らない", "画面と式を作る。ベンダーの作業が増える"],
      ["働き方支援担当が自分で直せる範囲", "質問の文・説明・選択肢 (ただし選択肢はリストと 2 か所)", "リストに出した選択肢・規程・文言・公開項目 (1 か所)"],
      ["管理者が要る変更", "項目の追加 (リスト・フロー)・入力の決まり (フロー)", "項目の追加 (リスト・画面・フロー)・画面の並び"],
      ["入力の間違い", "必須・数値まで。規程ごとの範囲や 6 桁はフローで後から", "その場で防げる (規程の範囲・6 桁・必須)"],
      ["変更の出方", "保存した時点で公開中のフォームに出る", "発行するまで利用者に出ない"],
      ["編集できる人", "所有者と、共同作業のリンクを持つ人", "所有者と共同所有者"],
      ["前の形に戻す", "公式の手順は見つからない (要確認)。複製で備える", "版の履歴から戻せる (6 か月以内・所有者・戻した後に発行)"],
      ["本人・部署が状況を見る", "メールと承認の依頼だけ", "アプリの画面で見られる"],
      ["権限の守り方", "同じ (写し・行の権限・書き込みは Power Automate)", "同じ (行の権限を付けるリストは増える)"],
      ["行の権限を自動で付けるリスト", "1 (写し)", "7 (申請・募集・写し・調整台帳・雇用条件・合意履歴・契約書)"],
    ], { x: 0.45, y: 1.2, w: 12.45, colW: [3.0, 4.7, 4.75], fs: 12, hfs: 12 });
  }
  {
    const s = content("出典と、確かめきれなかったこと", "詳しい内容");
    T(s, [
      { text: "Restore a canvas app to a previous version (Microsoft Learn): 版の履歴から戻せるのは 6 か月以内の版、所有者だけ、戻した版は発行が要る", options: { bullet: true, breakLine: true, hyperlink: { url: "https://learn.microsoft.com/en-us/power-apps/maker/canvas-apps/restore-an-app" } } },
      { text: "Microsoft Forms connector (Microsoft Learn): Forms のコネクタは標準で、Power Automate だけで使える", options: { bullet: true, breakLine: true, hyperlink: { url: "https://learn.microsoft.com/en-us/connectors/microsoftforms/" } } },
      { text: "Connect to SharePoint from a canvas app (Microsoft Learn): 委任とデータ行の上限 (500 / 最大 2,000)", options: { bullet: true, hyperlink: { url: "https://learn.microsoft.com/en-us/power-apps/maker/canvas-apps/connections/connection-sharepoint-online" } } },
    ], { x: 0.45, y: 1.3, w: 12.45, h: 2.4, fontSize: 13, paraSpaceAfter: 10 });
    box(s, 0.45, 4.0, 12.45, 2.8, "FBE9E0");
    T(s, "確かめきれなかったこと (検証用の環境で確かめる)", { x: 0.65, y: 4.1, w: 12, h: 0.4, fontSize: 14, bold: true, color: C.accent2 });
    T(s, [
      { text: "Forms に前の形へ戻す機能が無いこと (Microsoft の公式の説明が見つからなかった。コミュニティの回答では「版の管理は無い」とされている)", options: { bullet: true, breakLine: true } },
      { text: "Forms で質問を消したときに、その質問の回答の集計がどうなるか", options: { bullet: true, breakLine: true } },
      { text: "共同作業のリンクの範囲 (組織内の誰でも編集できるか) と、グループのフォームでの扱い", options: { bullet: true } },
    ], { x: 0.65, y: 4.55, w: 12.05, h: 2.15, fontSize: 13, paraSpaceAfter: 6 });
  }

  await pres.writeFile({ fileName: OUT });
  await applyTheme(OUT, THEME);
  console.log("written", OUT);
})().catch((e) => { console.error(e); process.exit(1); });
