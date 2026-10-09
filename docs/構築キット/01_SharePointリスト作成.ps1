#requires -Modules PnP.PowerShell
<#
  社内依頼ポータル の SharePoint リストを作る (PnP.PowerShell)。
  ・PnP.PowerShell で接続するには、自分のテナントに登録したアプリ (Microsoft Entra ID) の ClientId が要る。
  ・列は英数字の内部名で作り、表示名を日本語にする (内部名が文字化けした長い名前になるのを避ける)。
  ・このスクリプトは作者の PC では実行していない (PowerShell の構文だけ確かめた)。まず検証用のサイトで試すこと。
#>
param(
    [Parameter(Mandatory)] [string] $SiteUrl,
    [Parameter(Mandatory)] [string] $ClientId
)
$ErrorActionPreference = 'Stop'
Connect-PnPOnline -Url $SiteUrl -Interactive -ClientId $ClientId

function New-QuestList([string] $Title, [string] $Url, [string] $TitleDisplay) {
    $list = Get-PnPList -Identity "Lists/$Url" -ErrorAction SilentlyContinue
    if (-not $list) { $list = New-PnPList -Title $Title -Url "Lists/$Url" -Template GenericList -OnQuickLaunch }
    Set-PnPField -List $list -Identity 'Title' -Values @{ Title = $TitleDisplay } | Out-Null
    return $list
}

# ---- 部署マスタ (部署の一覧 (参照先))
$Departments = New-QuestList -Title '部署マスタ' -Url 'Departments' -TitleDisplay '部署名'
Add-PnPField -List $Departments -DisplayName '部長' -InternalName 'Head' -Type User -AddToDefaultView | Out-Null
Add-PnPField -List $Departments -DisplayName '拠点' -InternalName 'Site' -Type Choice -Choices '本社','工場','支店' -AddToDefaultView | Out-Null

# ---- 権限 (誰がどの役割か (アプリの表示切替に使う))
$AppRoles = New-QuestList -Title '権限' -Url 'AppRoles' -TitleDisplay '氏名'
Add-PnPField -List $AppRoles -DisplayName 'メール' -InternalName 'Mail' -Type Text -AddToDefaultView | Out-Null
Add-PnPField -List $AppRoles -DisplayName '役割' -InternalName 'Role' -Type Choice -Choices '管理者','承認者','担当者','一般' -AddToDefaultView | Out-Null
$xml = "<Field Type='Lookup' DisplayName='部署' Name='Dept' StaticName='Dept' List='{$($Departments.Id)}' ShowField='Title' />"
Add-PnPFieldFromXml -List $AppRoles -FieldXml $xml | Out-Null
Set-PnPField -List $AppRoles -Identity 'Mail' -Values @{ Indexed = $true } | Out-Null

# ---- 依頼 (依頼の本体 (件数が多い))
$Requests = New-QuestList -Title '依頼' -Url 'Requests' -TitleDisplay '件名'
Add-PnPField -List $Requests -DisplayName '種別' -InternalName 'Kind' -Type Choice -Choices '修理','購入','IT','総務' -AddToDefaultView | Out-Null
Add-PnPField -List $Requests -DisplayName '状態' -InternalName 'Status' -Type Choice -Choices '受付','対応中','承認待ち','完了','差戻し' -AddToDefaultView | Out-Null
Add-PnPField -List $Requests -DisplayName '優先度' -InternalName 'Priority' -Type Choice -Choices '高','中','低' -AddToDefaultView | Out-Null
Add-PnPField -List $Requests -DisplayName '依頼者' -InternalName 'Requester' -Type User -AddToDefaultView | Out-Null
Add-PnPField -List $Requests -DisplayName '担当者' -InternalName 'Assignee' -Type User -AddToDefaultView | Out-Null
$xml = "<Field Type='Lookup' DisplayName='部署' Name='Dept' StaticName='Dept' List='{$($Departments.Id)}' ShowField='Title' />"
Add-PnPFieldFromXml -List $Requests -FieldXml $xml | Out-Null
Add-PnPField -List $Requests -DisplayName '期限' -InternalName 'DueDate' -Type DateTime -AddToDefaultView | Out-Null
Add-PnPField -List $Requests -DisplayName '金額' -InternalName 'Amount' -Type Currency -AddToDefaultView | Out-Null
Add-PnPField -List $Requests -DisplayName '機密' -InternalName 'Secret' -Type Boolean -AddToDefaultView | Out-Null
Add-PnPField -List $Requests -DisplayName '詳細' -InternalName 'Detail' -Type Note -AddToDefaultView | Out-Null
Set-PnPField -List $Requests -Identity 'Status' -Values @{ Indexed = $true } | Out-Null
Set-PnPField -List $Requests -Identity 'DueDate' -Values @{ Indexed = $true } | Out-Null
Set-PnPField -List $Requests -Identity 'Created' -Values @{ Indexed = $true } | Out-Null

# ---- 作業記録 (依頼ごとの作業 (1 対多))
$WorkLogs = New-QuestList -Title '作業記録' -Url 'WorkLogs' -TitleDisplay '内容'
$xml = "<Field Type='Lookup' DisplayName='対象依頼' Name='Request' StaticName='Request' List='{$($Requests.Id)}' ShowField='Title' />"
Add-PnPFieldFromXml -List $WorkLogs -FieldXml $xml | Out-Null
Add-PnPField -List $WorkLogs -DisplayName '作業時間' -InternalName 'Hours' -Type Number -AddToDefaultView | Out-Null
Add-PnPField -List $WorkLogs -DisplayName '記入者' -InternalName 'Worker' -Type User -AddToDefaultView | Out-Null
Add-PnPField -List $WorkLogs -DisplayName '作業日' -InternalName 'WorkDate' -Type DateTime -AddToDefaultView | Out-Null
Set-PnPField -List $WorkLogs -Identity 'Request' -Values @{ Indexed = $true } | Out-Null

# ---- 監査ログ (フローが書く操作の記録)
$AuditLog = New-QuestList -Title '監査ログ' -Url 'AuditLog' -TitleDisplay '操作'
Add-PnPField -List $AuditLog -DisplayName '対象ID' -InternalName 'TargetId' -Type Number -AddToDefaultView | Out-Null
Add-PnPField -List $AuditLog -DisplayName '実行者' -InternalName 'Actor' -Type User -AddToDefaultView | Out-Null
Add-PnPField -List $AuditLog -DisplayName '日時' -InternalName 'At' -Type DateTime -AddToDefaultView | Out-Null

# ---- 設定 (色・文言などアプリの設定値)
$AppSettings = New-QuestList -Title '設定' -Url 'AppSettings' -TitleDisplay 'キー'
Add-PnPField -List $AppSettings -DisplayName '値' -InternalName 'Value' -Type Text -AddToDefaultView | Out-Null

# 依頼は版の履歴を残す (フローで「変更前後」を比べるため)
Set-PnPList -Identity $Requests -EnableVersioning $true | Out-Null

# ---- 初期データ (部署・設定)。ユーザー列 (部長) は自分のテナントの人で後から入れる
Add-PnPListItem -List $Departments -Values @{ Title = '総務部'; Site = '本社' } | Out-Null
Add-PnPListItem -List $Departments -Values @{ Title = '経理部'; Site = '本社' } | Out-Null
Add-PnPListItem -List $Departments -Values @{ Title = '営業部'; Site = '支店' } | Out-Null
Add-PnPListItem -List $Departments -Values @{ Title = '開発部'; Site = '本社' } | Out-Null
Add-PnPListItem -List $Departments -Values @{ Title = '製造部'; Site = '工場' } | Out-Null
Add-PnPListItem -List $Departments -Values @{ Title = '情報システム部'; Site = '本社' } | Out-Null
Add-PnPListItem -List $AppSettings -Values @{ Title = '主色'; Value = '#0F6CBD' } | Out-Null
Add-PnPListItem -List $AppSettings -Values @{ Title = '強調色'; Value = '#C239B3' } | Out-Null
Add-PnPListItem -List $AppSettings -Values @{ Title = '背景色'; Value = '#F5F5F5' } | Out-Null
Add-PnPListItem -List $AppSettings -Values @{ Title = 'アプリ名'; Value = '社内依頼ポータル' } | Out-Null
Add-PnPListItem -List $AppSettings -Values @{ Title = '問合せ先'; Value = 'helpdesk@contoso.example' } | Out-Null

# 権限リストは自分のテナントの人で入れる (例)
# Add-PnPListItem -List $AppRoles -Values @{ Title = '佐藤 一郎'; Mail = 'sato@contoso.example'; Role = '管理者'; Dept = 6 }
Write-Host '完了: 6 つのリストを作りました' -ForegroundColor Green
