// 再雇用支援 再設計 — ベンダー向け 見積依頼 (設計書の図を同梱)
const { make, THEME } = require("./common");
const perm = require("./perm");
const D = require("./rd_data");
const SRC2 = require("./rd_sources");
const { applyTheme } = require(process.env.SKILL_DIR + "/scripts/apply_theme.js");
const OUT = process.argv[2] || "deck9.pptx";

(async () => {
  const ctx = await make({ title: "再雇用支援 構築のお見積りのご依頼", subject: "Power Apps 画面 3・Power Automate フロー 9・SharePoint リスト 10 + ライブラリ 2 (Office 365 E1 の範囲)", footer: "再雇用支援 構築のお見積りのご依頼 (再設計版)" });
  const { pres, C, H, HEX, R, TOOL, MUTED, nm } = ctx;
  const { T, box, icon, arrow, chip, actor, content, section, table, win, field, button, note, num, mark, legend } = H;
  const APP = TOOL.papps, PA = TOOL.pa, LST = TOOL.list, MAN = D.MAN;
  const ROLE = { app: ["本人", R.app, "user"], dept: ["受入部署", R.dept, "users"], hr: ["働き方支援", R.hr, "hr"], admin: ["管理者", R.admin, "admin"], pa: ["Power Automate", PA, "pa"] };
  const colOf = { app: R.app, dept: R.dept, hr: R.hr, pa: PA, admin: R.admin };
  const circle = (s, x, y, d, c, t, fs) => { s.addShape(pres.shapes.OVAL, { x, y, w: d, h: d, fill: { color: c }, line: { type: "none" }, objectName: nm("o") }); T(s, t, { x, y, w: d, h: d, fontSize: fs, bold: true, color: "FFFFFF", align: "center", valign: "middle" }); };

  /* ============================================================ 1. ご依頼 */
  pres.addSection({ title: "1 ご依頼" });
  {
    const s = pres.addSlide({ masterName: "TITLE", sectionTitle: "1 ご依頼" });
    s.addText("再雇用支援 構築のお見積りのご依頼", { placeholder: "title" });
    s.addText("Power Apps 画面 3・Power Automate フロー 9・SharePoint リスト 10 + ライブラリ 2 (Office 365 E1 の範囲)\n依頼元: (記入) / 依頼日: (記入) / ご回答の期限: (記入)", { placeholder: "body" });
    s.addNotes("社内で合意した再設計 (設計書・構成図、業務フロー説明書) にもとづいて、構築のお見積りをお願いする資料です。設計の中身は 2 章にそのまま入れています。");
  }
  {
    const s = content("ご依頼の概要", "1 ご依頼");
    const cards = [
      ["rocket", HEX.accent2, "目的", "定年後の再雇用の申請から、受入部署の採用判断・雇用条件の合意 (往復の記録)・契約書の作成までを、今のノーコードツール (AppSuite) から Microsoft 365 に移す"],
      ["users", R.hr, "使う人", "本人 (定年が近い社員)・受入部署の受入担当・働き方支援担当 (人事)・管理者"],
      ["layers", TOOL.pa, "作るもの", "キャンバスアプリ 1 本 (画面 3)・クラウドフロー 9 本・SharePoint リスト 10 + ライブラリ 2・契約書のひな形・移行スクリプト (PnP PowerShell)"],
      ["gear", R.admin, "お願いする作業", "設計の詳細化・構築・テスト (権限のテストを含む)・AppSuite からの移行の支援・説明書・引渡し"],
    ];
    cards.forEach(([k, c, h, d], i) => {
      const x = 0.45 + (i % 2) * 6.3, y = 1.3 + Math.floor(i / 2) * 2.35;
      box(s, x, y, 6.1, 2.15, "FFFFFF", { line: c, lw: 1.5, shadow: true });
      icon(s, k, x + 0.25, y + 0.25, 0.7, c);
      T(s, h, { x: x + 1.15, y: y + 0.25, w: 4.7, h: 0.45, fontSize: 17, bold: true, color: c });
      T(s, d, { x: x + 1.15, y: y + 0.75, w: 4.75, h: 1.3, fontSize: 12.5 });
    });
    box(s, 0.45, 6.1, 12.45, 0.8, HEX.lt2);
    T(s, "構成・画面・リスト・権限・フローの設計は社内で合意済み (2 章)。この設計どおりに作る前提でお見積りください。変えた方がよい点は、ご提案として別に書いてください", { x: 0.65, y: 6.1, w: 12.1, h: 0.8, fontSize: 12.5, bold: true, color: C.accent1, valign: "middle" });
  }
  {
    const s = content("必ず守っていただく条件", "1 ご依頼");
    const rows = [
      ["lock", HEX.accent6, "Office 365 E1 の範囲だけ", "プレミアム (Dataverse・プレミアムコネクタ・Word Online・eSignature・AI Builder・カスタムコネクタ) は使わない。標準コネクタは SharePoint・Office 365 Users・Office 365 Outlook・OneDrive for Business。既定の環境で、ソリューション・子フローは使わない前提 (共通の処理は各フローに入れる)"],
      ["id", R.app, "社員番号・所属部署は本人が入れる", "Entra ID に無いので自動では取れない。氏名と M365 アカウントだけ User() で自動。人事システムとはつながない"],
      ["shield", HEX.accent6, "本人以外は働き方支援だけが見られる", "申請の全項目を読めるのは本人 (自分の行) と働き方支援。画面で隠すのではなく SharePoint の行の権限で守る。リストを直接開いても見えないこと"],
      ["eye", R.dept, "部署には既定の公開項目だけ", "公開項目設定の既定で写しを作る。機微 (賃金・健康・家庭・連絡先)・社員番号・他の希望部署は部署に渡さない。働き方支援が申請ごとに非表示を手で変えられる"],
      ["ban", HEX.accent6, "選んだ部署以外には見せない", "写しは本人が選んだ希望部署ごとに作り、その部署のグループにだけ閲覧を付ける。働き方支援でも公開先は足せない"],
      ["hand", MAN, "手作業と自動の境目を変えない", "手作業 (3 章の一覧) は人が、記録・権限・通知・写しはフローが行う。人が手で行の権限を付ける作業を作らない"],
    ];
    rows.forEach(([k, c, h, d], i) => {
      const y = 1.15 + i * 0.93;
      box(s, 0.45, y, 12.45, 0.84, i % 2 ? "FFFFFF" : HEX.lt2, { square: true });
      icon(s, k, 0.65, y + 0.14, 0.56, c);
      T(s, h, { x: 1.45, y: y + 0.03, w: 3.9, h: 0.78, fontSize: 13.5, bold: true, valign: "middle", color: c });
      T(s, d, { x: 5.4, y: y + 0.03, w: 7.35, h: 0.78, fontSize: 11, valign: "middle" });
    });
    T(s, "ほかに: Teams は使わない (通知はメール)。作れない箇所があれば、お見積りの前にその箇所と代わりの案をご連絡ください", { x: 0.45, y: 6.75, w: 12.45, h: 0.35, fontSize: 11, color: MUTED });
  }
  {
    const s = content("機能の要件 (一覧)", "1 ご依頼");
    table(s, [
      ["ID", "要件", "作り方 (合意済み。詳しくは 2 章)"],
      ["F-01", "本人が申請する (差戻しのときは直して再提出)", "画面 A。社員番号 (数字 6 桁)・所属部署・希望部署 (募集ありの部署から複数可・上限 3)・規程パターン・希望勤務日数は必須。希望職種は申請リストの選択肢列 (働き方支援が列の設定で直す)。F1 が検証して書く"],
      ["F-02", "受入部署が募集 (応募条件) を入れる", "画面 B。職種ごとに 1 行。F3 が自部署の行として書き、部署マスターに「募集あり」を付ける"],
      ["F-03", "働き方支援が審査し、部署に非表示にする項目を決める", "画面 C。既定は公開項目設定。付け外しの結果を「部署に見える内容」で確かめる。応募条件のチェックは画面の式で、希望部署 × 募集 (募集中) ごとに 規程パターン ∈ 受入れ可能パターン / 希望勤務日数が下限〜上限 / 希望職種 = 募集の職種 を ○ / × / 募集なし で表示 (判断は人)。F2 が結果を審査メモに保存"],
      ["F-04", "希望部署に公開する (再公開・差戻し・取下げも)", "F2 が希望部署ごとに写しを作り、その部署だけに閲覧。差戻し・取下げは写しを閉じる"],
      ["F-05", "受入部署が採用可否を入れる", "画面 B。採用可は対象の募集を選ぶ。F4 が集約 (1 部署でも採用可 → 条件作成待ち / 全部署が否 → 不採用)"],
      ["F-06", "受入部署を決め、条件確認の依頼に変える (何度でも)", "画面 C。F5 が条件履歴に版を作り本人に閲覧。回答前の取消・作り直しも版として残す"],
      ["F-07", "本人が条件を確かめ、諾否を選ぶ (往復を記録)", "画面 A。最新の版だけに承諾 / 否認。F6 がその版に記録し、否認は条件見直しへ"],
      ["F-08", "合意したら契約書を作る", "画面 C。F7 が HTML のひな形に差し込み、OneDrive の変換で PDF にして本人だけに閲覧"],
      ["F-09", "本人・部署が自分の状況を見る / 働き方支援が全体を見る", "画面 A (自分の申請・条件・契約書)・画面 B (自部署の募集と公開された申請)・画面 C (状態 11 で絞る一覧)"],
      ["F-10", "通知する", "共有メールボックスからメール (通知表のとおり)。本文は申請ID とリンクだけ"],
      ["F-11", "マスター (部署・役割・規程) を CSV で取り込む", "F8。CSV 取込ライブラリの「取込」フォルダーに置く。結果は「結果」フォルダー"],
      ["F-12", "AppSuite から完了した記録を移す", "PnP PowerShell のスクリプト。移すのは完了した申請 (状態 = 移行済)・条件履歴 (版と諾否)・募集 (募集中 / 終了)。申請者の UPN がある行は本人に閲覧、募集はその部署のグループに閲覧。同じ移行元ID は上書き。進行中の案件と契約書 PDF は移さない (本人が申請し直す)"],
      ["F-13", "役割リストからグループを自動で合わせる / 記録を残す", "F9 (役割 → グループ同期)。部署が増えたらグループ (部署_部署コード) も作る。すべての操作と権限の付け外しは監査ログへ"],
      ["F-14", "失敗しても安全に止まり、もう一度押せば続きから作り直せる", "各フローは失敗を捕捉して働き方支援にエラーメール (どのフローのどの申請ID か)。同じ操作をもう一度押しても二重の行・権限・メールにならない (写しは申請ID × 部署で入れ直す、PDF は同名で置き換え、F9 は日次の突合で収束)"],
    ], { x: 0.45, y: 1.1, w: 12.45, colW: [0.8, 3.9, 7.75], fs: 9, hfs: 11 });
  }
  {
    const s = content("権限の要件 (一覧) — この案件でいちばん大事な要件", "1 ご依頼");
    table(s, [
      ["ID", "要件"],
      ["P-01", "列ごとの権限は無いので、部署に見せてよい項目だけを「部署向け写し」に写し、希望部署ごとの行にだけその部署のグループの「閲覧」を付ける"],
      ["P-02", "本人・部署に付けるのは「閲覧」だけ (「アクセス許可の管理」を含まない)。本人・部署はどのリストにも書けない。書くのはフロー用アカウントの接続だけ"],
      ["P-03", "新しい行は働き方支援だけが読める状態で作り、継承を今の権限を写したまま切ってから必要な人を足す (途中で止まっても見えない)"],
      ["P-04", "行の権限はフローだけが付ける・外す。「共有」は使わず、所有者以外がサイトに人を招待できない設定にする。行の権限を付ける 5 リストは版を作らない"],
      ["P-05", "写しの寿命: 公開 〜 その部署の採用否 / 受入部署の決定 / 終了 (契約書発行済・不採用・取下げ) で閉じる。閉じる順は「権限を外す → 値を消す」"],
      ["P-06", "働き方支援だけが見る控え (非表示項目・チェック結果・メモ) は本人の行に置かず、審査メモに置く"],
      ["P-07", "呼んだ人は Office 365 Users (実行する人の接続) の Get my profile で取り、役割リスト / 申請者と UPN の完全一致で照らす。対象の行は呼んだ人から引き、渡された ID は探すキーにだけ使う。自分の申請への操作は断る"],
      ["P-08", "機微を扱うきっかけ・手順は「セキュリティで保護された入力 / 出力」にし、実行履歴に残さない。フローの所有者はフロー用アカウントだけ (納品時にベンダーの共同所有を外す)"],
      ["P-09", "通知メールの本文は申請ID とリンクだけ。氏名・条件・理由・他の希望部署は書かない。部署ごと・本人ごとに 1 通"],
      ["P-10", "監査ログに状態の変化・権限の付け外し・断った操作 (拒否) を必ず残す (働き方支援は閲覧だけ。機微の値は書かない)"],
      ["P-11", "役割リストを正本にし、グループのメンバーは F9 が合わせる (人が手で 2 か所を直さない)。部署グループは 部署_部署コード、所有者はフロー用アカウント。全社員のグループは Microsoft 365 のセキュリティグループ"],
      ["P-12", "移行データは申請者の UPN がある行だけ本人に閲覧を付け (スクリプト)、無い行は働き方支援だけが見る。人が手で行の権限を付けない"],
      ["P-13", "受入れでは、遷移表の全行に加えて「断る」ケース (自分の申請への操作・他部署の写しへの回答・二重回答・古い版への回答・役割リストに無い人・状態が合わない操作) と、途中で止めて再実行する試験を通す"],
    ], { x: 0.45, y: 1.1, w: 12.45, colW: [0.9, 11.55], fs: 10, hfs: 11.5 });
  }
  {
    const s = content("この資料の記号", "1 ご依頼");
    const L = [["manual", "手作業", "人が判断して入れる・置く・押す。見積の対象外 (運用)"], ["auto", "自動", "Power Automate のフローがする"], ["screen", "画面", "Power Apps の画面 (A・B・C)"], ["view", "見られる人", "SharePoint の権限で読める人。画面で隠しているのではない"], ["mail", "通知", "共有メールボックスからのメール。本文はリンクだけ"], ["list", "リスト", "SharePoint リスト / ライブラリ"]];
    L.forEach(([k, h, d], i) => {
      const x = 0.45 + (i % 2) * 6.3, y = 1.3 + Math.floor(i / 2) * 1.55;
      box(s, x, y, 6.1, 1.35, "FFFFFF", { line: "C9D6D9", shadow: true });
      mark(s, x + 0.25, y + 0.3, k, 0.75);
      T(s, h, { x: x + 1.2, y: y + 0.2, w: 4.7, h: 0.45, fontSize: 17, bold: true, color: HEX.dk2 });
      T(s, d, { x: x + 1.2, y: y + 0.65, w: 4.75, h: 0.65, fontSize: 12 });
    });
    box(s, 0.45, 6.1, 12.45, 0.8, HEX.lt2);
    T(s, "役割の色: 本人 (紫)・受入部署 (緑)・働き方支援 (橙)・管理者 (灰)・Power Automate (青)・リスト (濃緑)", { x: 0.65, y: 6.1, w: 12.1, h: 0.8, fontSize: 12.5, valign: "middle", color: C.accent1, bold: true });
  }

  /* ============================================================ 2. 構成図 */
  pres.addSection({ title: "2 設計: 構成図" });
  section("2 設計 (合意済み)", "構成図・画面・リスト・権限・フロー・CSV と移行・環境。この設計どおりに作る前提でお見積りください", "2 設計: 構成図");
  {
    const s = content("構成図 1: 全体の構成", "2 設計: 構成図");
    [["利用者", 0.45], ["Power Apps (1 本)", 2.45], ["Power Automate (9 本)", 5.4], ["SharePoint (リスト 10 + ライブラリ 2)", 8.5], ["通知", 11.85]].forEach(([h, x]) => T(s, h, { x, y: 1.1, w: 3.3, h: 0.3, fontSize: 11, bold: true, color: MUTED }));
    [["user", "本人", R.app, 1.55], ["users", "受入部署", R.dept, 2.85], ["hr", "働き方支援", R.hr, 4.15], ["admin", "管理者", R.admin, 5.45]].forEach(([k, n, c, y]) => actor(s, 0.9, y, k, n, c, 0.6));
    // Power Apps
    box(s, 2.45, 1.45, 2.65, 4.05, "F7EEF5", { line: APP, lw: 1.5 });
    icon(s, "app", 2.6, 1.55, 0.4, APP);
    T(s, "キャンバスアプリ", { x: 3.05, y: 1.55, w: 2.0, h: 0.4, fontSize: 11, bold: true, color: APP, valign: "middle" });
    [["A", "申請と条件確認", R.app, 2.1], ["B", "募集と採用判断", R.dept, 3.15], ["C", "審査と条件", R.hr, 4.2]].forEach(([k, n, c, y]) => {
      box(s, 2.6, y, 2.35, 0.85, "FFFFFF", { line: c, lw: 1.25 });
      circle(s, 2.7, y + 0.2, 0.45, c, k, 15);
      T(s, "画面 " + k, { x: 3.25, y: y + 0.08, w: 1.6, h: 0.3, fontSize: 10, color: MUTED });
      T(s, n, { x: 3.25, y: y + 0.36, w: 1.65, h: 0.4, fontSize: 11.5, bold: true, color: c });
    });
    T(s, "役割で最初の画面が決まる (StartScreen)。画面はリストを読むだけ", { x: 2.6, y: 5.08, w: 2.4, h: 0.4, fontSize: 9, color: MUTED });
    arrow(s, 1.5, 1.85, 2.6, 2.5, R.app); arrow(s, 1.5, 3.15, 2.6, 3.55, R.dept); arrow(s, 1.5, 4.45, 2.6, 4.6, R.hr);
    box(s, 2.45, 5.65, 2.65, 0.95, HEX.lt2, { line: "9FB3B8" });
    icon(s, "cloud", 2.55, 5.78, 0.42, "5B6770");
    T(s, "Microsoft 365 (User 関数)\n氏名・M365 アカウント", { x: 3.05, y: 5.68, w: 2.0, h: 0.9, fontSize: 9.5, valign: "middle" });
    // Power Automate (2 列)
    box(s, 5.4, 1.45, 2.8, 3.1, "EAF2FB", { line: PA, lw: 1.5 });
    icon(s, "pa", 5.55, 1.55, 0.4, PA);
    T(s, "クラウドフロー", { x: 6.0, y: 1.55, w: 2.0, h: 0.4, fontSize: 11, bold: true, color: PA, valign: "middle" });
    D.FLOWS.forEach((f, i) => {
      const x = 5.5 + (i % 2) * 1.33, y = 2.0 + Math.floor(i / 2) * 0.5;
      box(s, x, y, 1.27, 0.44, "FFFFFF", { line: PA, lw: 1 });
      chip(s, x + 0.05, y + 0.1, f.id, PA, 0.38, 0.24, 8);
      T(s, f.name.replace(" (公開 / 再公開 / 差戻し / 取下げ)", "").replace(" (マスター)", "").replace("役割 → グループの同期", "役割→グループ同期"), { x: x + 0.46, y, w: 0.8, h: 0.44, fontSize: 7.5, bold: true, valign: "middle" });
    });
    T(s, "書くのはフローだけ。呼んだ人は Get my profile で確かめる", { x: 5.4, y: 4.6, w: 2.8, h: 0.3, fontSize: 8, color: MUTED });
    arrow(s, 5.1, 3.3, 5.4, 3.3, APP, { w: 3 });
    box(s, 4.85, 2.98, 0.8, 0.24, "FFFFFF", { square: true }); T(s, "ボタン", { x: 4.85, y: 2.98, w: 0.8, h: 0.24, fontSize: 8, color: APP, align: "center", valign: "middle" });
    // SharePoint
    box(s, 8.5, 1.45, 3.1, 3.85, "FFFFFF", { line: LST, lw: 1.5 });
    icon(s, "site", 8.65, 1.55, 0.4, LST);
    T(s, "再雇用支援サイト", { x: 9.1, y: 1.55, w: 2.4, h: 0.4, fontSize: 11, bold: true, color: LST, valign: "middle" });
    D.LISTS.forEach((l, i) => {
      const x = 8.65 + (i % 2) * 1.45, y = 2.0 + Math.floor(i / 2) * 0.5;
      const lib = l.kind === "lib";
      box(s, x, y, 1.35, 0.44, lib ? "FBE9E0" : HEX.lt2, { square: true });
      icon(s, lib ? (l.name.startsWith("契約") ? "pdf" : "fileimport") : "list", x + 0.05, y + 0.07, 0.3, lib ? (l.name.startsWith("契約") ? TOOL.pdf : TOOL.excel) : LST);
      T(s, l.name.replace(" (ライブラリ)", ""), { x: x + 0.4, y, w: 0.95, h: 0.44, fontSize: 8.5, bold: true, valign: "middle" });
    });
    T(s, "グループ: 働き方支援 / 部署ごと / 全社員 (F9 が役割リストから合わせる)。行の権限はフローが付ける", { x: 8.65, y: 4.98, w: 2.9, h: 0.3, fontSize: 7.5, color: MUTED });
    // 書く
    arrow(s, 8.2, 2.6, 8.5, 2.6, PA, { w: 3 });
    box(s, 7.75, 2.28, 1.2, 0.24, "FFFFFF", { square: true }); T(s, "書く・権限", { x: 7.75, y: 2.28, w: 1.2, h: 0.24, fontSize: 8, color: PA, align: "center", valign: "middle" });
    // 読む (下を通す)
    arrow(s, 8.25, 5.0, 5.1, 5.0, LST, { w: 2, dash: "dash" });
    T(s, "画面は読むだけ (閲覧の権限で絞られる)", { x: 5.2, y: 5.08, w: 3.1, h: 0.3, fontSize: 8.5, color: LST, align: "center" });
    // 通知 (右の列へ)
    arrow(s, 8.35, 2.75, 8.35, 5.6, TOOL.mail, { w: 1.5, dash: "dash", noHead: true });
    arrow(s, 8.35, 5.6, 12.0, 5.6, TOOL.mail, { w: 1.5, dash: "dash" });
    box(s, 9.9, 5.35, 0.8, 0.24, "FFFFFF", { square: true }); T(s, "通知", { x: 9.9, y: 5.35, w: 0.8, h: 0.24, fontSize: 8, color: TOOL.mail, align: "center", valign: "middle" });
    icon(s, "mail", 12.05, 5.25, 0.7, TOOL.mail);
    T(s, "共有メール\nボックスから\n本人・部署・\n働き方支援へ", { x: 11.75, y: 5.98, w: 1.3, h: 1.0, fontSize: 9, align: "center" });
    // CSV
    mark(s, 0.75, 6.62, "manual", 0.32);
    T(s, "CSV を置く", { x: 1.1, y: 6.62, w: 1.0, h: 0.32, fontSize: 9, valign: "middle", color: MAN });
    arrow(s, 2.1, 6.78, 5.3, 6.78, TOOL.excel, { w: 1.5 });
    T(s, "マスターの CSV → CSV 取込ライブラリ → F8 が取り込む。移行データは責任者が PnP PowerShell で", { x: 5.4, y: 6.65, w: 6.3, h: 0.3, fontSize: 8.5, color: TOOL.excel });
    arrow(s, 1.5, 5.75, 2.3, 6.6, R.admin, { w: 1.5, dash: "dash" });
  }
  {
    const s = content("構成図 2: 誰がどのリストを見られるか (SharePoint の権限)", "2 設計: 構成図");
    const roles = ["app", "dept", "hr", "admin", "pa"];
    const cx0 = 3.3, cw = 1.9, ry0 = 1.95, rh = 0.4;
    roles.forEach((r, j) => { const [n, c, k] = ROLE[r]; icon(s, k, cx0 + j * cw + (cw - 0.5) / 2, 1.1, 0.5, c); T(s, n, { x: cx0 + j * cw, y: 1.62, w: cw, h: 0.28, fontSize: 10.5, bold: true, align: "center", color: c }); });
    const M = {
      "申請": ["o", "-", "e", "s", "w"], "部署向け写し": ["-", "p", "e", "s", "w"], "条件履歴": ["o", "-", "e", "s", "w"], "部署募集": ["-", "d", "e", "s", "w"], "審査メモ": ["-", "-", "ew", "s", "w"],
      "部署マスター": ["a", "a", "ew", "s", "w"], "役割": ["a", "a", "ew", "s", "e"], "規程パターン": ["a", "a", "ew", "s", "e"], "公開項目設定": ["-", "-", "ew", "s", "e"], "監査ログ": ["-", "-", "e", "s", "w"],
      "契約書 (ライブラリ)": ["o", "-", "e", "s", "w"], "CSV 取込 (ライブラリ)": ["-", "-", "ew", "s", "w"],
    };
    const label = { e: "見られる", o: "自分の行だけ", d: "自部署の行だけ", p: "公開された行だけ", a: "見られる (選択肢)", s: "管理 (構築・保守)", w: "書く", ew: "見る・直す" };
    const col = { e: R.hr, o: R.app, d: R.dept, p: R.dept, a: "7D8E94", s: R.admin, w: PA, ew: R.hr };
    D.LISTS.forEach((l, i) => {
      const y = ry0 + i * rh;
      box(s, 0.45, y, 2.8 + cw * 5, rh - 0.05, i % 2 ? "FFFFFF" : HEX.lt2, { square: true });
      T(s, l.name, { x: 0.6, y, w: 2.65, h: rh - 0.05, fontSize: 10.5, bold: true, valign: "middle" });
      M[l.name].forEach((v, j) => {
        const x = cx0 + j * cw;
        if (v === "-") { T(s, "-", { x, y, w: cw, h: rh - 0.05, fontSize: 12, align: "center", valign: "middle", color: "9AA8AD" }); return; }
        chip(s, x + 0.12, y + 0.05, label[v], col[v], cw - 0.24, 0.26, 9);
      });
    });
    T(s, "「-」はリストを開けない。本人・部署が読めるのは「閲覧」だけ (書けない)。監査ログは働き方支援も閲覧だけ。書くのは Power Automate (フロー用アカウント)", { x: 0.45, y: 6.85, w: 12.45, h: 0.3, fontSize: 10.5, bold: true, color: C.accent1 });
  }
  {
    const s = content("構成図 3: 読む経路と書く経路 (呼んだ人の確かめ方)", "2 設計: 構成図");
    box(s, 0.45, 1.3, 3.6, 5.3, "F7EEF5", { line: APP, lw: 1.5 });
    icon(s, "app", 0.65, 1.45, 0.55, APP);
    T(s, "Power Apps の画面", { x: 1.3, y: 1.45, w: 2.6, h: 0.55, fontSize: 14, bold: true, color: APP, valign: "middle" });
    [["eye", "リストを読む\n(その人が SharePoint で読める行だけ)"], ["cloud", "User() で氏名・アカウントを表示\n(フローには渡さない)"], ["touch", "ボタンでフローを呼ぶ\n(入力した値と、探すキーの ID だけを渡す)"]].forEach(([k, t], i) => {
      icon(s, k, 0.7, 2.25 + i * 1.3, 0.5, HEX.dk2);
      T(s, t, { x: 1.3, y: 2.2 + i * 1.3, w: 2.65, h: 0.9, fontSize: 11, valign: "middle" });
    });
    T(s, "画面はリストに書かない (閲覧だけ)", { x: 0.65, y: 6.1, w: 3.3, h: 0.4, fontSize: 11, bold: true, color: APP });
    arrow(s, 4.05, 4.85, 4.6, 4.85, APP, { w: 3 });
    box(s, 4.6, 1.3, 4.9, 5.3, "EAF2FB", { line: PA, lw: 1.5 });
    icon(s, "pa", 4.8, 1.45, 0.55, PA);
    T(s, "Power Automate (Power Apps V2)", { x: 5.45, y: 1.45, w: 3.9, h: 0.55, fontSize: 14, bold: true, color: PA, valign: "middle" });
    box(s, 4.8, 2.2, 4.5, 1.6, "FFFFFF", { line: "9FB3B8" });
    T(s, "接続 1: Office 365 Users = 実行する人が指定", { x: 4.95, y: 2.25, w: 4.2, h: 0.35, fontSize: 11.5, bold: true, color: HEX.dk2 });
    [["Get my profile (V2) → 呼んだ人の UPN"], ["役割リストで役割と部署を確かめる (完全一致)"], ["対象の行は呼んだ人から引く (ID は探すキー)"]].forEach(([t], i) => { num(s, 5.0, 2.68 + i * 0.36, i + 1, PA, 0.26); T(s, t, { x: 5.35, y: 2.63 + i * 0.36, w: 3.9, h: 0.34, fontSize: 10.5, valign: "middle" }); });
    box(s, 4.8, 3.95, 4.5, 1.55, "FFFFFF", { line: "9FB3B8" });
    T(s, "接続 2: SharePoint = フロー用アカウント", { x: 4.95, y: 4.0, w: 4.2, h: 0.35, fontSize: 11.5, bold: true, color: HEX.dk2 });
    [["リストに書く (本人・部署は書けない)"], ["行の継承を写したまま切り、閲覧を足す / 外す"], ["監査ログに残す (機微の値は書かない)"]].forEach(([t], i) => { num(s, 5.0, 4.43 + i * 0.35, i + 4, PA, 0.26); T(s, t, { x: 5.35, y: 4.38 + i * 0.35, w: 3.9, h: 0.33, fontSize: 10.5, valign: "middle" }); });
    box(s, 4.8, 5.65, 4.5, 0.8, "FFFFFF", { line: "9FB3B8" });
    icon(s, "mail", 4.9, 5.8, 0.45, TOOL.mail);
    T(s, "接続 3: Office 365 Outlook = フロー用アカウント (共有メールボックスから送る。本文はリンクだけ)", { x: 5.45, y: 5.65, w: 3.75, h: 0.8, fontSize: 10, valign: "middle" });
    arrow(s, 9.5, 4.7, 10.0, 4.7, PA, { w: 3 });
    box(s, 10.0, 1.3, 2.9, 5.3, "FFFFFF", { line: LST, lw: 1.5 });
    icon(s, "site", 10.2, 1.45, 0.55, LST);
    T(s, "SharePoint", { x: 10.85, y: 1.45, w: 1.9, h: 0.55, fontSize: 14, bold: true, color: LST, valign: "middle" });
    [["layers", "リスト: 働き方支援グループに編集。本人・部署には付けない"], ["shield", "行: フローが本人 / 部署グループに「閲覧」だけ足す"], ["ban", "「共有」は使わない。所有者以外は招待できない設定"]].forEach(([k, t], i) => {
      icon(s, k, 10.2, 2.25 + i * 1.3, 0.5, i === 2 ? HEX.accent6 : LST);
      T(s, t, { x: 10.8, y: 2.2 + i * 1.3, w: 2.0, h: 0.95, fontSize: 10.5, valign: "middle" });
    });
    arrow(s, 10.0, 2.5, 4.05, 2.5, LST, { w: 2, dash: "dash" }); T(s, "読む (閲覧の権限で絞られる)", { x: 5.0, y: 2.0, w: 4.0, h: 0.25, fontSize: 9, color: LST, align: "center" });
    T(s, "Power Apps からフローに渡す値は通信で見えるので、呼んだ人の識別子は渡さず、フローが自分で確かめる。機微を扱う手順は「セキュリティで保護された入力 / 出力」にして実行履歴に残さない", { x: 0.45, y: 6.7, w: 12.45, h: 0.45, fontSize: 10.5, bold: true, color: C.accent1 });
  }
  {
    const s = content("作るものの数", "2 設計: 構成図");
    const cells = [["app", APP, "Power Apps の画面", "3", "A 本人 / B 受入部署 / C 働き方支援"], ["pa", PA, "Power Automate のフロー", "9", "画面から呼ぶ 7 + CSV 取込 1 + グループ同期 1"], ["list", LST, "SharePoint リスト", "10", "+ ライブラリ 2 (契約書・CSV 取込)"],
      ["shield", HEX.accent6, "行ごとの権限を付けるリスト", "5", "申請・写し・条件履歴・募集・契約書"], ["group", R.admin, "SharePoint グループ", "1 + 部署数", "働き方支援 1・部署ごと 1 (+ 全社員のグループ)。F9 が役割リストから合わせる"], ["fileimport", TOOL.excel, "CSV 取込の種類", "3 + 3", "フロー: 部署・役割・規程 / PnP: 申請・条件履歴・募集 (移行)"]];
    cells.forEach(([k, c, label, n, sub], i) => {
      const x = 0.45 + (i % 3) * 4.18, y = 1.3 + Math.floor(i / 3) * 2.55;
      box(s, x, y, 3.95, 2.3, "FFFFFF", { line: "C9D6D9", shadow: true });
      icon(s, k, x + 0.25, y + 0.3, 0.75, c);
      T(s, n, { x: x + 1.2, y: y + 0.15, w: 2.6, h: 1.05, fontSize: n.length > 2 ? 30 : 48, bold: true, color: c, valign: "middle" });
      T(s, label, { x: x + 0.25, y: y + 1.3, w: 3.5, h: 0.4, fontSize: 14, bold: true, color: HEX.dk1 });
      T(s, sub, { x: x + 0.25, y: y + 1.7, w: 3.5, h: 0.55, fontSize: 10.5, color: MUTED });
    });
    T(s, "ほかに: 契約書のひな形 (HTML) 1・PnP PowerShell の移行スクリプト 1・フロー用アカウント 1・共有メールボックス 1", { x: 0.45, y: 6.5, w: 12.45, h: 0.4, fontSize: 11.5, color: C.accent1, bold: true });
  }

  /* ============================================================ 3. 画面設計 */
  pres.addSection({ title: "2 設計: 画面" });
  
  {
    const s = content("画面一覧 (3 画面)", "2 設計: 画面");
    D.SCREENS.forEach((sc, i) => {
      const y = 1.2 + i * 1.78, c = R[sc.roleKey];
      box(s, 0.45, y, 12.45, 1.62, "FFFFFF", { line: c, lw: 1.5, shadow: true });
      circle(s, 0.65, y + 0.4, 0.8, c, sc.key, 28);
      T(s, sc.name, { x: 1.65, y: y + 0.12, w: 3.0, h: 0.42, fontSize: 17, bold: true, color: c });
      chip(s, 1.65, y + 0.6, sc.role, c, 2.2, 0.3, 10.5);
      T(s, "呼ぶフロー: " + sc.flows.join(" / "), { x: 1.65, y: y + 1.0, w: 3.6, h: 0.55, fontSize: 9.5, color: MUTED });
      T(s, "できること", { x: 5.4, y: y + 0.08, w: 2, h: 0.28, fontSize: 10, bold: true, color: MUTED });
      sc.can.forEach((t, j) => T(s, "・" + t, { x: 5.4 + (j % 2) * 3.75, y: y + 0.34 + Math.floor(j / 2) * 0.31, w: 3.7, h: 0.3, fontSize: 9, valign: "middle" }));
    });
    T(s, "最初の画面は役割リストで決まる (働き方支援 → C、受入担当 → B、それ以外 → A)。役割を持つ人も「自分の申請へ」で A を開ける。一覧と詳細は 1 画面の中で切り替える", { x: 0.45, y: 6.6, w: 12.45, h: 0.45, fontSize: 11, bold: true, color: C.accent1 });
  }
  {
    const s = content("画面 A: 申請と条件確認 (本人)", "2 設計: 画面");
    win(s, 0.45, 1.2, 8.4, 5.6, "再雇用支援 — 申請と条件確認 (松本 茂 / matsumoto@example.co.jp)", R.app);
    T(s, "申請 (状態: 本人確認待ち)", { x: 0.65, y: 1.68, w: 3.9, h: 0.3, fontSize: 11.5, bold: true, color: R.app });
    const fy = 2.02, g = 0.315;
    [["氏名 / アカウント", "松本 茂 (自動)", { disabled: true }], ["社員番号 *", "100138"], ["所属部署 *", "総務部  ▼"], ["希望部署 *", "総務部 ✕ 製造部 ✕  ▼"], ["規程パターン *", "C: 短日勤務  ▼"], ["希望職種", "事務  ▼"], ["希望勤務日数 *", "3 日 / 週 (規程 C: 2〜4)"], ["保有資格", "日商簿記 2 級"], ["スキル・経験", "Excel、顧客対応"], ["自己PR", "..."], ["希望賃金", "(働き方支援だけが見る)"], ["健康上の配慮", "(働き方支援だけが見る)"], ["家庭の事情", "(働き方支援だけが見る)"], ["私用の連絡先", "(働き方支援だけが見る)"]].forEach(([l, v, o], i) => field(s, 0.65, fy + i * g, 3.95, l, v, Object.assign({ lw: 1.35 }, o || {})));
    button(s, 0.65, 6.45, 1.5, "申請する", R.app, { disabled: true });
    T(s, "申請済みなので押せない (差戻しのときだけ「再提出する」)", { x: 2.25, y: 6.47, w: 2.4, h: 0.3, fontSize: 8, color: MUTED });
    s.addShape(pres.shapes.LINE, { x: 4.8, y: 1.68, w: 0, h: 5.0, line: { color: "D5DEE1", width: 1 }, objectName: nm("ln") });
    T(s, "状況", { x: 5.0, y: 1.68, w: 3.7, h: 0.3, fontSize: 11.5, bold: true, color: R.app });
    ["9/2 申請を受け付けました", "9/10 希望部署に公開しました", "9/14 部署の判断が出ました (受入部署: 総務部)", "9/18 条件 (版 2) が届いています"].forEach((t, i) => {
      s.addShape(pres.shapes.OVAL, { x: 5.05, y: 2.1 + i * 0.36, w: 0.14, h: 0.14, fill: { color: i < 3 ? R.dept : HEX.accent2 }, line: { type: "none" }, objectName: nm("d") });
      T(s, t, { x: 5.28, y: 2.02 + i * 0.36, w: 3.4, h: 0.3, fontSize: 9.5, valign: "middle" });
    });
    T(s, "条件の確認 (版 2 = 最新)", { x: 5.0, y: 3.55, w: 3.7, h: 0.3, fontSize: 11.5, bold: true, color: R.app });
    box(s, 5.0, 3.88, 3.65, 1.25, HEX.lt2, { square: true });
    T(s, "総務部 事務 / 週 3 日・7.5 時間・月額 216,000 円\n12 か月・本社・2027/4/1 開始", { x: 5.1, y: 3.93, w: 3.45, h: 0.7, fontSize: 10 });
    button(s, 5.1, 4.72, 1.6, "承諾する", R.dept);
    button(s, 6.9, 4.72, 1.6, "否認する", HEX.accent6);
    T(s, "否認は理由が必須。ボタンは最新の版にだけ出る", { x: 5.1, y: 5.15, w: 3.5, h: 0.25, fontSize: 8.5, color: MUTED });
    T(s, "条件の履歴", { x: 5.0, y: 5.45, w: 3.7, h: 0.3, fontSize: 11.5, bold: true, color: R.app });
    [["版 1", "週 4 日・228,000 円", "否認 9/16: 週 3 日を希望"], ["版 2", "週 3 日・216,000 円", "未回答"]].forEach(([v, c, r], i) => {
      box(s, 5.0, 5.78 + i * 0.34, 3.65, 0.3, i % 2 ? "FFFFFF" : HEX.lt2, { square: true });
      T(s, `${v}  ${c} → ${r}`, { x: 5.08, y: 5.78 + i * 0.34, w: 3.55, h: 0.3, fontSize: 8.5, valign: "middle" });
    });
    T(s, "契約書 (PDF): 発行後にここから開く", { x: 5.0, y: 6.5, w: 3.7, h: 0.3, fontSize: 9.5, color: MUTED });
    note(s, 9.15, 1.3, 1, "氏名・アカウントは User() で自動 (編集不可)。社員番号・所属部署・希望部署・規程パターン・希望勤務日数は本人が入れる (必須)", 3.75, R.app);
    note(s, 9.15, 2.5, 2, "希望部署は「募集あり」の部署から複数選べる。選んだ部署だけに公開される", 3.75, R.app);
    note(s, 9.15, 3.5, 3, "必須がそろい、社員番号が 6 桁、希望勤務日数が規程の範囲のときだけ「申請する」が押せる。差戻しのときは理由が出て直せる", 3.75, R.app);
    note(s, 9.15, 4.7, 4, "右は自分の申請の状態と、提示された条件。承諾 / 否認はフロー F6 を呼び、その版に記録が残る", 3.75, R.app);
    note(s, 9.15, 5.75, 5, "見えるのは自分の申請・条件・契約書だけ (SharePoint の行の権限)。他の人の分は無い", 3.75, R.app);
  }
  {
    const s = content("画面 B: 募集と採用判断 (受入部署)", "2 設計: 画面");
    win(s, 0.45, 1.2, 8.4, 5.6, "再雇用支援 — 募集と採用判断 (製造部 佐々木 剛)   [自分の申請へ]", R.dept);
    T(s, "自部署の募集 (職種ごと)", { x: 0.65, y: 1.68, w: 3.9, h: 0.3, fontSize: 11.5, bold: true, color: R.dept });
    [["設備保全", "募集中", true], ["品質管理", "募集中", false], ["生産管理", "終了", false]].forEach(([n, st, sel], i) => {
      box(s, 0.65, 2.02 + i * 0.36, 3.95, 0.32, sel ? "E6F2EF" : HEX.lt2, { square: true });
      T(s, n, { x: 0.75, y: 2.02 + i * 0.36, w: 2.2, h: 0.32, fontSize: 10, bold: sel, valign: "middle" });
      chip(s, 3.3, 2.05 + i * 0.36, st, st === "募集中" ? R.dept : "9AA8AD", 1.2, 0.26, 9);
    });
    T(s, "設備保全 の内容", { x: 0.65, y: 3.15, w: 3.9, h: 0.28, fontSize: 10, bold: true, color: HEX.dk2 });
    [["業務内容 *", "設備の点検・修理"], ["勤務地 *", "工場  ▼"], ["規程パターン *", "A ✕ D ✕  ▼"], ["週の日数 *", "2 〜 5 日"], ["必要なスキル", "保全、電気"], ["人数 *", "2"], ["受入開始日 *", "2027/4/1"]].forEach(([l, v], i) => field(s, 0.65, 3.45 + i * 0.33, 3.95, l, v, { lw: 1.3 }));
    button(s, 0.65, 5.8, 1.3, "更新する", R.dept); button(s, 2.1, 5.8, 1.3, "新しい募集", R.dept);
    T(s, "部署は選ばない (役割リストの部署で決まる)", { x: 0.65, y: 6.2, w: 3.95, h: 0.3, fontSize: 8.5, color: MUTED });
    s.addShape(pres.shapes.LINE, { x: 4.8, y: 1.68, w: 0, h: 5.0, line: { color: "D5DEE1", width: 1 }, objectName: nm("ln") });
    T(s, "公開された申請 (製造部に 3 件)", { x: 5.0, y: 1.68, w: 3.7, h: 0.3, fontSize: 11.5, bold: true, color: R.dept });
    [["申請 #12", "判断待ち", HEX.accent2, true], ["申請 #27", "採用可 (9/20)", R.dept, false], ["申請 #19", "他部署で決定", "9AA8AD", false]].forEach(([n, st, c, sel], i) => {
      box(s, 5.0, 2.02 + i * 0.36, 3.65, 0.32, sel ? "E6F2EF" : HEX.lt2, { square: true });
      T(s, n, { x: 5.08, y: 2.02 + i * 0.36, w: 1.5, h: 0.32, fontSize: 10, bold: sel, valign: "middle" });
      chip(s, 7.2, 2.05 + i * 0.36, st, c, 1.35, 0.26, 9);
    });
    T(s, "申請 #12 の内容 (公開された項目だけ)", { x: 5.0, y: 3.15, w: 3.7, h: 0.28, fontSize: 10, bold: true, color: HEX.dk2 });
    box(s, 5.0, 3.45, 3.65, 1.35, "FFFFFF", { line: "C9D6D9", square: true });
    T(s, "氏名: 井上 隆 / 所属: 総務部\n規程: D / 希望職種: 設備保全 / 週 3 日\n資格: 第二種電気工事士 / スキル: 保全、安全衛生\n自己PR: ...", { x: 5.1, y: 3.5, w: 3.45, h: 1.25, fontSize: 9.5 });
    T(s, "賃金・健康・家庭・連絡先・社員番号・他の希望部署は無い", { x: 5.0, y: 4.82, w: 3.7, h: 0.26, fontSize: 8.5, color: HEX.accent6 });
    field(s, 5.0, 5.12, 3.65, "対象の募集", "設備保全  ▼", { lw: 1.1 });
    T(s, "コメント (採用否は理由が必須)", { x: 5.0, y: 5.46, w: 3.7, h: 0.26, fontSize: 9.5, color: "4A5A60" });
    s.addShape(pres.shapes.RECTANGLE, { x: 5.0, y: 5.72, w: 3.65, h: 0.4, fill: { color: "FFFFFF" }, line: { color: "9FB3B8", width: 1 }, objectName: nm("ta") });
    button(s, 5.0, 6.25, 1.7, "採用可", R.dept);
    button(s, 6.95, 6.25, 1.7, "採用否", HEX.accent6);
    note(s, 9.15, 1.3, 1, "左は自部署の募集 (職種ごとに 1 行)。登録・更新はフロー F3 が自部署の行として書き、部署マスターに「募集あり」を付ける", 3.75, R.dept);
    note(s, 9.15, 2.5, 2, "右は自部署に公開された申請 (写し)。他部署に公開された分や、公開前の申請は無い", 3.75, R.dept);
    note(s, 9.15, 3.55, 3, "写しは公開された項目だけ。働き方支援が非表示にした項目は欄ごと無い", 3.75, R.dept);
    note(s, 9.15, 4.55, 4, "採用可 (対象の募集を選ぶ) / 採用否はフロー F4 が部署と状態を確かめて書く (二重回答・他部署の回答・自分の申請は断る)", 3.75, R.dept);
    note(s, 9.15, 5.75, 5, "判断済みの行は結果と、その後 (他部署で決定・終了) を表示。ボタンは押せない", 3.75, R.dept);
  }
  {
    const s = content("画面 C (審査のとき): 審査と条件 (働き方支援)", "2 設計: 画面");
    win(s, 0.45, 1.2, 8.4, 5.6, "再雇用支援 — 審査と条件   [自分の申請へ]", R.hr);
    T(s, "申請の一覧", { x: 0.65, y: 1.68, w: 2.0, h: 0.3, fontSize: 11.5, bold: true, color: R.hr });
    field(s, 2.3, 1.68, 2.3, "状態", "審査待ち  ▼", { lw: 0.5 });
    [["#38 井上 隆", "審査待ち", R.app, true], ["#41 小林 誠", "審査待ち", R.app], ["#5 清水 正", "部署判断待ち", R.dept], ["#8 池田 幸子", "本人確認待ち", R.hr], ["#12 山田 花", "条件見直し", HEX.accent2], ["#7 森 恵子", "合意", R.dept]].forEach(([n, st, c, sel], i) => {
      const y = 2.05 + i * 0.38;
      box(s, 0.65, y, 3.95, 0.33, sel ? "FCE3D2" : (i % 2 ? "FFFFFF" : HEX.lt2), { square: true });
      T(s, n, { x: 0.75, y, w: 1.8, h: 0.33, fontSize: 10, bold: !!sel, valign: "middle" });
      chip(s, 2.9, y + 0.04, st, c, 1.6, 0.25, 9);
    });
    T(s, "#38 井上 隆 (総務部 → 製造部・総務部 / 規程 D)", { x: 0.65, y: 4.42, w: 3.95, h: 0.3, fontSize: 9.5, bold: true, color: HEX.dk2 });
    T(s, "全項目: 社員番号 100221 / 希望 設備保全・週 3 日 / 資格 第二種電気工事士 / スキル … / 自己PR … / 希望賃金 230,000 / 健康 … / 家庭 … / 連絡先 …", { x: 0.65, y: 4.72, w: 3.95, h: 1.05, fontSize: 8.5, color: HEX.dk1 });
    T(s, "審査メモ: (働き方支援だけが見る欄)", { x: 0.65, y: 5.9, w: 3.95, h: 0.3, fontSize: 9, color: MUTED });
    s.addShape(pres.shapes.LINE, { x: 4.8, y: 1.68, w: 0, h: 5.0, line: { color: "D5DEE1", width: 1 }, objectName: nm("ln") });
    T(s, "④ 審査: 部署に非表示にする項目", { x: 5.0, y: 1.68, w: 3.7, h: 0.3, fontSize: 11.5, bold: true, color: R.hr });
    [["希望賃金", true], ["健康上の配慮", true], ["家庭の事情", true], ["私用の連絡先", true], ["社員番号", true], ["自己PR", false], ["保有資格", false], ["氏名", false]].forEach(([n, on], i) => {
      const x = 5.0 + (i % 2) * 1.85, y = 2.02 + Math.floor(i / 2) * 0.3;
      s.addShape(pres.shapes.RECTANGLE, { x, y: y + 0.06, w: 0.18, h: 0.18, fill: { color: on ? R.hr : "FFFFFF" }, line: { color: R.hr, width: 1 }, objectName: nm("cb") });
      T(s, n, { x: x + 0.25, y, w: 1.55, h: 0.3, fontSize: 9.5, valign: "middle" });
    });
    T(s, "既定は公開項目設定。ここで付け外しできる", { x: 5.0, y: 3.22, w: 3.7, h: 0.25, fontSize: 8.5, color: MUTED });
    T(s, "部署に見える内容 (製造部に出る写し)", { x: 5.0, y: 3.5, w: 3.7, h: 0.3, fontSize: 10.5, bold: true, color: HEX.dk2 });
    box(s, 5.0, 3.8, 3.65, 0.8, "FFFFFF", { line: "C9D6D9", square: true });
    T(s, "氏名: 井上 隆 / 所属: 総務部 / 規程: D / 希望職種: 設備保全 / 週 3 日 / 資格 … / スキル … / 自己PR …", { x: 5.1, y: 3.83, w: 3.45, h: 0.75, fontSize: 8.5 });
    T(s, "応募条件のチェック (希望部署の募集と照合)", { x: 5.0, y: 4.68, w: 3.7, h: 0.3, fontSize: 10.5, bold: true, color: HEX.dk2 });
    box(s, 5.0, 4.98, 3.65, 0.78, "E6F4EA", { square: true });
    T(s, "製造部 設備保全: ✓ 規程 D ✓ 週 3 日 (2〜5) ✓ 職種\n総務部 事務: ✓ 規程 D ✕ 職種 (設備保全 ≠ 事務)", { x: 5.1, y: 5.0, w: 3.5, h: 0.74, fontSize: 9 });
    button(s, 5.0, 5.9, 1.1, "公開", R.hr); button(s, 6.2, 5.9, 1.1, "差戻し", HEX.accent6); button(s, 7.4, 5.9, 1.25, "取下げ", "8A9AA0");
    T(s, "右側は状態に合う操作だけが出る (次のページ)", { x: 5.0, y: 6.3, w: 3.7, h: 0.3, fontSize: 8.5, color: MUTED });
    note(s, 9.15, 1.3, 1, "左で申請を選ぶと、全項目と審査メモが出る (別の画面は作らない)。一覧は状態 11 個で絞る", 3.75, R.hr);
    note(s, 9.15, 2.4, 2, "非表示のチェックは働き方支援が手で付け外しする。既定は公開項目設定。結果は審査メモに残る (本人の行には置かない)", 3.75, R.hr);
    note(s, 9.15, 3.6, 3, "「部署に見える内容」で、写しに入る値を公開前に目で確かめる", 3.75, R.hr);
    note(s, 9.15, 4.6, 4, "応募条件のチェックは、希望部署の募集 (規程・週日数・職種・募集中か) と照らした結果を表示。判断は人がする", 3.75, R.hr);
    note(s, 9.15, 5.7, 5, "公開 / 再公開 / 差戻し / 取下げ はフロー F2。遷移表に合わない操作は出ない", 3.75, R.hr);
  }
  {
    const s = content("画面 C (判断の後): 受入部署の決定・条件・契約書", "2 設計: 画面");
    win(s, 0.45, 1.2, 8.4, 5.6, "再雇用支援 — 審査と条件   [自分の申請へ]", R.hr);
    T(s, "#38 井上 隆 (状態: 条件作成待ち)", { x: 0.65, y: 1.68, w: 3.95, h: 0.3, fontSize: 11, bold: true, color: R.hr });
    T(s, "⑤ 部署の判断", { x: 0.65, y: 2.05, w: 3.9, h: 0.3, fontSize: 10.5, bold: true, color: HEX.dk2 });
    [["製造部", "採用可 (設備保全) 9/14", R.dept], ["総務部", "採用否 9/13「職種が合わない」", HEX.accent6]].forEach(([d, r, c], i) => {
      box(s, 0.65, 2.38 + i * 0.4, 3.95, 0.36, i % 2 ? "FFFFFF" : HEX.lt2, { square: true });
      chip(s, 0.75, 2.43 + i * 0.4, d, c, 0.9, 0.26, 9);
      T(s, r, { x: 1.75, y: 2.38 + i * 0.4, w: 2.8, h: 0.36, fontSize: 9.5, valign: "middle" });
    });
    field(s, 0.65, 3.3, 3.95, "受入部署 (決定) *", "製造部  ▼ (採用可の部署から)", { lw: 1.4 });
    T(s, "⑥ 雇用条件 (版 1 を作る)", { x: 0.65, y: 3.75, w: 3.9, h: 0.3, fontSize: 10.5, bold: true, color: HEX.dk2 });
    [["週日数・時間", "3 日・7.5 時間"], ["月額・期間", "216,000 円・12 か月"], ["業務内容", "設備の点検・修理"], ["勤務地・開始日", "工場・2027/4/1"]].forEach(([l, v], i) => field(s, 0.65, 4.08 + i * 0.34, 3.95, l, v, { lw: 1.2 }));
    button(s, 0.65, 5.5, 1.75, "条件確認を依頼", R.hr);
    T(s, "初回の提示で、受入部署以外の写しは閉じる (他部署で決定)", { x: 0.65, y: 5.9, w: 3.95, h: 0.45, fontSize: 8.5, color: MUTED });
    s.addShape(pres.shapes.LINE, { x: 4.8, y: 1.68, w: 0, h: 5.0, line: { color: "D5DEE1", width: 1 }, objectName: nm("ln") });
    T(s, "⑦ 条件の履歴と本人の回答", { x: 5.0, y: 1.68, w: 3.7, h: 0.3, fontSize: 10.5, bold: true, color: HEX.dk2 });
    [["版 1", "週 4 日・228,000 円", "否認 9/16「週 3 日を希望」", HEX.accent6], ["版 2", "週 3 日・216,000 円", "取消 9/17 (入力ミス)", "9AA8AD"], ["版 3", "週 3 日・216,000 円・5/1", "承諾 9/22", R.dept]].forEach(([v, c, r, col], i) => {
      box(s, 5.0, 2.02 + i * 0.5, 3.65, 0.46, i % 2 ? "FFFFFF" : HEX.lt2, { square: true });
      chip(s, 5.08, 2.12 + i * 0.5, v, R.hr, 0.6, 0.26, 9);
      T(s, c, { x: 5.75, y: 2.02 + i * 0.5, w: 1.6, h: 0.46, fontSize: 8.5, valign: "middle" });
      T(s, r, { x: 7.35, y: 2.02 + i * 0.5, w: 1.3, h: 0.46, fontSize: 8.5, valign: "middle", color: col, bold: true });
    });
    button(s, 5.0, 3.6, 1.75, "取消して作り直す", "8A9AA0", { disabled: true });
    T(s, "本人確認待ちのときだけ押せる (最新の版が未回答)", { x: 5.0, y: 3.98, w: 3.65, h: 0.3, fontSize: 8.5, color: MUTED });
    T(s, "⑧ 契約書", { x: 5.0, y: 4.4, w: 3.7, h: 0.3, fontSize: 10.5, bold: true, color: HEX.dk2 });
    box(s, 5.0, 4.72, 3.65, 0.7, HEX.lt2, { square: true });
    T(s, "状態が「合意」になると押せる。できた PDF は本人だけが開ける。印刷・押印は手作業", { x: 5.1, y: 4.75, w: 3.45, h: 0.65, fontSize: 9 });
    button(s, 5.0, 5.5, 1.75, "契約書を作成", R.dept, { disabled: true });
    button(s, 6.9, 5.5, 1.75, "取下げ", "8A9AA0");
    note(s, 9.15, 1.3, 1, "右側は状態で変わる: 審査待ち → ④、部署判断待ち → ⑤ + 再公開、条件作成待ち / 条件見直し → ⑥、本人確認待ち → ⑦ (閲覧)、合意 → ⑧、終了 → 閲覧だけ", 3.75, R.hr);
    note(s, 9.15, 2.7, 2, "採用可が複数のときは受入部署を 1 つ決めてから条件を出す (手作業)。決めた部署は申請と条件履歴に残る", 3.75, R.hr);
    note(s, 9.15, 3.8, 3, "条件は版を重ねる (F5)。本人が否認したら理由を見て次の版を入れる。回答前に直したいときは取消して作り直す (取消も残る)", 3.75, R.hr);
    note(s, 9.15, 5.0, 4, "「契約書を作成」(F7) は状態が合意のときだけ。受入部署の写しはここで終了になる", 3.75, R.hr);
    note(s, 9.15, 6.0, 5, "取下げは契約書発行済以外のどの状態からも (理由区分を選ぶ)", 3.75, R.hr);
  }
  {
    const s = content("画面 C の右側は状態で変わる (誤操作を防ぐ)", "2 設計: 画面");
    table(s, [
      ["申請の状態", "右側に出るもの", "押せるボタン (呼ぶフロー)"],
      ["審査待ち / 差戻し", "④ 非表示項目のチェック・部署に見える内容・応募条件のチェック", "公開 / 差戻し / 取下げ (F2)"],
      ["部署判断待ち", "⑤ 部署ごとの回答状況 (判断待ち / 採用可 / 採用否)", "再公開 (未判断の部署だけ) / 差戻し / 取下げ (F2)"],
      ["条件作成待ち / 条件見直し", "⑤ の結果・受入部署の決定・⑥ 条件の入力・⑦ 履歴", "条件確認を依頼 (F5) / 差戻し / 取下げ (F2)"],
      ["本人確認待ち", "⑦ 履歴 (最新の版が提示中)", "取消して作り直す (F5) / 取下げ (F2)"],
      ["合意", "⑦ 履歴 (承諾した版)・⑧", "契約書を作成 (F7) / 取下げ (F2)"],
      ["契約書発行済 / 不採用 / 取下げ / 移行済", "全項目と履歴 (閲覧だけ)", "不採用・取下げ: 差戻し (F2) で再提出に戻せる"],
    ], { x: 0.45, y: 1.15, w: 12.45, colW: [2.9, 5.6, 3.95], fs: 11.5, hfs: 12 });
    box(s, 0.45, 4.9, 12.45, 1.9, HEX.lt2);
    T(s, "画面を増やさない決めごと", { x: 0.65, y: 5.0, w: 6, h: 0.35, fontSize: 13, bold: true, color: C.accent1 });
    T(s, [
      { text: "役割 1 つ = 画面 1 つ。他の役割の操作はその画面に存在しない (権限の確かめ方が単純になる)。2 画面に減らすと役割の表示制御が 1 画面に混ざるので 3 が下限", options: { bullet: true, breakLine: true } },
      { text: "一覧と詳細は 1 画面の中。申請前 / 申請後、状態ごとの操作は表示の切り替え", options: { bullet: true, breakLine: true } },
      { text: "マスター・公開項目設定・契約書のひな形はリスト / ライブラリを直接編集 (画面なし)。CSV はライブラリに置く (画面なし)", options: { bullet: true } },
    ], { x: 0.65, y: 5.4, w: 12.1, h: 1.4, fontSize: 11.5, paraSpaceAfter: 4 });
  }
  {
    const s = content("画面の部品と動き (式の要点)", "2 設計: 画面");
    table(s, [
      ["画面", "部品", "動き (式の要点)"],
      ["共通", "最初の画面", "App.StartScreen: 役割リストを Lower(User().Email) で引き、働き方支援 → C、受入担当 → B、それ以外 → A。B・C には「自分の申請へ」"],
      ["A", "申請フォーム", "氏名・アカウントは User().FullName / User().Email (編集不可)。社員番号は IsMatch で数字 6 桁。希望部署は 部署マスター (募集あり = はい)。希望勤務日数は選んだ規程の下限〜上限。必須がそろうまでボタン無効"],
      ["A", "状況・条件・履歴", "申請 (自分の行) を読む。条件履歴を申請ID で絞り、最新の版を上に。承諾 / 否認は状態 = 提示中 の最新版にだけ出す"],
      ["B", "募集", "部署募集 (自部署の行) を一覧 → 選ぶと編集。規程パターンは複数選択。登録・更新は F3"],
      ["B", "公開された申請", "部署向け写し (自部署に公開された行)。状態が 判断待ち のときだけ採用可 / 採用否 (F4)。採用可は対象の募集を選ぶ"],
      ["C", "一覧", "申請を状態で絞る (Filter は委任できる式だけ: 状態・申請日・ID)。一覧は左、詳細は右"],
      ["C", "非表示項目・プレビュー", "公開項目設定の既定を初期値に、審査メモの「部署に非表示にする項目」を複数選択で付け外し。写しに入る値をその場で表示"],
      ["C", "応募条件のチェック", "希望部署 × 募集 (募集中) ごとに、規程パターン ∈ 受入れ可能パターン / 希望勤務日数が下限〜上限 / 希望職種 = 募集の職種 を照らして ○ / × / 募集なし を画面の式で表示 (判断は人)。公開のときに F2 が結果を審査メモへ"],
      ["C", "受入部署・条件・契約書", "受入部署は写しで 採用可 の部署から選ぶ。状態で表示と押せるボタンを切り替える (前のページ)"],
    ], { x: 0.45, y: 1.15, w: 12.45, colW: [0.9, 2.4, 9.15], fs: 10.5, hfs: 12 });
  }

  /* ============================================================ 4. リスト設計 */
  pres.addSection({ title: "2 設計: リスト" });
  
  {
    const s = content("リスト一覧 (10) とライブラリ (2)", "2 設計: リスト");
    table(s, [["#", "リスト", "格納するデータ", "見られる人", "書く人", "行の権限"], ...D.LISTS.map((l) => [String(l.id), l.name, l.data, l.see, l.write, l.row])],
      { x: 0.45, y: 1.1, w: 12.45, colW: [0.5, 1.7, 3.85, 2.4, 2.35, 1.65], fs: 9, hfs: 10.5 });
  }
  {
    const s = content("リストの列 (1/2): 申請・写し・条件履歴・募集・審査メモ", "2 設計: リスト");
    table(s, [["リスト", "列"], ...D.LISTS.slice(0, 5).map((l) => [l.name, l.cols])], { x: 0.45, y: 1.15, w: 12.45, colW: [1.9, 10.55], fs: 10.5, hfs: 12 });
    T(s, "働き方支援だけが見る控え (非表示項目・チェック結果・メモ) は審査メモに置き、本人の行 (申請・条件履歴) には置かない。写しは申請の値の写しなので、直したら再公開で入れ直す", { x: 0.45, y: 6.45, w: 12.45, h: 0.5, fontSize: 11, bold: true, color: C.accent1 });
  }
  {
    const s = content("リストの列 (2/2): マスター・設定・ログ・ライブラリ", "2 設計: リスト");
    table(s, [["リスト", "列"], ...D.LISTS.slice(5).map((l) => [l.name, l.cols])], { x: 0.45, y: 1.15, w: 12.45, colW: [2.2, 10.25], fs: 10.5, hfs: 12 });
    T(s, "部署マスター・役割・規程パターンは全員が読める (選択肢と役割の判定)。公開項目設定・監査ログ・CSV 取込は働き方支援だけ。行の権限を付ける 5 つのリストは版を作らない", { x: 0.45, y: 6.45, w: 12.45, h: 0.5, fontSize: 11, bold: true, color: C.accent1 });
  }
  {
    const s = content("リストの関係 (申請を中心に)", "2 設計: リスト");
    const B = (x, y, w, h, name, sub, c = LST, fill = "FFFFFF") => { box(s, x, y, w, h, fill, { line: c, lw: 1.5, shadow: true }); icon(s, "list", x + 0.12, y + 0.12, 0.36, c); T(s, name, { x: x + 0.55, y: y + 0.1, w: w - 0.65, h: 0.4, fontSize: 12.5, bold: true, color: c, valign: "middle" }); T(s, sub, { x: x + 0.15, y: y + 0.55, w: w - 0.3, h: h - 0.6, fontSize: 9.5, color: HEX.dk1 }); };
    B(5.15, 2.9, 3.0, 1.5, "申請", "1 人 1 行 (進行中)。状態・受入部署 (決定) を持つ", HEX.accent2, "FDF1EA");
    B(0.6, 1.3, 3.0, 1.3, "部署向け写し", "申請 × 希望部署 ごとに 1 行。公開項目の値 + 採用可否。終了で閉じる");
    B(0.6, 3.0, 3.0, 1.3, "審査メモ", "申請 ごとに 1 行。非表示項目・チェック結果・メモ (働き方支援だけ)", "7D8E94");
    B(0.6, 4.7, 3.0, 1.3, "条件履歴", "申請 × 版 ごとに 1 行 (受入部署・諾否を記録)");
    B(9.7, 1.3, 3.0, 1.3, "部署募集", "部署 × 職種 ごとに募集 (応募条件)", R.dept);
    B(9.7, 3.0, 3.0, 1.3, "部署マスター / 役割 / 規程パターン", "選択肢と役割の判定。募集あり の印", "7D8E94");
    B(9.7, 4.7, 3.0, 1.3, "契約書 (ライブラリ)", "申請 ごとに PDF (版つき)", TOOL.pdf);
    B(5.15, 5.2, 3.0, 1.15, "監査ログ", "すべての操作と権限の付け外し", "7D8E94");
    const rel = (x1, y1, x2, y2, t, tx, ty) => { arrow(s, x1, y1, x2, y2, "7D8E94", { w: 1.5, noHead: true }); if (t) { box(s, tx, ty, 1.5, 0.28, "FFFFFF", { square: true }); T(s, t, { x: tx, y: ty, w: 1.5, h: 0.28, fontSize: 9.5, bold: true, color: "7D8E94", align: "center", valign: "middle" }); } };
    rel(5.15, 3.3, 3.6, 1.95, "1 — n (部署)", 3.65, 2.5); rel(5.15, 3.65, 3.6, 3.65, "1 — 1", 3.65, 3.5); rel(5.15, 4.0, 3.6, 5.35, "1 — n (版)", 3.65, 4.55);
    rel(8.15, 3.3, 9.7, 1.95, "希望部署で照合 (④)", 8.2, 2.5); rel(8.15, 3.65, 9.7, 3.65, "選択肢", 8.2, 3.5); rel(8.15, 4.0, 9.7, 5.35, "1 — 1 (合意後)", 8.2, 4.55);
    rel(6.65, 4.4, 6.65, 5.2, "", 0, 0);
    T(s, "希望部署に 2 つ選ぶと写しが 2 行できる。いずれかが採用可なら条件へ進み、受入部署を決めた時点で他部署の写しは閉じる (他部署で決定)", { x: 0.45, y: 6.55, w: 12.45, h: 0.4, fontSize: 11.5, bold: true, color: C.accent1 });
  }

  /* ============================================================ 5. 権限設計 */
  pres.addSection({ title: "2 設計: 権限" });
  
  perm.V.apps.rowListNames = ["申請", "部署向け写し", "条件履歴", "部署募集", "契約書"];
  perm.V.apps.auto = [
    ["申請が入った (F1)", "申請", "本人に「閲覧」(初回だけ)", "app"],
    ["募集が入った (F3)", "部署募集", "自部署のグループに「閲覧」", "dept"],
    ["希望部署に公開した (F2)", "写し", "公開先の部署のグループに「閲覧」(写しは版を残さない)", "dept"],
    ["条件を提示した (F5)", "条件履歴", "本人に「閲覧」(版ごと)", "app"],
    ["契約書ができた (F7)", "契約書", "本人に「閲覧」", "app"],
    ["採用否・他部署で決定・終了・差戻し・取下げ", "写し", "値を消して、部署の閲覧を外す (F2/F4/F5/F7。行は判断の記録として残る)", "ban"],
    ["非表示項目を変えて再公開 (F2)", "写し", "未判断の部署の写しだけ、公開してよい項目の値に入れ直す", "ban"],
  ];
  perm.V.apps.expect = [["本人 A", "A の申請・条件履歴・契約書だけ"], ["本人 B", "A のものは見えない"], ["受入部署 X", "X の募集と、X に公開中の写しだけ"], ["受入部署 Y", "X に公開されたものは見えない"], ["働き方支援", "すべて (監査ログは閲覧だけ)"]];
  const P2 = perm.add(ctx, "apps", "2 設計: 権限");
  P2.layers();
  P2.auto();
  {
    const s = content("行の権限 (誰に・どの行に・何を)", "2 設計: 権限");
    table(s, [
      ["リスト", "本人", "受入部署 (グループ)", "働き方支援 (グループ)", "付ける / 外すとき"],
      ["申請", "自分の行に閲覧", "-", "リストに編集", "F1 で付ける。外さない"],
      ["部署向け写し", "-", "公開中の行に閲覧", "リストに編集", "F2 で付ける。採用否・他部署で決定・終了・差戻し・取下げで外す (値も消す)"],
      ["条件履歴", "自分の行 (版ごと) に閲覧", "-", "リストに編集", "F5 で付ける。外さない"],
      ["部署募集", "-", "自部署の行に閲覧", "リストに編集", "F3 で付ける。外さない"],
      ["契約書 (ライブラリ)", "自分の PDF に閲覧", "-", "ライブラリに編集", "F7 で付ける。外さない"],
      ["審査メモ / 公開項目設定 / CSV 取込", "-", "-", "リストに編集", "構築時に 1 回 (管理者)"],
      ["監査ログ", "-", "-", "リストに閲覧 (書くのはフロー用アカウントだけ)", "構築時に 1 回 (管理者)"],
      ["部署マスター / 役割 / 規程パターン", "リストに閲覧", "リストに閲覧", "リストに編集", "構築時に 1 回 (管理者)"],
    ], { x: 0.45, y: 1.15, w: 12.45, colW: [2.95, 1.9, 2.1, 2.3, 3.2], fs: 10.5, hfs: 12 });
    T(s, "「閲覧」は見るだけ (権限を変える「アクセス許可の管理」を含まない)。本人・部署はどのリストにも書けない。外すときは「権限を外す → 値を消す」の順。行の権限を付けるリストは版を作らない", { x: 0.45, y: 6.4, w: 12.45, h: 0.55, fontSize: 11, bold: true, color: C.accent1 });
  }
  {
    const s = content("部署に見せる項目: 既定と、働き方支援の手動制御", "2 設計: 権限");
    table(s, [["項目", "入れる人", "必須", "既定で部署に公開", "区分"], ...D.FIELDS.map(([n, who, req, pub, kind]) => [n, who, req ? "●" : "○", pub === null ? { text: "写しに持たない", options: { color: "7D8E94", bold: true } } : { text: pub ? "公開" : "非公開", options: { color: pub ? R.dept : HEX.accent6, bold: true } }, kind])],
      { x: 0.45, y: 1.1, w: 7.3, colW: [2.1, 1.5, 0.7, 1.7, 1.3], fs: 9.5, hfs: 10.5 });
    const F = [["list", LST, "公開項目設定 (既定)", "項目ごとに 公開 / 非公開。働き方支援がリストで直す"], ["hand", MAN, "申請ごとの付け外し (画面 C)", "既定を初期値に、働き方支援が申請ごとにチェックを変え、部署に見える内容を確かめる"], ["pa", PA, "公開 / 再公開 (F2)", "非表示でない項目だけで写しを作る。再公開は未判断の部署の写しに入れ直す"], ["eye", R.dept, "部署が見る写し", "非表示の項目は欄ごと無い。版も残さないので過去の値も無い。希望部署は常に無い"]];
    F.forEach(([k, c, h, d], i) => {
      const y = 1.2 + i * 1.35;
      box(s, 8.0, y, 4.9, 1.15, "FFFFFF", { line: c, lw: 1.25, shadow: true });
      icon(s, k, 8.15, y + 0.3, 0.55, c);
      T(s, h, { x: 8.85, y: y + 0.1, w: 3.95, h: 0.4, fontSize: 12.5, bold: true, color: c });
      T(s, d, { x: 8.85, y: y + 0.5, w: 3.95, h: 0.6, fontSize: 10.5 });
      if (i < 3) arrow(s, 10.45, y + 1.15, 10.45, y + 1.35, "7D8E94");
    });
    T(s, "社員番号・アカウント・機微 (賃金・健康・家庭・連絡先) は既定で非公開。公開に変えるのも働き方支援の手動 (監査ログに残る)。他の希望部署は部署に渡さない", { x: 0.45, y: 6.6, w: 12.45, h: 0.4, fontSize: 11, bold: true, color: C.accent1 });
  }
  {
    const s = content("写しの寿命 — いつ誰に見えて、いつ消えるか", "2 設計: 権限");
    const st = [["F2 公開", "希望部署ごとに写しを作り、その部署に閲覧", R.hr, "判断待ち"], ["F4 採用否", "その部署の写しを閉じる (値を消し、閲覧を外す)", R.dept, "採用否"], ["F5 受入部署の決定", "受入部署以外の写しを閉じる", R.hr, "他部署で決定"], ["F7 契約書 / 不採用 / 差戻し / 取下げ", "残る写しをすべて閉じる", R.hr, "終了 / 取消"]];
    st.forEach(([h, d, c, state], i) => {
      const x = 0.45 + i * 3.15;
      box(s, x, 1.4, 2.95, 2.5, "FFFFFF", { line: c, lw: 1.5, shadow: true });
      num(s, x + 0.15, 1.52, i + 1, c, 0.36);
      T(s, h, { x: x + 0.6, y: 1.5, w: 2.25, h: 0.5, fontSize: 12, bold: true, color: c, valign: "middle" });
      T(s, d, { x: x + 0.15, y: 2.15, w: 2.65, h: 1.0, fontSize: 11 });
      chip(s, x + 0.15, 3.3, "写しの状態: " + state, LST, 2.65, 0.32, 10);
      if (i < 3) arrow(s, x + 2.95, 2.65, x + 3.15, 2.65);
    });
    box(s, 0.45, 4.2, 12.45, 2.6, HEX.lt2);
    T(s, "一言で", { x: 0.65, y: 4.3, w: 3, h: 0.35, fontSize: 13, bold: true, color: C.accent1 });
    T(s, [
      { text: "部署に見えるのは「公開してから、その部署が採用否を出すか、受入部署が決まるか、終了するまで」。終了状態 (契約書発行済・不採用・取下げ) では部署に見える写しは必ず 0 件", options: { bullet: true, breakLine: true } },
      { text: "写しの行そのものは、採用可否の記録として働き方支援だけが見る形で残る (値は消え、部署の閲覧は外れる)", options: { bullet: true, breakLine: true } },
      { text: "部署が判断した写しは再公開で変えない。公開後に内容を直すときは差戻し → 本人が再提出 → 公開し直す", options: { bullet: true, breakLine: true } },
      { text: "固有の権限の数: 申請 1 件あたり 申請 1・写し (希望部署の数)・条件履歴 (版の数)・契約書 1。年 100 件なら 1 リストあたり年 100〜300 (推奨 5,000 の内側)", options: { bullet: true } },
    ], { x: 0.65, y: 4.7, w: 12.1, h: 2.05, fontSize: 11.5, paraSpaceAfter: 4 });
  }
  {
    const s = content("手で設定するもの — 最初に 1 回と、人が変わったとき", "2 設計: 権限");
    const cols = [
      ["最初に 1 回 (構築のとき)", R.admin, "admin", "管理者", [
        "再雇用支援専用のサイトを作り、所有者を管理者とフロー用アカウントにする。所有者以外がサイトに人を招待できないようにする (Set-SPOSite -DisableSharingForNonOwners)",
        "リストごとに継承を切り、働き方支援グループに編集 (監査ログは閲覧)。選択肢のリスト (部署・役割・規程) は全社員に閲覧。行の権限を付ける 5 リストは「版を作らない」",
        "グループを作る (働き方支援・部署ごと・全社員)。アプリを全社員のグループに共有し、フローの実行のみのユーザーも同じグループ。Office 365 Users の接続だけ「実行する人が指定」",
        "共有メールボックスを作り、フロー用アカウントに「メールボックス所有者として送信」。機微を扱う手順を「セキュリティで保護された入力 / 出力」にする",
      ]],
      ["人が変わったとき (運用)", R.hr, "hr", "働き方支援担当", [
        "受入担当の追加・異動・退職: 役割リストを直す (有効 = いいえ で外す)。グループは F9 が合わせる",
        "働き方支援担当の交代: 役割リストを直す。フロー用アカウントの保持者が変わるときはパスワードを変える",
        "部署に見せる項目の既定を変える: 公開項目設定を直す (進行中の申請は再公開で反映)",
        "部署・規程パターンを足す・変える: リストを直す (CSV でも可)。契約書のひな形を直す: ライブラリのひな形を差し替える",
      ]],
    ];
    cols.forEach(([h, c, k, who, items], j) => {
      const x = 0.45 + j * 6.35;
      box(s, x, 1.25, 6.1, 4.45, "FFFFFF", { line: c, lw: 1.5 });
      icon(s, k, x + 0.2, 1.4, 0.6, c);
      T(s, h, { x: x + 0.95, y: 1.37, w: 5, h: 0.4, fontSize: 15, bold: true, color: c });
      T(s, who, { x: x + 0.95, y: 1.75, w: 5, h: 0.3, fontSize: 11, color: MUTED });
      items.forEach((t, i) => { mark(s, x + 0.25, 2.25 + i * 0.86, "manual", 0.3); T(s, t, { x: x + 0.65, y: 2.18 + i * 0.86, w: 5.3, h: 0.84, fontSize: 10.5, valign: "middle" }); });
    });
    box(s, 0.45, 5.85, 12.45, 1.05, "FDECEA");
    icon(s, "ban", 0.6, 6.08, 0.6, HEX.accent6);
    T(s, "しないこと", { x: 1.35, y: 5.92, w: 3, h: 0.32, fontSize: 13, bold: true, color: HEX.accent6 });
    T(s, "行ごとの権限を手で付ける・外す / グループのメンバーを手で直す (役割リストを直す) / 「共有」で人に送る (共有すると、その行の継承が自動で切れる) / リストの権限をその場の判断で変える", { x: 1.35, y: 6.22, w: 11.4, h: 0.62, fontSize: 11.5, color: HEX.accent6 });
  }
  P2.check();
  {
    const s = content("残るリスク — 技術的にすべてを読める人と、その縛り方", "2 設計: 権限");
    const rows = [
      ["key", "フロー用アカウントの保持者", "行の権限を付けるためにリストのフルコントロールを持つ。保持者は働き方支援の責任者 1 名にし、IT 管理者には渡さない。パスワードの保管とサインインの記録を点検する"],
      ["history", "フローの実行履歴", "既定では入力・出力が残り、フローの所有者が読める。機微を扱う手順は「セキュリティで保護された入力 / 出力」にして値を残さない。所有者はフロー用アカウントだけ (ベンダーの共同所有は納品時に外す)"],
      ["admin", "SharePoint・環境の管理者", "SharePoint と Power Platform の管理者は技術上すべてを読める。該当者を最小にし、監査の対象にする (この設計で無くすことはできない)"],
      ["mail", "共有メールボックス", "送信済みに申請ID と宛先が残る。フルアクセスは働き方支援だけ、フロー用アカウントは送信だけ。本文は申請ID とリンクだけ"],
      ["doc", "契約書の一時ファイル", "PDF に変換する途中の HTML はフロー用アカウントの OneDrive にできる。変換後 (失敗しても) 消す。名前は申請ID だけ"],
    ];
    rows.forEach(([k, h, d], i) => {
      const y = 1.2 + i * 1.08;
      box(s, 0.45, y, 12.45, 0.98, i % 2 ? "FFFFFF" : HEX.lt2, { square: true });
      icon(s, k, 0.6, y + 0.22, 0.52, HEX.accent5);
      T(s, h, { x: 1.3, y, w: 3.0, h: 0.98, fontSize: 12.5, bold: true, valign: "middle" });
      T(s, d, { x: 4.4, y, w: 8.4, h: 0.98, fontSize: 10.5, valign: "middle" });
    });
    T(s, "制約「本人と働き方支援以外は見えてはいけない」は利用者には権限で守れる。管理の立場の人は技術上読めるので、人数を絞って記録で縛る", { x: 0.45, y: 6.65, w: 12.45, h: 0.4, fontSize: 11, bold: true, color: C.accent2 });
  }

  /* ============================================================ 6. フロー設計 */
  pres.addSection({ title: "2 設計: フロー" });
  
  {
    const s = content("申請の状態 (11) と、変える操作", "2 設計: フロー");
    const pos = { "審査待ち": [0.6, 2.0], "差戻し": [0.6, 3.9], "部署判断待ち": [3.0, 2.0], "不採用": [3.0, 3.9], "条件作成待ち": [5.4, 2.0], "取下げ": [5.4, 3.9], "本人確認待ち": [7.8, 2.0], "条件見直し": [7.8, 3.9], "合意": [10.2, 2.0], "契約書発行済": [10.2, 3.9], "移行済": [10.2, 5.5] };
    D.STATES.forEach(([n, d, who, fin]) => { const [x, y] = pos[n]; box(s, x, y, 2.1, 1.05, fin ? "F1F3F4" : "FFFFFF", { line: colOf[who], lw: 1.75, shadow: true }); chip(s, x + 0.15, y + 0.12, n, colOf[who], 1.8, 0.32, 11); T(s, d, { x: x + 0.1, y: y + 0.5, w: 1.9, h: 0.55, fontSize: 8, color: MUTED }); });
    const A = (a, b, t, o = {}) => { const [x1, y1] = pos[a], [x2, y2] = pos[b]; const horiz = y1 === y2; const sx = o.sx !== undefined ? o.sx : (horiz ? x1 + 2.1 : x1 + 1.05), sy = o.sy !== undefined ? o.sy : (horiz ? y1 + 0.5 : (y1 < y2 ? y1 + 1.05 : y1)), ex = o.ex !== undefined ? o.ex : (horiz ? x2 : x2 + 1.05), ey = o.ey !== undefined ? o.ey : (horiz ? y2 + 0.5 : (y1 < y2 ? y2 : y2 + 1.05)); arrow(s, sx, sy, ex, ey, o.c || "7D8E94", { w: 2 }); if (t) T(s, t, { x: o.tx, y: o.ty, w: o.tw || 1.4, h: 0.3, fontSize: 8.5, bold: true, color: o.c || "5B6770", align: "center" }); };
    A("審査待ち", "部署判断待ち", "F2 公開", { c: R.hr, tx: 2.05, ty: 1.65 });
    A("部署判断待ち", "条件作成待ち", "F4 採用可", { c: R.dept, tx: 4.45, ty: 1.65 });
    A("条件作成待ち", "本人確認待ち", "F5 条件を提示", { c: R.hr, tx: 6.85, ty: 1.65 });
    A("本人確認待ち", "合意", "F6 承諾", { c: R.app, tx: 9.25, ty: 1.65 });
    A("審査待ち", "差戻し", "F2 差戻し", { c: R.hr, sx: 2.1, sy: 3.05, ex: 2.1, ey: 3.9, tx: 2.2, ty: 3.3, tw: 1.1 });
    A("差戻し", "審査待ち", "F1 再提出", { c: R.app, sx: 1.2, sy: 3.9, ex: 1.2, ey: 3.05, tx: 0.0, ty: 3.3, tw: 1.1 });
    A("部署判断待ち", "不採用", "F4 全部署が否", { c: R.dept, tx: 4.15, ty: 3.3, tw: 1.2 });
    A("本人確認待ち", "条件見直し", "F6 否認", { c: R.app, sx: 9.3, sy: 3.05, ex: 9.3, ey: 3.9, tx: 9.4, ty: 3.3, tw: 0.9 });
    A("条件見直し", "本人確認待ち", "F5 次の版", { c: R.hr, sx: 8.4, sy: 3.9, ex: 8.4, ey: 3.05, tx: 7.1, ty: 3.3, tw: 1.2 });
    A("合意", "契約書発行済", "F7 契約書", { c: R.hr, tx: 11.5, ty: 3.3, sx: 11.25, sy: 3.05, ex: 11.25, ey: 3.9 });
    arrow(s, 6.45, 3.05, 6.45, 3.9, "8A9AA0", { w: 1.5, dash: "dash" }); T(s, "F2 取下げ (終了以外のどこからも)", { x: 5.3, y: 5.0, w: 2.3, h: 0.3, fontSize: 8.5, color: "8A9AA0", align: "center" });
    T(s, "本人確認待ち → F5 取消して作り直す (版 n を取消 + 版 n+1)", { x: 7.85, y: 5.0, w: 2.3, h: 0.45, fontSize: 8, color: R.hr, align: "center" });
    arrow(s, 3.0, 4.6, 2.7, 4.6, R.hr, { w: 1.5, dash: "dash" }); T(s, "不採用 / 取下げ → F2 差戻し で再提出に戻せる", { x: 0.5, y: 5.0, w: 3.7, h: 0.3, fontSize: 8, color: R.hr, align: "center" });
    T(s, "色は操作する人 (本人 紫 / 部署 緑 / 働き方支援 橙 / 自動 青)。灰の箱は終了。状態は申請の 1 列で持ち、どの変化もフローが書いて監査ログに残す", { x: 0.45, y: 6.5, w: 12.45, h: 0.45, fontSize: 11, bold: true, color: C.accent1 });
  }
  {
    const s = content("遷移表 (前の状態 × 操作 → 後の状態)", "2 設計: フロー");
    table(s, [["前の状態", "操作 (誰)", "後の状態", "写し・権限に起きること"], ...D.TRANSITIONS], { x: 0.45, y: 1.1, w: 12.45, colW: [3.0, 3.1, 1.9, 4.45], fs: 9.5, hfs: 11 });
    T(s, "表に無い組み合わせはフローが断り、監査ログに「拒否」を残す。画面はこの表に合うボタンだけを出す", { x: 0.45, y: 6.6, w: 12.45, h: 0.35, fontSize: 11, bold: true, color: C.accent1 });
  }
  {
    const s = content("通知表 (いつ・誰に・何を)", "2 設計: フロー");
    table(s, [["いつ", "宛先", "本文"], ...D.NOTIFY], { x: 0.45, y: 1.15, w: 12.45, colW: [3.2, 3.6, 5.65], fs: 11.5, hfs: 12 });
    T(s, "すべて共有メールボックスから。本文はアプリへのリンクと申請ID だけ。氏名・条件・理由などの値は書かない (読むのはアプリで)", { x: 0.45, y: 6.4, w: 12.45, h: 0.5, fontSize: 11.5, bold: true, color: C.accent1 });
  }
  {
    const s = content("フロー一覧 (9 本)", "2 設計: フロー");
    table(s, [["#", "フロー", "きっかけ", "目的", "書くリスト", "通知"], ...D.FLOWS.map((f) => [f.id, f.name, f.trigger, f.purpose, f.writes, f.notify])],
      { x: 0.45, y: 1.1, w: 12.45, colW: [0.5, 2.0, 2.5, 3.5, 2.35, 1.6], fs: 8.5, hfs: 10.5 });
    T(s, "すべて標準コネクタ (SharePoint・Office 365 Users・Office 365 Outlook・OneDrive for Business)。所有者はフロー用アカウントだけ。実行のみのユーザー = 全社員", { x: 0.45, y: 6.55, w: 12.45, h: 0.4, fontSize: 11, color: C.accent1, bold: true });
  }
  D.FLOWS.forEach((f) => {
    const s = content(`${f.id} ${f.name}`, "2 設計: フロー");
    box(s, 0.45, 1.15, 3.7, 5.75, "EAF2FB", { line: PA, lw: 1.25 });
    const L = [["目的", f.purpose], ["概要", f.summary], ["きっかけ", f.trigger], ["呼ぶ人", f.caller], ["入力", f.inputs]];
    let y = 1.25;
    L.forEach(([h, d]) => { T(s, h, { x: 0.6, y, w: 3.4, h: 0.26, fontSize: 10, bold: true, color: PA }); const lines = Math.ceil(d.length / 25); T(s, d, { x: 0.6, y: y + 0.26, w: 3.4, h: 0.27 * lines + 0.05, fontSize: 9.5 }); y += 0.26 + 0.27 * lines + 0.12; });
    box(s, 4.3, 1.15, 5.3, 5.75, "FFFFFF", { line: "C9D6D9" });
    T(s, "処理詳細 (順番)", { x: 4.45, y: 1.22, w: 5, h: 0.3, fontSize: 11.5, bold: true, color: HEX.dk2 });
    const sg = Math.min(0.78, 5.2 / f.steps.length);
    f.steps.forEach((t, i) => { num(s, 4.5, 1.62 + i * sg, i + 1, PA, 0.3); T(s, t, { x: 4.9, y: 1.58 + i * sg, w: 4.6, h: sg - 0.04, fontSize: 10, valign: "middle" }); });
    box(s, 9.75, 1.15, 3.15, 5.75, "FFFFFF", { line: "C9D6D9" });
    const Rr = [["list", LST, "書くリスト", f.writes], ["shield", HEX.accent6, "行の権限", f.perm], ["mail", TOOL.mail, "通知", f.notify], ["warn", HEX.accent5, "失敗したとき", f.fail]];
    let yy = 1.25;
    Rr.forEach(([k, c, h, d]) => { icon(s, k, 9.9, yy + 0.02, 0.34, c); T(s, h, { x: 10.35, y: yy, w: 2.4, h: 0.36, fontSize: 10.5, bold: true, color: c, valign: "middle" }); const lines = Math.ceil(d.length / 21); T(s, d, { x: 9.9, y: yy + 0.4, w: 2.85, h: 0.26 * lines + 0.05, fontSize: 9 }); yy += 0.4 + 0.26 * lines + 0.18; });
  });
  {
    const s = content("フローに共通の決めごと", "2 設計: フロー");
    const items = [["id", "呼んだ人の確認", "Office 365 Users (実行する人の接続) の Get my profile (V2) で UPN を取り、役割リスト / 申請の申請者と完全一致で照らす。対象の行は呼んだ人から引く (渡された ID は探すキー)。自分の申請への操作は断る"],
      ["key", "接続と所有者", "SharePoint・Outlook・OneDrive はフロー用アカウント、Office 365 Users だけ「実行する人が指定」。所有者はフロー用アカウントだけ。実行のみのユーザーは全社員のグループ"],
      ["shield", "行の権限", "作る → 継承を今の権限を写したまま切る (breakroleinheritance copyroleassignments=true) → 閲覧を足す (addroleassignment)。外すときは removeroleassignment → 値を消す の順"],
      ["lock", "実行履歴", "機微を扱うきっかけ・手順は「セキュリティで保護された入力 / 出力」にし、実行履歴に値を残さない"],
      ["history", "監査ログ", "状態の変化・権限の付け外し・断った操作 (拒否) を必ず書く。内容は項目名と結果だけ (機微の値は書かない)"],
      ["mail", "通知メール", "共有メールボックスから、部署ごと・本人ごとに 1 通。本文はリンクと申請ID だけ"],
      ["warn", "失敗したとき", "権限を付ける前に止まれば見えないまま (安全な側)。働き方支援にエラーメール。もう一度ボタンを押せば作り直せる (写しは入れ直し、二重にならない)"],
      ["clock", "要求の上限", "画面から呼ぶフロー (F1〜F7) は押した人の枠 (1 人 1 日 6,000)。自動のフロー (F8・F9) はフロー用アカウントの枠。F8 は 1 ファイル 1,000 行・1 日 1 ファイルまで"]];
    items.forEach(([k, h, d], i) => {
      const y = 1.12 + i * 0.72;
      box(s, 0.45, y, 12.45, 0.66, i % 2 ? "FFFFFF" : HEX.lt2, { square: true });
      icon(s, k, 0.6, y + 0.12, 0.42, HEX.dk2);
      T(s, h, { x: 1.2, y, w: 2.0, h: 0.66, fontSize: 12, bold: true, valign: "middle" });
      T(s, d, { x: 3.25, y, w: 9.55, h: 0.66, fontSize: 10, valign: "middle" });
    });
  }

  /* ============================================================ 7. CSV 取り込み・移行・環境 */
  pres.addSection({ title: "2 設計: CSV・移行・環境" });
  {
    const s = content("CSV 取り込み (マスター 3 種は F8、移行 3 種は PnP PowerShell)", "2 設計: CSV・移行・環境");
    table(s, [
      ["ファイル名の先頭", "取込先", "キー", "取り込み方"],
      ["部署マスター_", "部署マスター", "部署コード", "F8 (取込フォルダーに置く)"],
      ["役割_", "役割", "UPN (小文字)", "F8"],
      ["規程パターン_", "規程パターン", "コード", "F8"],
      ["申請_移行_", "申請 (完了した記録だけ)", "移行元ID", "PnP PowerShell (責任者)"],
      ["条件履歴_移行_", "条件履歴", "移行元ID + 版", "PnP PowerShell"],
      ["募集_移行_", "部署募集", "移行元ID", "PnP PowerShell"],
    ], { x: 0.45, y: 1.1, w: 7.6, colW: [1.7, 1.5, 1.6, 2.8], fs: 10.5, hfs: 11 });
    const F = [["hand", MAN, "1. CSV を用意して置く", "UTF-8・1 行目は列名・値にカンマ / 改行 / 引用符を含めない。「取込」フォルダーに置く (働き方支援)"], ["pa", PA, "2. F8 が取り込む", "拡張子と名前を確かめ、1 行ずつキーで探して更新・作成。結果は「結果」フォルダーへ。CSV は消す"], ["doc", HEX.dk2, "3. 結果を確かめる", "取込結果_日時.txt (行番号・キー・理由だけ) とメール。直して置き直せば再取り込み"], ["admin", R.admin, "移行データ (自由記述を含む)", "カンマ・改行・引用符を含むので PnP PowerShell (Import-Csv) で責任者が取り込む (次のページ)"]];
    F.forEach(([k, c, h, d], i) => {
      const y = 1.15 + i * 1.4;
      box(s, 8.3, y, 4.6, 1.2, "FFFFFF", { line: c, lw: 1.25, shadow: true });
      icon(s, k, 8.45, y + 0.32, 0.55, c);
      T(s, h, { x: 9.15, y: y + 0.1, w: 3.65, h: 0.4, fontSize: 12, bold: true, color: c });
      T(s, d, { x: 9.15, y: y + 0.5, w: 3.65, h: 0.65, fontSize: 10 });
    });
    T(s, "F8 は「取込」フォルダーだけを見る (結果は別のフォルダーに置くので、自分の結果で動き出さない)。上限: 1 ファイル 1,000 行・1 日 1 ファイル", { x: 0.45, y: 6.55, w: 12.45, h: 0.4, fontSize: 11, bold: true, color: C.accent1 });
  }
  {
    const s = content("AppSuite からの移行 (PnP PowerShell)", "2 設計: CSV・移行・環境");
    const st = [["csv", TOOL.excel, "書き出す", "AppSuite から申請・条件履歴・募集を CSV に書き出し、設計の列名に合わせる。申請者の M365 アカウント (UPN) の列を対応表で埋める (分からない行は空)"], ["admin", R.admin, "取り込む", "フロー用アカウントの保持者 (働き方支援の責任者) が PnP PowerShell で取り込む (Import-Csv → Add-PnPListItem -Batch)。IT 管理者はデータに触れない"], ["shield", HEX.accent6, "本人の閲覧を付ける", "UPN がある行だけ Set-PnPListItemPermission で本人に「閲覧」。UPN が空の行は働き方支援だけが見る参照データ"], ["flag", HEX.accent2, "進行中は申請し直す", "移すのは完了した記録 (状態 = 移行済) だけ。切替日に進行中の案件は移さず、本人が新システムで申請し直す (働き方支援が案内)。契約書 PDF は移さない"]];
    st.forEach(([k, c, h, d], i) => {
      const x = 0.45 + i * 3.15;
      box(s, x, 1.3, 2.9, 3.0, "FFFFFF", { line: c, lw: 1.5, shadow: true });
      num(s, x + 0.15, 1.42, i + 1, c, 0.36);
      icon(s, k, x + 1.1, 1.5, 0.7, c);
      T(s, h, { x: x + 0.15, y: 2.3, w: 2.6, h: 0.4, fontSize: 14, bold: true, align: "center", color: c });
      T(s, d, { x: x + 0.15, y: 2.75, w: 2.6, h: 1.5, fontSize: 9.5, align: "center" });
      if (i < 3) arrow(s, x + 2.9, 2.8, x + 3.15, 2.8);
    });
    box(s, 0.45, 4.55, 12.45, 2.3, HEX.lt2);
    T(s, "決めごと", { x: 0.65, y: 4.65, w: 8, h: 0.35, fontSize: 13, bold: true, color: C.accent1 });
    T(s, [
      { text: "Entra ID に社員番号が無いので、本人と結び付けるには働き方支援が対応表 (AppSuite の ID → UPN) を用意する (手作業)。対応が無い行は本人には見せない", options: { bullet: true, breakLine: true } },
      { text: "人が手で行の権限を付けることはしない: 権限はスクリプトが CSV の UPN から付ける (付けた相手は監査ログに残す)", options: { bullet: true, breakLine: true } },
      { text: "募集の移行行には、スクリプトがその部署のグループに閲覧を付ける。同じ移行元ID は上書き。PnP PowerShell はフロー用アカウントの対話サインインで動かす", options: { bullet: true, breakLine: true } },
      { text: "移行の CSV は取り込み後にローカルからも消す。移行元ID を持つので、AppSuite の記録と突き合わせられる", options: { bullet: true, breakLine: true } },
      { text: "切替日: 新しい申請は新システムだけで受ける。AppSuite は参照だけにして止める", options: { bullet: true } },
    ], { x: 0.65, y: 5.05, w: 12.1, h: 1.75, fontSize: 11.5, paraSpaceAfter: 3 });
  }
  {
    const s = content("環境・アカウント・展開", "2 設計: CSV・移行・環境");
    table(s, [
      ["事柄", "決めごと"],
      ["環境", "既定の環境で動かす (開発は開発者環境)。Dataverse を使わない前提なので、ソリューション・子フローは使わず、共通の処理 (呼んだ人の確認・権限・監査ログ・失敗メール) は 9 本に同じ形で入れる"],
      ["フロー用アカウント", "E1 のライセンス (OneDrive を初期化しておく)。再雇用支援サイトの所有者 (行の権限を付けるため)。共有メールボックスの「メールボックス所有者として送信」。保持者は働き方支援の責任者"],
      ["フローの所有者・実行者", "所有者 = フロー用アカウントだけ。実行のみのユーザー = 全社員のグループ (F1〜F7)。F8・F9 は自動 (所有者の枠で動く)。設計上の 9 本を実装で分けてもよい (F9 は作成 / 変更のきっかけと日次の 2 本など)"],
      ["グループ", "全社員のグループは Microsoft 365 のセキュリティグループ (アプリの共有・実行のみのユーザー・選択肢のリストの閲覧に使う)。部署グループは 部署_部署コード、働き方支援グループと合わせて所有者 = フロー用アカウント"],
      ["アプリの共有", "全社員のグループに「ユーザー」として共有。共同所有者は働き方支援の責任者と、保守のときだけベンダー"],
      ["DLP", "使う標準コネクタ (SharePoint・Office 365 Users・Office 365 Outlook・OneDrive for Business) を同じグループに置く"],
      ["展開 (開発 → 本番)", "アプリとフローのパッケージをエクスポート → インポート。接続・実行のみのユーザー・アプリの共有・アプリ内のフロー参照を毎回手で直す (手順書に残す)。構築・テストは本番と別のサイトで行い、確認用アカウント (本人 2・受入担当 2 部署・働き方支援 1・役割なし 1) を使う"],
      ["点検", "定期の点検 (権限設計の「確かめ方」) と、フロー用アカウントのサインインの記録の確認"],
    ], { x: 0.45, y: 1.1, w: 12.45, colW: [2.4, 10.05], fs: 11, hfs: 12 });
  }

  /* ============================================================ 3. 見積のご依頼 */
  pres.addSection({ title: "3 見積のご依頼" });
  section("3 見積のご依頼", "作業の範囲・納品物・見積の内訳の書き方・ご提案に書いていただきたいこと・ご提出", "3 見積のご依頼");
  {
    const s = content("作業の範囲 — ベンダーにお願いすること・社内で行うこと", "3 見積のご依頼");
    table(s, [
      ["工程", "ベンダーにお願いすること", "社内で行うこと"],
      ["設計", "2 章の設計を詳細化した設計書・権限設計書 (リスト・列・ビュー・画面の式・フロー 9 本の手順・接続)。契約書 PDF の体裁の確認 (実物のひな形で変換して印刷し、再現できない箇所はここで直す)", "要件の説明、設計書・画面の確認。契約書の文面 (差し込む項目に印を付けたもの) を設計の開始時に渡す"],
      ["環境の準備", "必要な権限・アカウント・設定の一覧 (フロー用アカウント・共有メールボックス・グループ・DLP・ベンダー要員のアカウント) を示す", "管理者が用意: フロー用アカウント (E1・OneDrive 初期化・サイト所有者)・共有メールボックスと Send As・全社員のグループ・ベンダー要員のアカウント (種類・人数・期間は記入)・確認用アカウント (本人 2・受入担当 2 部署・働き方支援 1・役割なし 1)・構築とテスト用の別サイト・DLP の現状"],
      ["構築", "サイト・リスト 10・ライブラリ 2・グループ・権限 (スクリプト)・アプリ (画面 3)・フロー 9 本・契約書ひな形の差し込み・CSV の様式 6 種", "マスター (部署・役割・規程) の初期データを CSV で用意。公開項目設定の既定を決める"],
      ["テスト", "機能と権限のテスト: 遷移表の全行・通知表・断るケース (P-13)・途中で止めて再実行・F3 / F8 / F9・移行 (件数と権限)・契約書 PDF (見本と比べる)。権限は役割ごとの確認用アカウントでリストを直接開いて確かめる", "受入れのテスト (業務フロー説明書の ⓪③〜⑧ と補足を通す)。契約書 PDF の合否は働き方支援が見本と比べて判定"],
      ["移行", "PnP PowerShell の移行スクリプト (申請・条件履歴・募集) と手順書。リハーサルの支援", "AppSuite からの書き出し、列合わせ、申請者アカウントの対応表。本番の取り込み (フロー用アカウントの保持者)"],
      ["引渡し", "操作説明書 (本人・受入部署・働き方支援)・運用手順書・展開手順書・説明会", "説明会への参加。フローの所有者と共同所有者の最終確認 (ベンダーを外す)"],
    ], { x: 0.45, y: 1.1, w: 12.45, colW: [1.4, 6.3, 4.75], fs: 10.5, hfs: 11.5 });
  }
  {
    const s = content("納品物", "3 見積のご依頼");
    const items = [
      ["site", "設計書・権限設計書", "リスト・列・ビュー・画面 (部品と式)・フロー (きっかけ・手順・接続)・リスト × 役割 × 権限レベルの表・行の権限をいつ付け外すかの表 (遷移表)"],
      ["gear", "構築スクリプト", "サイト・リスト・ライブラリ・グループ・権限を作り直せるもの (PnP PowerShell など)。版の設定・共有の設定を含む"],
      ["app", "アプリとフロー", "アプリ (発行済みの版と控え)・フロー 9 本の書き出し (別の環境に入れ直せる形)・展開手順書 (接続・実行のみのユーザー・共有の付け直し)"],
      ["fileimport", "移行スクリプトと CSV の様式", "PnP PowerShell の移行スクリプト (申請・条件履歴・募集)・CSV の様式 6 種 (列名・キー・値の決まり)・対応表の様式"],
      ["check", "テストの仕様と結果", "機能・権限・断るケース・失敗と再実行・移行・契約書 PDF。権限は「役割 × リスト × 見えるか」の表と、確認用アカウントで直接開いた画面の記録。遷移表の全行"],
      ["edit", "説明書", "操作説明書 (本人・受入部署・働き方支援)・運用手順書 (人が変わったとき・CSV・点検・失敗時の再実行)・説明会"],
      ["pdf", "契約書のひな形", "差し込み済みの HTML ひな形と、差し込む項目の一覧。PDF にした実物の見本"],
    ];
    items.forEach(([k, h, d], i) => {
      const y = 1.2 + i * 0.8;
      box(s, 0.45, y, 12.45, 0.7, i % 2 ? "FFFFFF" : HEX.lt2, { square: true });
      icon(s, k, 0.6, y + 0.11, 0.48, HEX.dk2);
      T(s, h, { x: 1.25, y, w: 2.8, h: 0.7, fontSize: 13, bold: true, valign: "middle" });
      T(s, d, { x: 4.1, y, w: 8.65, h: 0.7, fontSize: 10.5, valign: "middle" });
    });
    T(s, "設計書・業務フロー説明書 (この資料の 2 章のもと) は社内で作ったものを渡す。ベンダーはそれを詳細化する", { x: 0.45, y: 6.85, w: 12.45, h: 0.3, fontSize: 10.5, color: MUTED });
  }
  {
    const s = content("見積の内訳の書き方 (この形でお願いします)", "3 見積のご依頼");
    table(s, [
      ["区分", "項目", "数量", "工数 (人日)", "金額", "前提・備考"],
      ["本体", "設計の詳細化 (設計書・権限設計書・契約書 PDF の体裁確認)", "一式", "", "", ""],
      ["本体", "サイト・リスト・ライブラリ・グループ・権限 (スクリプト)", "リスト 10・ライブラリ 2", "", "", ""],
      ["本体", "アプリの画面 (1 画面ごとに分けて)", "3", "", "", ""],
      ["本体", "フロー (設計上の F1〜F9 を 1 本ごとに。失敗時の処理・再実行の安全策・共通の処理を含む。実装で本数が違えば対応を書く)", "9", "", "", ""],
      ["本体", "契約書のひな形・CSV の様式", "ひな形 1・様式 6", "", "", ""],
      ["本体", "テスト (機能・権限)", "一式", "", "", ""],
      ["本体", "移行スクリプトと移行の支援 (リハーサル 1 回)", "一式", "", "", ""],
      ["本体", "説明書・展開手順書・説明会", "一式", "", "", ""],
      ["別建て", "引渡し後の保守・問合せ対応", "(月額など)", "", "", ""],
      ["別建て", "移行の本番作業の立ち会い (必要なら)", "(日数)", "", "", ""],
    ], { x: 0.45, y: 1.15, w: 12.45, colW: [1.2, 4.9, 2.0, 1.3, 1.3, 1.75], fs: 11, hfs: 12 });
    T(s, "画面とフローは 1 つごとに分けて書く (手作業に戻すときに比べられるように)。金額の総額と、前提 (社員数・年間の申請件数・部署数) も書く", { x: 0.45, y: 6.45, w: 12.45, h: 0.5, fontSize: 11.5, bold: true, color: C.accent2 });
  }
  {
    const s = content("ご提案に書いていただきたいこと", "3 見積のご依頼");
    const items = [
      ["lock", "E1 の範囲 (標準コネクタだけ) で 2 章の設計どおりに作れることの確認。作れない箇所があれば、その箇所と代わりの案"],
      ["shield", "権限のテストのやり方と結果の示し方 (役割ごとの確認用アカウントでリストを直接開く方法、遷移表の全行と断るケースをどう確かめるか)"],
      ["pdf", "契約書の PDF (HTML → OneDrive の変換) の体裁を、最初の工程で実物で確かめる進め方"],
      ["users", "体制 (役割と人数) と、SharePoint の行の権限・REST (継承・権限の付け外し・グループ) を Power Automate から扱った実績"],
      ["sync", "展開のやり方 (既定の環境で、パッケージのエクスポート / インポート。接続・実行のみのユーザー・共有の付け直し) と、引渡し後に働き方支援担当が自分で直せる範囲"],
      ["clock", "スケジュール案 (設計・構築・テスト・移行リハーサル・引渡し) と、見積の前提・含まないもの"],
    ];
    items.forEach(([k, t], i) => {
      const y = 1.3 + i * 0.88;
      box(s, 0.45, y, 12.45, 0.75, i % 2 ? "FFFFFF" : HEX.lt2, { square: true });
      icon(s, k, 0.65, y + 0.12, 0.5, HEX.dk2);
      T(s, t, { x: 1.4, y, w: 11.3, h: 0.75, fontSize: 13, valign: "middle" });
    });
  }
  {
    const s = content("ご提出のお願い", "3 見積のご依頼");
    table(s, [
      ["項目", "内容"],
      ["ご提出いただくもの", "見積書・内訳 (「見積の内訳の書き方」の形)・ご提案 (前のページの項目)"],
      ["ご回答の期限", "(記入)"],
      ["ご提出先", "(記入)"],
      ["ご質問の受付", "(記入) までにメールで。いただいた質問と回答は、ご依頼したすべての会社に同じものをお送りする"],
      ["見積の前提の数字", "社員数 (記入)・部署数 (記入)・受入担当の人数 (記入)・年間の申請件数の見込み (記入)・同時に進む件数 (記入)・1 申請あたりの希望部署の上限 (3)・部署あたりの募集数 (記入)・AppSuite の移行件数 (記入)"],
      ["稼働の希望時期", "(記入)"],
      ["お渡しする資料", "この資料・設計書・構成図・業務フロー説明書 (PDF)。社員情報の見本は個人を特定できない値に置き換えたもの"],
      ["秘密の扱い", "お渡しする資料と見本は、お見積りの目的にだけ使う"],
    ], { x: 0.45, y: 1.15, w: 12.45, colW: [2.8, 9.65], fs: 12.5, hfs: 13 });
  }

  /* ============================================================ 4. 参考 */
  pres.addSection({ title: "4 参考" });
  {
    const s = content("手作業の一覧 (運用。見積の対象外)", "4 参考");
    const colOf2 = { "本人": R.app, "受入部署": R.dept, "働き方支援": R.hr, "働き方支援 (責任者)": R.hr, "管理者": R.admin };
    const rh = 0.33;
    D.MANUAL.forEach(([who, what, when, where], i) => {
      const y = 1.08 + i * rh;
      box(s, 0.45, y, 12.45, rh - 0.03, i % 2 ? "FFFFFF" : HEX.lt2, { square: true });
      mark(s, 0.55, y + 0.02, "manual", 0.26);
      chip(s, 0.9, y + 0.04, who, colOf2[who], 1.55, 0.22, 8.5);
      T(s, what, { x: 2.6, y, w: 7.3, h: rh - 0.03, fontSize: 9.5, valign: "middle" });
      T(s, when, { x: 9.95, y, w: 0.8, h: rh - 0.03, fontSize: 9.5, valign: "middle", color: MUTED, align: "center" });
      T(s, where, { x: 10.85, y, w: 2.0, h: rh - 0.03, fontSize: 9.5, valign: "middle", color: MUTED });
    });
    T(s, "手作業に「人が権限を付ける・グループを直す」作業は入れない (フローがする)。手作業の起点は通知メール", { x: 0.45, y: 6.75, w: 12.45, h: 0.3, fontSize: 10.5, bold: true, color: C.accent1 });
  }
  {
    const s = content("仕様上できないこと・気をつけること", "4 参考");
    table(s, [
      ["事柄", "仕様", "この設計での扱い"],
      ["列 (項目) ごとの権限", "SharePoint の権限はサイト・リスト・行まで", "見せてよい項目だけの写しを部署ごとに作る"],
      ["写し・申請の過去の値", "「閲覧」には版の表示が入っている", "行の権限を付けるリストは版を作らない。項目を伏せたら写しを入れ直す"],
      ["「共有」", "共有すると、その行の継承が自動で切れる", "共有は使わない。所有者以外はサイトに人を招待できない設定"],
      ["社員番号・部署の自動取得", "Entra ID に無い", "本人が入れる (必須)。氏名・アカウントだけ User() で自動。移行は対応表で本人に結び付ける"],
      ["フローの実行履歴", "入力・出力が所有者に見える", "機微を扱う手順は「セキュリティで保護された入力 / 出力」。所有者はフロー用アカウントだけ"],
      ["Word テンプレートへの差し込み", "プレミアムなので E1 では使えない", "HTML のひな形 → OneDrive で PDF (2MB まで)。体裁は構築の最初に実物で確かめ、崩れるなら画面から印刷"],
      ["電子署名", "SharePoint eSignature は従量課金の別契約", "署名・押印は今の手段のまま。合意の証跡は条件履歴 (版・日時・回答)"],
      ["フローの要求の上限", "Microsoft 365 ライセンスは 1 人 24 時間 6,000。画面から呼ぶフローは押した人の枠、自動のフローは所有者の枠", "F8 は 1 ファイル 1,000 行・1 日 1 ファイル。全件移行は PnP PowerShell"],
      ["一度に扱える件数 (委任)", "委任できない式は先頭 500 件 (最大 2,000 件)", "一覧は委任できる式 (状態・日付・ID) だけで絞る"],
      ["画面で隠すこと", "Visible で隠しても、リストを直接開けば読める", "見せないものは行の権限と写しで分ける。画面の表示は補助"],
    ], { x: 0.45, y: 1.1, w: 12.45, colW: [2.5, 4.4, 5.55], fs: 10, hfs: 11 });
  }
  H.sources(SRC2.ALL, "4 参考", 10, "2026-10-12・10-15");

  await pres.writeFile({ fileName: OUT });
  await applyTheme(OUT, THEME);
  console.log("written", OUT);
})().catch((e) => { console.error(e); process.exit(1); });
