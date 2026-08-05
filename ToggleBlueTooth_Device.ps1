<#
.SYNOPSIS
    지정한 블루투스 기기를 켜고/끄는(토글) 스크립트.

.DESCRIPTION
    MAC 주소로 PnP 장치를 찾아 활성/비활성을 토글한다.
    관리자 권한이 필요하며, 권한이 없으면 자동으로 상승(재실행)한다.

.PARAMETER Mac
    대상 기기의 MAC 주소. 구분자(:, -, 공백)는 있어도/없어도 됨.
    생략하면 아래 $DefaultMac 값을 사용한다.

.PARAMETER ConfigName
    devices.json(또는 -ConfigFile로 지정한 파일)에 등록된 기기 이름.
    지정하면 -Mac 대신 설정 파일에서 MAC 주소를 찾아 사용한다.

.PARAMETER ConfigFile
    기기 목록 JSON 파일 경로. 기본값은 스크립트와 같은 폴더의 devices.json.

.PARAMETER Hidden
    콘솔 창 없이 백그라운드로 실행. 결과는 창 대신 토스트(또는 풍선) 알림으로 표시하고,
    실패해도 Read-Host로 멈추지 않고 알림만 띄운 뒤 종료한다.
    바로가기 대상을 "powershell.exe -WindowStyle Hidden ... -Hidden" 형태로 만들면
    아이콘 클릭만으로 조용히 토글할 수 있다.

.EXAMPLE
    powershell.exe -ExecutionPolicy Bypass -File "ToggleBlueTooth_Device.ps1" -Mac "5C:52:1E:88:1F:5C"

.EXAMPLE
    powershell.exe -WindowStyle Hidden -ExecutionPolicy Bypass -File "ToggleBlueTooth_Device.ps1" -ConfigName "Headset" -Hidden
#>
[CmdletBinding()]
param(
    [string]$Mac,
    [string]$ConfigName,
    [string]$ConfigFile,
    [switch]$Hidden
)

# ─────────────────────────────────────────────────────────
# 기본 MAC (파라미터/설정 파일 없이 실행할 때 사용)
#   예) "5C521E881F5C"  또는  "5C:52:1E:88:1F:5C"
$DefaultMac = ""
# ─────────────────────────────────────────────────────────

# $PSScriptRoot은 param 기본값 평가 시점엔 비어 있으므로 본문에서 채운다.
if ([string]::IsNullOrWhiteSpace($ConfigFile)) {
    $ConfigFile = Join-Path $PSScriptRoot "devices.json"
}

# 0) 출력/토스트 헬퍼 -----------------------------------------
function Show-ToastNotification {
    param(
        [Parameter(Mandatory)][string]$Title,
        [Parameter(Mandatory)][string]$Message,
        [ValidateSet('Success', 'Error')][string]$Type = 'Success'
    )
    try {
        # Windows 10/11 액션 센터 토스트 (Windows Runtime API, 모듈 설치 불필요)
        [Windows.UI.Notifications.ToastNotificationManager, Windows.UI.Notifications, ContentType = WindowsRuntime] | Out-Null
        [Windows.Data.Xml.Dom.XmlDocument, Windows.Data.Xml.Dom.XmlDocument, ContentType = WindowsRuntime] | Out-Null

        $template = [Windows.UI.Notifications.ToastNotificationManager]::GetTemplateContent(
            [Windows.UI.Notifications.ToastTemplateType]::ToastText02)
        $texts = $template.GetElementsByTagName("text")
        $texts.Item(0).AppendChild($template.CreateTextNode($Title)) | Out-Null
        $texts.Item(1).AppendChild($template.CreateTextNode($Message)) | Out-Null

        $toast = [Windows.UI.Notifications.ToastNotification]::new($template)
        # Windows PowerShell(5.1)의 등록된 AppUserModelID를 그대로 사용
        $appId = '{1AC14E77-02E7-4E5D-B744-2EB1AE5198B7}\WindowsPowerShell\v1.0\powershell.exe'
        [Windows.UI.Notifications.ToastNotificationManager]::CreateToastNotifier($appId).Show($toast)
    } catch {
        # 토스트 API 사용 불가 환경(구형 OS 등) 대비 풍선 알림 폴백
        try {
            Add-Type -AssemblyName System.Windows.Forms, System.Drawing -ErrorAction Stop
            $icon = if ($Type -eq 'Error') { [System.Windows.Forms.ToolTipIcon]::Error } else { [System.Windows.Forms.ToolTipIcon]::Info }
            $notify = New-Object System.Windows.Forms.NotifyIcon
            $notify.Icon = [System.Drawing.SystemIcons]::Information
            $notify.Visible = $true
            $notify.ShowBalloonTip(4000, $Title, $Message, $icon)
            Start-Sleep -Seconds 4
            $notify.Dispose()
        } catch {
            # 알림조차 불가능하면 조용히 무시 (Hidden 모드는 콘솔이 없으므로)
        }
    }
}

function Write-Info([string]$Msg) { if (-not $Hidden) { Write-Host $Msg -ForegroundColor Yellow } }
function Write-Ok([string]$Msg) { if (-not $Hidden) { Write-Host $Msg -ForegroundColor Green } }
function Write-Err([string]$Msg) { if (-not $Hidden) { Write-Host $Msg -ForegroundColor Red } }

function Stop-WithError([string]$Msg) {
    Write-Err "[X] $Msg"
    if ($Hidden) {
        Show-ToastNotification -Title "블루투스 토글 실패" -Message $Msg -Type Error
    } else {
        Read-Host "엔터를 누르면 종료"
    }
    exit 1
}

# 1) MAC 결정: -ConfigName > -Mac > $DefaultMac ---------------
$deviceLabel = $null
if (-not [string]::IsNullOrWhiteSpace($ConfigName)) {
    if (-not (Test-Path -LiteralPath $ConfigFile)) {
        Stop-WithError "설정 파일을 찾을 수 없습니다: $ConfigFile (devices.example.json을 devices.json으로 복사 후 수정하세요.)"
    }
    try {
        $config = Get-Content -LiteralPath $ConfigFile -Raw -Encoding UTF8 | ConvertFrom-Json
    } catch {
        Stop-WithError "설정 파일(JSON) 파싱에 실패했습니다: $($_.Exception.Message)"
    }
    $entry = $config.devices | Where-Object { $_.name -eq $ConfigName }
    if (-not $entry) {
        $names = ($config.devices | ForEach-Object { $_.name }) -join ', '
        Stop-WithError "설정에서 '$ConfigName' 을(를) 찾을 수 없습니다. 사용 가능한 이름: $names"
    }
    $Mac = $entry.mac
    $deviceLabel = $entry.name
}

# 2) MAC 정규화 + 검증 -----------------------------------------
if ([string]::IsNullOrWhiteSpace($Mac)) { $Mac = $DefaultMac }
$Mac = ($Mac -replace '[^0-9A-Fa-f]', '').ToUpper()

if ($Mac.Length -ne 12) {
    Stop-WithError "유효한 MAC 주소가 아닙니다. 12자리 16진수를 입력하세요. (현재: '$Mac')"
}

# 3) 관리자 권한 확인 + 자동 상승 (Hidden 상태 유지) ------------
$isAdmin = ([Security.Principal.WindowsPrincipal] `
        [Security.Principal.WindowsIdentity]::GetCurrent()
    ).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)

if (-not $isAdmin) {
    $argList = @('-ExecutionPolicy', 'Bypass')
    if ($Hidden) { $argList += @('-WindowStyle', 'Hidden') }
    $argList += @('-File', "`"$PSCommandPath`"", '-Mac', $Mac)
    if ($Hidden) { $argList += '-Hidden' }

    Start-Process powershell.exe -Verb RunAs -WindowStyle $(if ($Hidden) { 'Hidden' } else { 'Normal' }) -ArgumentList $argList
    exit
}

# 4) 대상 장치 조회 ----------------------------------------------
$devices = Get-PnpDevice -ErrorAction SilentlyContinue |
    Where-Object { $_.InstanceId -like "*$Mac*" }

if (-not $devices) {
    Stop-WithError "MAC '$Mac' 에 해당하는 장치를 찾을 수 없습니다. (기기가 한 번이라도 페어링되어 PnP 목록에 있어야 합니다.)"
}

$name = ($devices | Select-Object -First 1).FriendlyName
if ([string]::IsNullOrWhiteSpace($name)) { $name = if ($deviceLabel) { $deviceLabel } else { $Mac } }

# 5) 현재 상태 판정 -----------------------------------------------
#    매칭된 노드 중 하나라도 Status=OK 면 '켜짐'으로 간주한다.
$isOn = @($devices | Where-Object { $_.Status -eq 'OK' }).Count -gt 0

# 6) 토글 실행 (노드별 개별 처리로 부분 실패에 강하게) --------------
$action = if ($isOn) { 'Disable' } else { 'Enable' }
Write-Info ("[>] '{0}' 상태: {1} → {2} 시도 중..." -f $name, ($(if ($isOn) { '켜짐' } else { '꺼짐' })), ($(if ($isOn) { '끄기' } else { '켜기' })))

$ok = 0
$fail = 0
foreach ($id in @($devices.InstanceId)) {
    try {
        if ($action -eq 'Disable') {
            Disable-PnpDevice -InstanceId $id -Confirm:$false -ErrorAction Stop
        } else {
            Enable-PnpDevice -InstanceId $id -Confirm:$false -ErrorAction Stop
        }
        $ok++
    } catch {
        # 부모 노드를 끄면 자식 노드는 이미 사라져 실패할 수 있음 → 무시하고 계속
        $fail++
    }
}

# 7) 결과 보고 -------------------------------------------------
if ($ok -gt 0) {
    $verb = if ($action -eq 'Disable') { '껐습니다' } else { '켰습니다' }
    $resultMsg = "'{0}' {1} (노드 {2}개 처리, {3}개 건너뜀)" -f $name, $verb, $ok, $fail
    Write-Ok "[O] $resultMsg"
    if ($Hidden) {
        Show-ToastNotification -Title "블루투스 토글 완료" -Message $resultMsg -Type Success
    } else {
        Start-Sleep -Seconds 1
    }
} else {
    Stop-WithError "처리에 실패했습니다. 관리자 권한/장치 상태를 확인하세요."
}
