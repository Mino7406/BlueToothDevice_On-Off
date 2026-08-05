# BtTrayToggle

PC에 페어링된 블루투스 기기 중 **원하는 기기만** 한 번의 클릭으로 켜고/끄는 PowerShell 토글 스크립트.

내부적으로 해당 기기의 PnP 장치를 `Enable-PnpDevice` / `Disable-PnpDevice`로 활성/비활성하여
연결을 끊거나 다시 잇는다.

---

## 개선된 점 (v2)

- **관리자 권한 자동 상승**: 권한 없이 실행해도 UAC로 자동 재실행 (기존엔 조용히 실패)
- **에러 핸들링 + 창 유지**: 실패 시 원인을 보여주고 창이 바로 닫히지 않음
- **MAC 파라미터화**: 스크립트 하나로 여러 기기 토글 (아이콘마다 MAC만 다르게)
- **MAC 정규화/검증**: `5C:52:1E:88:1F:5C`처럼 콜론이 있어도 자동 처리
- **다중 노드 대응**: 오디오/HID/LE 등 여러 PnP 노드를 노드별로 안전하게 처리
- **UTF-8 (BOM) 저장**: Windows PowerShell 5.1에서도 한글이 깨지지 않음

## 추가된 점 (v3)

- **백그라운드 실행 + 토스트 알림**: `-Hidden` 스위치로 콘솔 창 없이 실행하고, 성공/실패를 Windows 토스트(또는 풍선) 알림으로 표시
- **여러 기기 JSON 설정**: `devices.json`에 기기 이름 ↔ MAC 목록을 등록해두고 `-ConfigName` 으로 선택

---

## 트레이 앱 버전 (PowerShell 없이 사용하기)

PowerShell 스크립트/바로가기 설정이 번거롭다면, 트레이 아이콘 클릭 한 번으로 토글되는
Windows 앱 버전을 쓸 수 있다. 콘솔 창 없이 동작하고, 기기 추가도 GUI에서 목록을 보고 고르면 된다.

- **바로 다운로드**: [Releases 페이지](https://github.com/Mino7406/BlueToothDevice_On-Off/releases/latest)에서 `BtTrayToggle.exe` 받기 (설치 불필요, 더블클릭 실행)
- **직접 빌드**: [`TrayApp/`](TrayApp/) 소스 + [TrayApp/README.md](TrayApp/README.md) 참고

---

## PowerShell 스크립트 사용 방법

> MAC 주소를 아직 모른다면 아래 "MAC 주소 확인 방법" 참조.

### 방법 1) 스크립트에 기본 MAC 넣기
1. `ToggleBlueTooth_Device.ps1`의 `$DefaultMac = ""` 에 대상 MAC 입력
   (예: `$DefaultMac = "5C521E881F5C"`)
2. `C:` 아래 원하는 위치에 저장
3. 바로가기 생성 후 **대상(Target)** 을 아래처럼 지정:
   ```
   powershell.exe -ExecutionPolicy Bypass -File "C:\경로\ToggleBlueTooth_Device.ps1"
   ```
4. 바로가기 속성 → 아이콘/이름 변경 후 바탕화면에 배치

### 방법 2) 아이콘마다 다른 기기 (권장)
스크립트는 그대로 두고, 바로가기 대상에 `-Mac` 만 다르게:
```
powershell.exe -ExecutionPolicy Bypass -File "C:\경로\ToggleBlueTooth_Device.ps1" -Mac "5C:52:1E:88:1F:5C"
```
헤드셋용 아이콘, 컨트롤러용 아이콘 등 여러 개를 하나의 스크립트로 만들 수 있다.

---

## MAC 주소 확인 방법

1. 장치 관리자 열기 (Win + X → 장치 관리자)
2. Bluetooth 카테고리 확장
3. 해당 장치 우클릭 → 속성
4. 자세히 탭 → 속성에서 **장치 인스턴스 경로** 또는 **하드웨어 ID** 선택
5. 예) `BTHENUM\Dev_5C521E881F5C` 중 끝 12자리 `5C521E881F5C` 를 복사해 입력
   (콜론 붙은 형태로 넣어도 자동 정리됨)

---

## 백그라운드 실행 + 토스트 알림 (`-Hidden`)

`-Hidden` 스위치를 주면:
- 콘솔 창을 띄우지 않고 조용히 실행된다.
- 성공/실패 시 창 대신 **Windows 토스트 알림**(구형 환경에서는 풍선 알림으로 자동 대체)으로 결과를 보여준다.
- 실패해도 `Read-Host`로 멈추지 않고 알림만 띄운 뒤 즉시 종료한다.

바로가기 대상 예시 (콘솔 창이 아예 안 보이도록 `-WindowStyle Hidden` 도 함께 지정):
```
powershell.exe -WindowStyle Hidden -ExecutionPolicy Bypass -File "C:\경로\ToggleBlueTooth_Device.ps1" -Mac "5C521E881F5C" -Hidden
```

> 관리자 권한 상승(UAC) 자체는 보안상 숨길 수 없어 확인 창이 한 번 뜬다.
> 아래 "매번 뜨는 UAC 창이 귀찮다면" 섹션의 작업 스케줄러 방식과 함께 쓰면 UAC 없이 완전히 조용하게 실행할 수 있다.

---

## 여러 기기를 한 파일로 관리하기 (JSON 설정, 선택)

기기가 여러 개라면 MAC을 바로가기마다 따로 넣는 대신 JSON 설정 파일 하나로 관리할 수 있다.

1. `devices.example.json`을 같은 폴더에 `devices.json`으로 복사
2. 원하는 이름과 MAC으로 수정:
   ```json
   {
     "devices": [
       { "name": "Headset", "mac": "5C521E881F5C" },
       { "name": "Controller", "mac": "AA11BB22CC33" }
     ]
   }
   ```
3. 바로가기 대상에 `-ConfigName` 으로 이름만 지정:
   ```
   powershell.exe -WindowStyle Hidden -ExecutionPolicy Bypass -File "C:\경로\ToggleBlueTooth_Device.ps1" -ConfigName "Headset" -Hidden
   ```

`devices.json`은 개인 기기 목록이라 `.gitignore`에 포함되어 있어 커밋되지 않는다.
다른 위치에 설정 파일을 두고 싶다면 `-ConfigFile "C:\경로\devices.json"`로 지정하면 된다.

---

## 매번 뜨는 UAC 창이 귀찮다면 (선택)

`Enable/Disable-PnpDevice`는 관리자 권한이 필요해 클릭마다 UAC가 뜬다.
작업 스케줄러에 "가장 높은 권한으로 실행" 작업을 등록하고, 바로가기로 그 작업을 호출하면
UAC 없이 실행할 수 있다. (관리자 PowerShell에서 1회 등록)

```powershell
$action  = New-ScheduledTaskAction -Execute "powershell.exe" `
    -Argument '-WindowStyle Hidden -ExecutionPolicy Bypass -File "C:\경로\ToggleBlueTooth_Device.ps1" -Mac "5C521E881F5C" -Hidden'
$principal = New-ScheduledTaskPrincipal -UserId "$env:USERNAME" -RunLevel Highest
Register-ScheduledTask -TaskName "BtToggle_MyDevice" -Action $action -Principal $principal
```
이후 바로가기 대상:
```
schtasks /run /tn "BtToggle_MyDevice"
```
