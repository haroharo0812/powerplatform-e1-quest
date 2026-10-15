// 出典 (公式文書で確かめた事実だけ)。perm.js の SRC に、再設計で新たに確かめたものを足す
const { SRC } = require("./perm");

const NEW = {
  spact: ["SharePoint connector (actions and triggers)", "https://learn.microsoft.com/en-us/connectors/sharepointonline/", "標準コネクタ。「ファイルが作成されたとき (プロパティのみ)」「ファイル コンテンツの取得」「項目の作成 / 更新 / 削除 / 取得」「SharePoint に HTTP 要求を送信します」がある"],
  userfn: ["User function (Power Fx)", "https://learn.microsoft.com/en-us/power-platform/power-fx/reference/function-user", "User() で今のユーザーの Email と FullName を取れる"],
  splitfn: ["Workflow definition language functions (split など)", "https://learn.microsoft.com/en-us/azure/logic-apps/workflow-definition-language-functions-reference", "フローの式に split (区切り文字で配列にする)・length・trim がある"],
  startscreen: ["App object (StartScreen)", "https://learn.microsoft.com/en-us/power-apps/maker/canvas-apps/functions/object-app", "App.StartScreen で最初に表示する画面を式で決められる"],
  ismatch: ["IsMatch function (Power Fx)", "https://learn.microsoft.com/en-us/power-platform/power-fx/reference/function-ismatch", "IsMatch で文字列が形式 (正規表現) に合うかを確かめられる (数字 6 桁など)"],
  lic: ["Power Apps and Power Automate licensing FAQ", "https://learn.microsoft.com/en-us/power-platform/admin/powerapps-flow-licensing-faq", "Microsoft 365 (Office 365 E1 を含む) に含まれる使用権では、標準コネクタのキャンバスアプリとクラウドフローを使える。プレミアムコネクタ・Dataverse は含まない"],
  restrole: ["SharePoint REST (roleassignments addroleassignment / removeroleassignment)", "https://learn.microsoft.com/en-us/previous-versions/office/developer/sharepoint-rest-reference/dn531432(v=office.15)", "行 (アイテム) の roleassignments に addroleassignment(principalid, roledefid) で権限を足し、removeroleassignment で外せる"],
  onedrive: ["OneDrive for Business connector", "https://learn.microsoft.com/en-us/connectors/onedriveforbusiness/", "標準コネクタ。「ファイルの変換」(PDF へ) と「ファイルの作成」がある"],
  secure: ["Secure data used in cloud flows (secure inputs and outputs)", "https://learn.microsoft.com/en-us/power-automate/guidance/coding-guidelines/use-secure-inputs-outputs-triggers", "手順の設定「セキュリティで保護された入力 / 出力」で、機微な情報を実行履歴と監査ログに残さない"],
  ppr: ["Requests limits and allocations (whose limits a flow uses)", "https://learn.microsoft.com/en-us/power-platform/admin/api-request-limits-allocations", "Microsoft 365 のライセンスは 1 人 24 時間 6,000。画面から呼ぶ (インスタント) フローは起動した人の枠、自動・スケジュールのフローは所有者の枠を使う"],
  pnpperm: ["Set-PnPListItemPermission (PnP PowerShell)", "https://pnp.github.io/powershell/cmdlets/Set-PnPListItemPermission.html", "リストの行に、利用者 (-User) へ権限レベル (-AddRole) を付けられる"],
  spgroups: ["Users, groups, and roles REST API reference (groups and users)", "https://learn.microsoft.com/en-us/previous-versions/office/developer/sharepoint-rest-reference/dn531432(v=office.15)", "sitegroups(id)/users にユーザーを追加し、removebyloginname で外せる (グループのメンバーをフローから直せる)"],
  outlook: ["Office 365 Outlook connector", "https://learn.microsoft.com/en-us/connectors/office365/", "標準コネクタ。「共有メールボックスからメールを送信する (V2)」がある"],
};

const ORDER = ["perm", "break", "restrole", "spgroups", "ver", "spo", "share", "v2", "paflow", "secure", "o365u", "spact", "splitfn", "userfn", "startscreen", "ismatch", "lic", "pashare", "publish", "deleg", "onedrive", "convert", "outlook", "word", "esign", "ppr", "pnp", "pnpperm"];
const ALL = ORDER.map((k) => NEW[k] || SRC[k]).filter(Boolean);

module.exports = { NEW, ALL };
