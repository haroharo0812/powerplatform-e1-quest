#requires -Modules PnP.PowerShell
<#
  再雇用支援ポータル の SharePoint (リスト 13・ライブラリ 2・グループ・権限) を作る (PnP.PowerShell)。
  ・再雇用支援専用のサイトに作る。サイトの所有者 (フル コントロール) は働き方支援の管理者とフロー用アカウントだけにする。
  ・リストは継承を切ってから、決めたグループにだけ権限を付ける (サイトのメンバー・閲覧者のグループは外す)。
  ・行ごとの権限 (本人の行・自部署の行) はフローが付ける。このスクリプトでは付けない。
  ・列は英数字の内部名で作り、表示名を日本語にする。
  ・作者の PC では実行していない (PowerShell の構文だけ確かめた)。まず検証用のサイトで試すこと。
#>
param(
    [Parameter(Mandatory)] [string] $SiteUrl,
    [Parameter(Mandatory)] [string] $ClientId
)
$ErrorActionPreference = 'Stop'
Connect-PnPOnline -Url $SiteUrl -Interactive -ClientId $ClientId

function New-RehireList([string] $Title, [string] $Url, [string] $TitleDisplay, [string] $Template = 'GenericList') {
    $path = if ($Template -eq 'GenericList') { "Lists/$Url" } else { $Url }
    $list = Get-PnPList -Identity $path -ErrorAction SilentlyContinue
    if (-not $list) { $list = New-PnPList -Title $Title -Url $path -Template $Template }
    if ($TitleDisplay) { Set-PnPField -List $list -Identity 'Title' -Values @{ Title = $TitleDisplay } | Out-Null }
    return $list
}

# ---- 部署マスタ (部署の一覧 (参照先。全員が読む))
$RehireDepts = New-RehireList -Title '部署マスタ' -Url 'RehireDepts' -TitleDisplay '部署名'
Add-PnPField -List $RehireDepts -DisplayName '拠点' -InternalName 'Site' -Type Choice -Choices '本社','工場','支店' -AddToDefaultView | Out-Null

# ---- 規程パターン (社内規定の再雇用パターン (全員が読む))
$RehirePatterns = New-RehireList -Title '規程パターン' -Url 'RehirePatterns' -TitleDisplay '名称'
Add-PnPField -List $RehirePatterns -DisplayName 'コード' -InternalName 'Code' -Type Text -AddToDefaultView | Out-Null
Add-PnPField -List $RehirePatterns -DisplayName '週日数の下限' -InternalName 'DaysMin' -Type Number -AddToDefaultView | Out-Null
Add-PnPField -List $RehirePatterns -DisplayName '週日数の上限' -InternalName 'DaysMax' -Type Number -AddToDefaultView | Out-Null
Add-PnPField -List $RehirePatterns -DisplayName '1日の時間' -InternalName 'Hours' -Type Number -AddToDefaultView | Out-Null
Add-PnPField -List $RehirePatterns -DisplayName '契約期間(月)' -InternalName 'Months' -Type Number -AddToDefaultView | Out-Null
Add-PnPField -List $RehirePatterns -DisplayName '更新の上限年齢' -InternalName 'UpperAge' -Type Number -AddToDefaultView | Out-Null
Add-PnPField -List $RehirePatterns -DisplayName '賃金の形' -InternalName 'WageType' -Type Text -AddToDefaultView | Out-Null
Add-PnPField -List $RehirePatterns -DisplayName '有効' -InternalName 'Active' -Type Boolean -AddToDefaultView | Out-Null
Set-PnPField -List $RehirePatterns -Identity 'Code' -Values @{ Indexed = $true } | Out-Null

# ---- 再雇用役割 (働き方支援担当と受入部署の担当者 (載っていない人は希望者))
$RehireRoles = New-RehireList -Title '再雇用役割' -Url 'RehireRoles' -TitleDisplay '氏名'
Add-PnPField -List $RehireRoles -DisplayName 'メール' -InternalName 'Mail' -Type Text -AddToDefaultView | Out-Null
Add-PnPField -List $RehireRoles -DisplayName '役割' -InternalName 'Role' -Type Choice -Choices '働き方支援','受入部署' -AddToDefaultView | Out-Null
$xml = "<Field Type='Lookup' DisplayName='部署' Name='Dept' StaticName='Dept' List='{$($RehireDepts.Id)}' ShowField='Title' />"
Add-PnPFieldFromXml -List $RehireRoles -FieldXml $xml | Out-Null
Set-PnPField -List $RehireRoles -Identity 'Mail' -Values @{ Indexed = $true } | Out-Null

# ---- 社員照合 (社員番号とメールの対応 (人事システムから取り込む。働き方支援担当とフローだけ))
$EmployeeCheck = New-RehireList -Title '社員照合' -Url 'EmployeeCheck' -TitleDisplay '社員番号'
Add-PnPField -List $EmployeeCheck -DisplayName 'メール' -InternalName 'Mail' -Type Text -AddToDefaultView | Out-Null
Add-PnPField -List $EmployeeCheck -DisplayName '氏名' -InternalName 'FullName' -Type Text -AddToDefaultView | Out-Null
Add-PnPField -List $EmployeeCheck -DisplayName '生年月日' -InternalName 'Birth' -Type DateTime -AddToDefaultView | Out-Null
Add-PnPField -List $EmployeeCheck -DisplayName '定年到達日' -InternalName 'RetireDate' -Type DateTime -AddToDefaultView | Out-Null
Set-PnPField -List $EmployeeCheck -Identity 'Title' -Values @{ Indexed = $true } | Out-Null
Set-PnPField -List $EmployeeCheck -Identity 'Mail' -Values @{ Indexed = $true } | Out-Null

# ---- 再雇用申請 (希望者の申請 (本人と働き方支援担当だけが読める))
$RehireApplications = New-RehireList -Title '再雇用申請' -Url 'RehireApplications' -TitleDisplay '氏名'
Add-PnPField -List $RehireApplications -DisplayName '社員番号' -InternalName 'EmpNo' -Type Text -AddToDefaultView | Out-Null
Add-PnPField -List $RehireApplications -DisplayName '現所属' -InternalName 'CurDept' -Type Text -AddToDefaultView | Out-Null
Add-PnPField -List $RehireApplications -DisplayName '現職種' -InternalName 'CurJob' -Type Text -AddToDefaultView | Out-Null
Add-PnPField -List $RehireApplications -DisplayName '定年到達日' -InternalName 'RetireDate' -Type DateTime -AddToDefaultView | Out-Null
$xml = "<Field Type='Lookup' DisplayName='規程パターン' Name='Pattern' StaticName='Pattern' List='{$($RehirePatterns.Id)}' ShowField='Title' />"
Add-PnPFieldFromXml -List $RehireApplications -FieldXml $xml | Out-Null
Add-PnPField -List $RehireApplications -DisplayName '希望職種' -InternalName 'WishJob' -Type Choice -Choices '事務','経理','営業支援','設計','品質管理','設備保全','IT サポート','教育・技能伝承' -AddToDefaultView | Out-Null
Add-PnPField -List $RehireApplications -DisplayName '希望勤務地' -InternalName 'WishSite' -Type Choice -Choices '本社','工場','支店' -AddToDefaultView | Out-Null
Add-PnPField -List $RehireApplications -DisplayName '希望勤務日数' -InternalName 'WishDays' -Type Number -AddToDefaultView | Out-Null
Add-PnPField -List $RehireApplications -DisplayName '保有資格' -InternalName 'Licenses' -Type Note -AddToDefaultView | Out-Null
Add-PnPField -List $RehireApplications -DisplayName 'スキル・経験' -InternalName 'Skills' -Type Note -AddToDefaultView | Out-Null
Add-PnPField -List $RehireApplications -DisplayName '自己PR' -InternalName 'Pr' -Type Note -AddToDefaultView | Out-Null
Add-PnPField -List $RehireApplications -DisplayName '希望賃金' -InternalName 'WishWage' -Type Currency -AddToDefaultView | Out-Null
Add-PnPField -List $RehireApplications -DisplayName '現在の等級' -InternalName 'Grade' -Type Text -AddToDefaultView | Out-Null
Add-PnPField -List $RehireApplications -DisplayName '直近の評価' -InternalName 'Rating' -Type Choice -Choices 'S','A','B','C' -AddToDefaultView | Out-Null
Add-PnPField -List $RehireApplications -DisplayName '健康上の配慮' -InternalName 'Health' -Type Note -AddToDefaultView | Out-Null
Add-PnPField -List $RehireApplications -DisplayName '家庭の事情' -InternalName 'Family' -Type Note -AddToDefaultView | Out-Null
Add-PnPField -List $RehireApplications -DisplayName '私用の連絡先' -InternalName 'Phone' -Type Text -AddToDefaultView | Out-Null
Add-PnPField -List $RehireApplications -DisplayName '申請者' -InternalName 'Applicant' -Type User -AddToDefaultView | Out-Null
Add-PnPField -List $RehireApplications -DisplayName '状態' -InternalName 'Status' -Type Choice -Choices '受付','照合エラー','調整中','成約','契約済','取下げ' -AddToDefaultView | Out-Null
Add-PnPField -List $RehireApplications -DisplayName '照合結果' -InternalName 'CheckResult' -Type Choice -Choices '一致','不一致','未照合' -AddToDefaultView | Out-Null
Add-PnPField -List $RehireApplications -DisplayName '申請日' -InternalName 'SubmittedAt' -Type DateTime -AddToDefaultView | Out-Null
Set-PnPField -List $RehireApplications -Identity 'EmpNo' -Values @{ Indexed = $true } | Out-Null
Set-PnPField -List $RehireApplications -Identity 'Status' -Values @{ Indexed = $true } | Out-Null
Set-PnPField -List $RehireApplications -Identity 'SubmittedAt' -Values @{ Indexed = $true } | Out-Null
Set-PnPField -List $RehireApplications -Identity 'EmpNo' -Values @{ Required = $true } | Out-Null
Set-PnPField -List $RehireApplications -Identity 'Title' -Values @{ Required = $true } | Out-Null
Set-PnPField -List $RehireApplications -Identity 'RetireDate' -Values @{ Required = $true } | Out-Null
Set-PnPField -List $RehireApplications -Identity 'Pattern' -Values @{ Required = $true } | Out-Null
Set-PnPField -List $RehireApplications -Identity 'WishJob' -Values @{ Required = $true } | Out-Null
Set-PnPField -List $RehireApplications -Identity 'WishSite' -Values @{ Required = $true } | Out-Null
Set-PnPField -List $RehireApplications -Identity 'WishDays' -Values @{ Required = $true } | Out-Null

# ---- 部署募集 (受入部署の募集 (自部署の担当者と働き方支援担当))
$DeptOpenings = New-RehireList -Title '部署募集' -Url 'DeptOpenings' -TitleDisplay '職種'
$xml = "<Field Type='Lookup' DisplayName='部署' Name='Dept' StaticName='Dept' List='{$($RehireDepts.Id)}' ShowField='Title' />"
Add-PnPFieldFromXml -List $DeptOpenings -FieldXml $xml | Out-Null
Add-PnPField -List $DeptOpenings -DisplayName '業務内容' -InternalName 'Work' -Type Note -AddToDefaultView | Out-Null
Add-PnPField -List $DeptOpenings -DisplayName '勤務地' -InternalName 'Site' -Type Choice -Choices '本社','工場','支店' -AddToDefaultView | Out-Null
Add-PnPField -List $DeptOpenings -DisplayName '受入れ可能なパターン' -InternalName 'Patterns' -Type Text -AddToDefaultView | Out-Null
Add-PnPField -List $DeptOpenings -DisplayName '週日数の下限' -InternalName 'DaysMin' -Type Number -AddToDefaultView | Out-Null
Add-PnPField -List $DeptOpenings -DisplayName '週日数の上限' -InternalName 'DaysMax' -Type Number -AddToDefaultView | Out-Null
Add-PnPField -List $DeptOpenings -DisplayName '必要なスキル' -InternalName 'Skills' -Type Note -AddToDefaultView | Out-Null
Add-PnPField -List $DeptOpenings -DisplayName '人数' -InternalName 'Headcount' -Type Number -AddToDefaultView | Out-Null
Add-PnPField -List $DeptOpenings -DisplayName '受入開始日' -InternalName 'StartDate' -Type DateTime -AddToDefaultView | Out-Null
Add-PnPField -List $DeptOpenings -DisplayName '募集状態' -InternalName 'Status' -Type Choice -Choices '募集中','充足','停止' -AddToDefaultView | Out-Null
Add-PnPField -List $DeptOpenings -DisplayName '登録者' -InternalName 'Owner' -Type User -AddToDefaultView | Out-Null
Set-PnPField -List $DeptOpenings -Identity 'Dept' -Values @{ Indexed = $true } | Out-Null
Set-PnPField -List $DeptOpenings -Identity 'Status' -Values @{ Indexed = $true } | Out-Null

# ---- 公開項目設定 (申請の項目ごとに部署へ出すか (働き方支援担当だけ))
$FieldVisibility = New-RehireList -Title '公開項目設定' -Url 'FieldVisibility' -TitleDisplay '項目'
Add-PnPField -List $FieldVisibility -DisplayName '部署に公開' -InternalName 'Publish' -Type Boolean -AddToDefaultView | Out-Null
Add-PnPField -List $FieldVisibility -DisplayName '区分' -InternalName 'Sens' -Type Choice -Choices '基本','業務','機微' -AddToDefaultView | Out-Null
Add-PnPField -List $FieldVisibility -DisplayName '理由' -InternalName 'Reason' -Type Note -AddToDefaultView | Out-Null
Add-PnPField -List $FieldVisibility -DisplayName '対象の申請' -InternalName 'AppId' -Type Number -AddToDefaultView | Out-Null
Set-PnPField -List $FieldVisibility -Identity 'Title' -Values @{ Indexed = $true } | Out-Null

# ---- 部署向け申請情報 (公開してよい項目だけを写した写し (提示した部署だけが読む。版の履歴は取らない))
$DeptCandidateViews = New-RehireList -Title '部署向け申請情報' -Url 'DeptCandidateViews' -TitleDisplay '表示名'
Add-PnPField -List $DeptCandidateViews -DisplayName '申請ID' -InternalName 'AppId' -Type Number -AddToDefaultView | Out-Null
$xml = "<Field Type='Lookup' DisplayName='公開先部署' Name='Dept' StaticName='Dept' List='{$($RehireDepts.Id)}' ShowField='Title' />"
Add-PnPFieldFromXml -List $DeptCandidateViews -FieldXml $xml | Out-Null
Add-PnPField -List $DeptCandidateViews -DisplayName '現所属' -InternalName 'CurDept' -Type Text -AddToDefaultView | Out-Null
Add-PnPField -List $DeptCandidateViews -DisplayName '現職種' -InternalName 'CurJob' -Type Text -AddToDefaultView | Out-Null
Add-PnPField -List $DeptCandidateViews -DisplayName '定年到達日' -InternalName 'RetireDate' -Type DateTime -AddToDefaultView | Out-Null
Add-PnPField -List $DeptCandidateViews -DisplayName '規程パターン' -InternalName 'Pattern' -Type Text -AddToDefaultView | Out-Null
Add-PnPField -List $DeptCandidateViews -DisplayName '希望職種' -InternalName 'WishJob' -Type Choice -Choices '事務','経理','営業支援','設計','品質管理','設備保全','IT サポート','教育・技能伝承' -AddToDefaultView | Out-Null
Add-PnPField -List $DeptCandidateViews -DisplayName '希望勤務地' -InternalName 'WishSite' -Type Choice -Choices '本社','工場','支店' -AddToDefaultView | Out-Null
Add-PnPField -List $DeptCandidateViews -DisplayName '希望勤務日数' -InternalName 'WishDays' -Type Number -AddToDefaultView | Out-Null
Add-PnPField -List $DeptCandidateViews -DisplayName '保有資格' -InternalName 'Licenses' -Type Note -AddToDefaultView | Out-Null
Add-PnPField -List $DeptCandidateViews -DisplayName 'スキル・経験' -InternalName 'Skills' -Type Note -AddToDefaultView | Out-Null
Add-PnPField -List $DeptCandidateViews -DisplayName '自己PR' -InternalName 'Pr' -Type Note -AddToDefaultView | Out-Null
Add-PnPField -List $DeptCandidateViews -DisplayName '公開項目' -InternalName 'Published' -Type Note -AddToDefaultView | Out-Null
Set-PnPField -List $DeptCandidateViews -Identity 'AppId' -Values @{ Indexed = $true } | Out-Null
Set-PnPField -List $DeptCandidateViews -Identity 'Dept' -Values @{ Indexed = $true } | Out-Null

# ---- 調整台帳 (申請 × 募集の調整の状態 (提示した部署と働き方支援担当))
$MatchCases = New-RehireList -Title '調整台帳' -Url 'MatchCases' -TitleDisplay '表示名'
Add-PnPField -List $MatchCases -DisplayName '申請ID' -InternalName 'AppId' -Type Number -AddToDefaultView | Out-Null
$xml = "<Field Type='Lookup' DisplayName='募集' Name='Opening' StaticName='Opening' List='{$($DeptOpenings.Id)}' ShowField='Title' />"
Add-PnPFieldFromXml -List $MatchCases -FieldXml $xml | Out-Null
$xml = "<Field Type='Lookup' DisplayName='部署' Name='Dept' StaticName='Dept' List='{$($RehireDepts.Id)}' ShowField='Title' />"
Add-PnPFieldFromXml -List $MatchCases -FieldXml $xml | Out-Null
Add-PnPField -List $MatchCases -DisplayName '状態' -InternalName 'Status' -Type Choice -Choices '部署回答待ち','部署承認','部署否認','本人確認中','最終確認中','条件見直し','成約','契約書発行済','取下げ' -AddToDefaultView | Out-Null
Add-PnPField -List $MatchCases -DisplayName '部署の回答者' -InternalName 'DeptAnswerBy' -Type User -AddToDefaultView | Out-Null
Add-PnPField -List $MatchCases -DisplayName '部署の回答日時' -InternalName 'DeptAnswerAt' -Type DateTime -AddToDefaultView | Out-Null
Add-PnPField -List $MatchCases -DisplayName '部署コメント' -InternalName 'DeptComment' -Type Note -AddToDefaultView | Out-Null
Add-PnPField -List $MatchCases -DisplayName '完了' -InternalName 'Closed' -Type Boolean -AddToDefaultView | Out-Null
Add-PnPField -List $MatchCases -DisplayName '最終更新' -InternalName 'Touched' -Type DateTime -AddToDefaultView | Out-Null
Set-PnPField -List $MatchCases -Identity 'AppId' -Values @{ Indexed = $true } | Out-Null
Set-PnPField -List $MatchCases -Identity 'Opening' -Values @{ Indexed = $true } | Out-Null
Set-PnPField -List $MatchCases -Identity 'Dept' -Values @{ Indexed = $true } | Out-Null
Set-PnPField -List $MatchCases -Identity 'Status' -Values @{ Indexed = $true } | Out-Null
Set-PnPField -List $MatchCases -Identity 'Closed' -Values @{ Indexed = $true } | Out-Null
Set-PnPField -List $MatchCases -Identity 'Touched' -Values @{ Indexed = $true } | Out-Null

# ---- 雇用条件 (提示した雇用条件の版 (本人と働き方支援担当。版ごとに 1 行))
$EmploymentTerms = New-RehireList -Title '雇用条件' -Url 'EmploymentTerms' -TitleDisplay '件名'
Add-PnPField -List $EmploymentTerms -DisplayName '調整ID' -InternalName 'CaseId' -Type Number -AddToDefaultView | Out-Null
Add-PnPField -List $EmploymentTerms -DisplayName '版' -InternalName 'Version' -Type Number -AddToDefaultView | Out-Null
Add-PnPField -List $EmploymentTerms -DisplayName '本人' -InternalName 'Employee' -Type User -AddToDefaultView | Out-Null
Add-PnPField -List $EmploymentTerms -DisplayName '週日数' -InternalName 'Days' -Type Number -AddToDefaultView | Out-Null
Add-PnPField -List $EmploymentTerms -DisplayName '1日の時間' -InternalName 'Hours' -Type Number -AddToDefaultView | Out-Null
Add-PnPField -List $EmploymentTerms -DisplayName '月額' -InternalName 'Wage' -Type Currency -AddToDefaultView | Out-Null
Add-PnPField -List $EmploymentTerms -DisplayName '契約期間(月)' -InternalName 'Months' -Type Number -AddToDefaultView | Out-Null
Add-PnPField -List $EmploymentTerms -DisplayName '業務内容' -InternalName 'Work' -Type Note -AddToDefaultView | Out-Null
Add-PnPField -List $EmploymentTerms -DisplayName '勤務地' -InternalName 'Site' -Type Choice -Choices '本社','工場','支店' -AddToDefaultView | Out-Null
Add-PnPField -List $EmploymentTerms -DisplayName '開始日' -InternalName 'StartDate' -Type DateTime -AddToDefaultView | Out-Null
Add-PnPField -List $EmploymentTerms -DisplayName '最新' -InternalName 'IsLatest' -Type Boolean -AddToDefaultView | Out-Null
Set-PnPField -List $EmploymentTerms -Identity 'CaseId' -Values @{ Indexed = $true } | Out-Null

# ---- 合意履歴 (本人の合意・否認と、働き方支援担当の承認・否認 (消さない))
$AgreementLog = New-RehireList -Title '合意履歴' -Url 'AgreementLog' -TitleDisplay '件名'
Add-PnPField -List $AgreementLog -DisplayName '調整ID' -InternalName 'CaseId' -Type Number -AddToDefaultView | Out-Null
Add-PnPField -List $AgreementLog -DisplayName '版' -InternalName 'Version' -Type Number -AddToDefaultView | Out-Null
Add-PnPField -List $AgreementLog -DisplayName '段階' -InternalName 'Step' -Type Choice -Choices '本人の合意','働き方支援の承認' -AddToDefaultView | Out-Null
Add-PnPField -List $AgreementLog -DisplayName '結果' -InternalName 'Outcome' -Type Choice -Choices '承認','否認' -AddToDefaultView | Out-Null
Add-PnPField -List $AgreementLog -DisplayName '回答者' -InternalName 'By' -Type User -AddToDefaultView | Out-Null
Add-PnPField -List $AgreementLog -DisplayName 'コメント' -InternalName 'Comment' -Type Note -AddToDefaultView | Out-Null
Add-PnPField -List $AgreementLog -DisplayName '日時' -InternalName 'At' -Type DateTime -AddToDefaultView | Out-Null
Set-PnPField -List $AgreementLog -Identity 'CaseId' -Values @{ Indexed = $true } | Out-Null
Set-PnPField -List $AgreementLog -Identity 'At' -Values @{ Indexed = $true } | Out-Null

# ---- 連絡履歴 (働き方支援担当からの働きかけとメモ (働き方支援担当だけ))
$ContactLog = New-RehireList -Title '連絡履歴' -Url 'ContactLog' -TitleDisplay '件名'
Add-PnPField -List $ContactLog -DisplayName '宛先' -InternalName 'To' -Type User -AddToDefaultView | Out-Null
Add-PnPField -List $ContactLog -DisplayName '宛先の区分' -InternalName 'ToKind' -Type Choice -Choices '本人','受入部署' -AddToDefaultView | Out-Null
Add-PnPField -List $ContactLog -DisplayName '種類' -InternalName 'Kind' -Type Choice -Choices '回答のお願い','面談の調整','書類のお願い','結果の連絡','メモ' -AddToDefaultView | Out-Null
Add-PnPField -List $ContactLog -DisplayName '調整ID' -InternalName 'CaseId' -Type Number -AddToDefaultView | Out-Null
Add-PnPField -List $ContactLog -DisplayName '申請ID' -InternalName 'AppId' -Type Number -AddToDefaultView | Out-Null
Add-PnPField -List $ContactLog -DisplayName '送信者' -InternalName 'From' -Type User -AddToDefaultView | Out-Null
Add-PnPField -List $ContactLog -DisplayName '日時' -InternalName 'At' -Type DateTime -AddToDefaultView | Out-Null
Set-PnPField -List $ContactLog -Identity 'CaseId' -Values @{ Indexed = $true } | Out-Null
Set-PnPField -List $ContactLog -Identity 'AppId' -Values @{ Indexed = $true } | Out-Null
Set-PnPField -List $ContactLog -Identity 'At' -Values @{ Indexed = $true } | Out-Null

# ---- 監査ログ (状態の遷移・権限の付与・公開項目の変更の記録 (働き方支援担当だけ。フローが書く))
$RehireAudit = New-RehireList -Title '監査ログ' -Url 'RehireAudit' -TitleDisplay '操作'
Add-PnPField -List $RehireAudit -DisplayName '調整ID' -InternalName 'CaseId' -Type Number -AddToDefaultView | Out-Null
Add-PnPField -List $RehireAudit -DisplayName '申請ID' -InternalName 'AppId' -Type Number -AddToDefaultView | Out-Null
Add-PnPField -List $RehireAudit -DisplayName '前の状態' -InternalName 'From' -Type Text -AddToDefaultView | Out-Null
Add-PnPField -List $RehireAudit -DisplayName '後の状態' -InternalName 'To' -Type Text -AddToDefaultView | Out-Null
Add-PnPField -List $RehireAudit -DisplayName '操作者' -InternalName 'Actor' -Type User -AddToDefaultView | Out-Null
Add-PnPField -List $RehireAudit -DisplayName '日時' -InternalName 'At' -Type DateTime -AddToDefaultView | Out-Null
Add-PnPField -List $RehireAudit -DisplayName '内容' -InternalName 'Note' -Type Note -AddToDefaultView | Out-Null
Set-PnPField -List $RehireAudit -Identity 'CaseId' -Values @{ Indexed = $true } | Out-Null
Set-PnPField -List $RehireAudit -Identity 'AppId' -Values @{ Indexed = $true } | Out-Null
Set-PnPField -List $RehireAudit -Identity 'At' -Values @{ Indexed = $true } | Out-Null

# ---- 契約書 (ライブラリ: フローが作った契約書 (PDF)。本人と働き方支援担当だけ)
$Contracts = New-RehireList -Title '契約書' -Url 'Contracts' -TitleDisplay '' -Template DocumentLibrary
# ---- 様式 (ライブラリ: 契約書の HTML のひな形。働き方支援担当が直す)
$RehireTemplates = New-RehireList -Title '様式' -Url 'RehireTemplates' -TitleDisplay '' -Template DocumentLibrary

# ---- 版の履歴: 申請は残す (変更前後を確かめる)。部署向けの写しは取らない (非公開にした項目が過去の版に残らないように)
Set-PnPList -Identity $RehireApplications -EnableVersioning $true | Out-Null
Set-PnPList -Identity $DeptCandidateViews -EnableVersioning $false | Out-Null

# ---- 権限レベル: 閲覧から「版の表示」を外したもの (写しのリストで部署に付ける)
$noVersionRole = '閲覧 (版の表示なし)'
if (-not (Get-PnPRoleDefinition -Identity $noVersionRole -ErrorAction SilentlyContinue)) {
    Add-PnPRoleDefinition -RoleName $noVersionRole -Clone 'Read' -Exclude ViewVersions | Out-Null
}

# ---- SharePoint グループ
if (-not (Get-PnPGroup -Identity '再雇用_働き方支援' -ErrorAction SilentlyContinue)) { New-PnPGroup -Title '再雇用_働き方支援' -Description '働き方支援担当' | Out-Null }
if (-not (Get-PnPGroup -Identity '再雇用_受入_総務部' -ErrorAction SilentlyContinue)) { New-PnPGroup -Title '再雇用_受入_総務部' -Description '総務部 の受入担当者' | Out-Null }
if (-not (Get-PnPGroup -Identity '再雇用_受入_経理部' -ErrorAction SilentlyContinue)) { New-PnPGroup -Title '再雇用_受入_経理部' -Description '経理部 の受入担当者' | Out-Null }
if (-not (Get-PnPGroup -Identity '再雇用_受入_営業部' -ErrorAction SilentlyContinue)) { New-PnPGroup -Title '再雇用_受入_営業部' -Description '営業部 の受入担当者' | Out-Null }
if (-not (Get-PnPGroup -Identity '再雇用_受入_開発部' -ErrorAction SilentlyContinue)) { New-PnPGroup -Title '再雇用_受入_開発部' -Description '開発部 の受入担当者' | Out-Null }
if (-not (Get-PnPGroup -Identity '再雇用_受入_製造部' -ErrorAction SilentlyContinue)) { New-PnPGroup -Title '再雇用_受入_製造部' -Description '製造部 の受入担当者' | Out-Null }
if (-not (Get-PnPGroup -Identity '再雇用_受入_情報システム部' -ErrorAction SilentlyContinue)) { New-PnPGroup -Title '再雇用_受入_情報システム部' -Description '情報システム部 の受入担当者' | Out-Null }

# ---- リストの権限 (継承を切り、メンバー・閲覧者のグループを外してから付ける)
$members = Get-PnPGroup -AssociatedMemberGroup
$visitors = Get-PnPGroup -AssociatedVisitorGroup
function Set-RehirePermission($List, [string[]] $ReadGroups, [string[]] $ContributeGroups, [string] $ReadRole = 'Read') {
    Set-PnPList -Identity $List -BreakRoleInheritance -CopyRoleAssignments | Out-Null
    foreach ($g in @($members, $visitors)) { if ($g) { Set-PnPListPermission -Identity $List -Group $g.Title -RemoveRole 'Edit' -ErrorAction SilentlyContinue; Set-PnPListPermission -Identity $List -Group $g.Title -RemoveRole 'Read' -ErrorAction SilentlyContinue } }
    foreach ($g in $ReadGroups) { Set-PnPListPermission -Identity $List -Group $g -AddRole $ReadRole | Out-Null }
    foreach ($g in $ContributeGroups) { Set-PnPListPermission -Identity $List -Group $g -AddRole 'Contribute' | Out-Null }
}
# 部署マスタ: 全社員が閲覧 (サイトの権限のまま。全社員をサイトの閲覧者に入れる)
# 規程パターン: 全社員が閲覧 (サイトの権限のまま。全社員をサイトの閲覧者に入れる)
# 再雇用役割: 全社員が閲覧 (サイトの権限のまま。全社員をサイトの閲覧者に入れる)
Set-RehirePermission -List $EmployeeCheck -ReadGroups @('再雇用_働き方支援') -ContributeGroups @()
Set-RehirePermission -List $RehireApplications -ReadGroups @('再雇用_働き方支援') -ContributeGroups @()
# 部署募集: 部署のグループには、リストではなく行ごとに権限を付ける (フロー)。ここでは働き方支援だけ
Set-RehirePermission -List $DeptOpenings -ReadGroups @('再雇用_働き方支援') -ContributeGroups @()
Set-RehirePermission -List $FieldVisibility -ReadGroups @() -ContributeGroups @('再雇用_働き方支援')
# 部署向け申請情報: 部署のグループには、リストではなく行ごとに権限を付ける (フロー)。ここでは働き方支援だけ
Set-RehirePermission -List $DeptCandidateViews -ReadGroups @('再雇用_働き方支援') -ContributeGroups @()
# 調整台帳: 部署のグループには、リストではなく行ごとに権限を付ける (フロー)。ここでは働き方支援だけ
Set-RehirePermission -List $MatchCases -ReadGroups @('再雇用_働き方支援') -ContributeGroups @()
Set-RehirePermission -List $EmploymentTerms -ReadGroups @('再雇用_働き方支援') -ContributeGroups @()
Set-RehirePermission -List $AgreementLog -ReadGroups @('再雇用_働き方支援') -ContributeGroups @()
Set-RehirePermission -List $ContactLog -ReadGroups @('再雇用_働き方支援') -ContributeGroups @()
Set-RehirePermission -List $RehireAudit -ReadGroups @('再雇用_働き方支援') -ContributeGroups @()
Set-RehirePermission -List $Contracts -ReadGroups @('再雇用_働き方支援') -ContributeGroups @()
Set-RehirePermission -List $RehireTemplates -ReadGroups @() -ContributeGroups @('再雇用_働き方支援')
# 部署のグループ ('再雇用_受入_総務部', '再雇用_受入_経理部', '再雇用_受入_営業部', '再雇用_受入_開発部', '再雇用_受入_製造部', '再雇用_受入_情報システム部') は、行ごとの権限 (フローが付ける) でだけ使う。写しのリストでは $noVersionRole を付ける

# ---- 初期データ (部署・規程パターン)
Add-PnPListItem -List $RehireDepts -Values @{ Title = '総務部'; Site = '本社' } | Out-Null
Add-PnPListItem -List $RehireDepts -Values @{ Title = '経理部'; Site = '本社' } | Out-Null
Add-PnPListItem -List $RehireDepts -Values @{ Title = '営業部'; Site = '支店' } | Out-Null
Add-PnPListItem -List $RehireDepts -Values @{ Title = '開発部'; Site = '本社' } | Out-Null
Add-PnPListItem -List $RehireDepts -Values @{ Title = '製造部'; Site = '工場' } | Out-Null
Add-PnPListItem -List $RehireDepts -Values @{ Title = '情報システム部'; Site = '本社' } | Out-Null
Add-PnPListItem -List $RehirePatterns -Values @{ Title = '嘱託 フルタイム'; Code = 'A'; DaysMin = 5; DaysMax = 5; Hours = 7.5; Months = 12; UpperAge = 65; WageType = '月給'; Active = $true } | Out-Null
Add-PnPListItem -List $RehirePatterns -Values @{ Title = '嘱託 短時間'; Code = 'B'; DaysMin = 5; DaysMax = 5; Hours = 6.0; Months = 12; UpperAge = 65; WageType = '月給 (時間比例)'; Active = $true } | Out-Null
Add-PnPListItem -List $RehirePatterns -Values @{ Title = '短日勤務'; Code = 'C'; DaysMin = 3; DaysMax = 4; Hours = 7.5; Months = 12; UpperAge = 65; WageType = '月給 (日数比例)'; Active = $true } | Out-Null
Add-PnPListItem -List $RehirePatterns -Values @{ Title = 'シフト勤務 (工場)'; Code = 'D'; DaysMin = 2; DaysMax = 4; Hours = 7.5; Months = 6; UpperAge = 65; WageType = '時給'; Active = $true } | Out-Null
Add-PnPListItem -List $RehirePatterns -Values @{ Title = '専門職 (技能伝承)'; Code = 'E'; DaysMin = 3; DaysMax = 5; Hours = 7.5; Months = 12; UpperAge = 70; WageType = '月給'; Active = $true } | Out-Null
Add-PnPListItem -List $RehirePatterns -Values @{ Title = '旧規程 (2020 年まで)'; Code = 'Z'; DaysMin = 5; DaysMax = 5; Hours = 7.5; Months = 12; UpperAge = 65; WageType = '月給'; Active = $false } | Out-Null

# 公開項目設定の初期値 (働き方支援担当があとで変える)
Add-PnPListItem -List $FieldVisibility -Values @{ Title = '社員番号'; Publish = $false; Sens = '基本'; AppId = 0 } | Out-Null
Add-PnPListItem -List $FieldVisibility -Values @{ Title = '氏名'; Publish = $true; Sens = '基本'; AppId = 0 } | Out-Null
Add-PnPListItem -List $FieldVisibility -Values @{ Title = '現所属'; Publish = $true; Sens = '業務'; AppId = 0 } | Out-Null
Add-PnPListItem -List $FieldVisibility -Values @{ Title = '現職種'; Publish = $true; Sens = '業務'; AppId = 0 } | Out-Null
Add-PnPListItem -List $FieldVisibility -Values @{ Title = '定年到達日'; Publish = $true; Sens = '業務'; AppId = 0 } | Out-Null
Add-PnPListItem -List $FieldVisibility -Values @{ Title = '規程パターン'; Publish = $true; Sens = '業務'; AppId = 0 } | Out-Null
Add-PnPListItem -List $FieldVisibility -Values @{ Title = '希望職種'; Publish = $true; Sens = '業務'; AppId = 0 } | Out-Null
Add-PnPListItem -List $FieldVisibility -Values @{ Title = '希望勤務地'; Publish = $true; Sens = '業務'; AppId = 0 } | Out-Null
Add-PnPListItem -List $FieldVisibility -Values @{ Title = '希望勤務日数'; Publish = $true; Sens = '業務'; AppId = 0 } | Out-Null
Add-PnPListItem -List $FieldVisibility -Values @{ Title = '保有資格'; Publish = $true; Sens = '業務'; AppId = 0 } | Out-Null
Add-PnPListItem -List $FieldVisibility -Values @{ Title = 'スキル・経験'; Publish = $true; Sens = '業務'; AppId = 0 } | Out-Null
Add-PnPListItem -List $FieldVisibility -Values @{ Title = '自己PR'; Publish = $true; Sens = '業務'; AppId = 0 } | Out-Null
Add-PnPListItem -List $FieldVisibility -Values @{ Title = '希望賃金'; Publish = $false; Sens = '機微'; AppId = 0 } | Out-Null
Add-PnPListItem -List $FieldVisibility -Values @{ Title = '現在の等級'; Publish = $false; Sens = '機微'; AppId = 0 } | Out-Null
Add-PnPListItem -List $FieldVisibility -Values @{ Title = '直近の評価'; Publish = $false; Sens = '機微'; AppId = 0 } | Out-Null
Add-PnPListItem -List $FieldVisibility -Values @{ Title = '健康上の配慮'; Publish = $false; Sens = '機微'; AppId = 0 } | Out-Null
Add-PnPListItem -List $FieldVisibility -Values @{ Title = '家庭の事情'; Publish = $false; Sens = '機微'; AppId = 0 } | Out-Null
Add-PnPListItem -List $FieldVisibility -Values @{ Title = '私用の連絡先'; Publish = $false; Sens = '機微'; AppId = 0 } | Out-Null

Write-Host '完了: リスト 13・ライブラリ 2・グループ 7 を作りました。グループのメンバーとサイトの所有者を設定してください' -ForegroundColor Green
