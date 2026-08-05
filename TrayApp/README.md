# BtTrayToggle (시스템 트레이 앱)

PowerShell 스크립트 없이, 알림 영역(트레이) 아이콘 클릭만으로 등록해둔 블루투스 기기를 켜고 끄는
Windows 앱. .NET 8 / WinForms로 작성됐고, 빌드하면 실행 파일 하나로 배포할 수 있다.

- 등록된 기기를 트레이 아이콘 우클릭 메뉴에서 바로 토글 (콘솔 창 없음)
- 성공/실패는 풍선(토스트) 알림으로 표시
- "기기 관리" 창에서 이름/MAC을 직접 입력하거나, 현재 PC에 페어링된 블루투스 기기 목록에서 골라서 추가
- "Windows 시작 시 자동 실행" 메뉴로 로그인 시 자동 실행 등록/해제
- `ToggleBlueTooth_Device.ps1`과 동일하게 WMI(Win32_PnPEntity)로 장치를 찾고,
  `cfgmgr32.dll`의 `CM_Enable_DevNode`/`CM_Disable_DevNode`를 직접 호출해 활성/비활성화한다
  (PowerShell 프로세스를 몰래 띄우지 않는다)

---

## 다운로드 (빌드 없이 바로 쓰기)

[Releases 페이지](https://github.com/Mino7406/BlueToothDevice_On-Off/releases/latest)에서
`BtTrayToggle.exe`를 받으면 된다. .NET 런타임이 내장된 단일 파일이라 별도 설치 없이 바로 실행된다.

> 서명되지 않은 exe라 처음 실행하면 **"Windows에서 PC를 보호했습니다"(SmartScreen)** 경고가 뜰 수 있다.
> **추가 정보** → **실행** 을 누르면 실행된다. (직접 빌드한 exe에서는 보통 뜨지 않고,
> 인터넷에서 내려받은 파일에만 붙는 표시(Mark of the Web) 때문에 나타나는 경고다.)

---

## 빌드하기

.NET 8 SDK 필요 (https://dotnet.microsoft.com/download/dotnet/8.0).

```
cd TrayApp/BtTrayToggle
dotnet build
```

### 배포용 단일 exe 만들기

```
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true
```

결과물은 `bin\Release\net8.0-windows\win-x64\publish\BtTrayToggle.exe` 하나로 생성되며,
사용자 PC에 .NET 런타임이 설치되어 있지 않아도 실행된다.

---

## 실행/사용 방법

1. `BtTrayToggle.exe` 실행 → 관리자 권한이 필요해 UAC 창이 뜬다 (장치를 Enable/Disable 하려면 필수).
2. 알림 영역(트레이)에 아이콘이 생긴다. 우클릭하면:
   - 등록된 기기 목록 (● 켜짐 / ○ 꺼짐 / ⚠ 찾을 수 없음) — 클릭하면 즉시 토글
   - **새로고침**: 상태 다시 조회
   - **기기 관리...**: 기기 추가/삭제
   - **Windows 시작 시 자동 실행**: 체크하면 로그인 시 자동 실행 등록
   - **종료**
3. "기기 관리..."에서:
   - **직접 추가...**: 이름 + MAC 주소(콜론 있어도 자동 정리) 입력
   - **자동 검색...**: 현재 PC에 페어링된 블루투스 기기를 나열해서 클릭 한 번으로 추가 (MAC을 직접 몰라도 됨)
4. 설정은 `%AppData%\BtTrayToggle\devices.json`에 저장된다.

> 관리자 매니페스트 앱이라 실행할 때마다(그리고 자동 시작 시에도) UAC가 한 번 뜬다.
> 이는 Windows 보안 모델상 우회할 수 없으며, PowerShell 스크립트판에서 작업 스케줄러로 UAC를 피하던
> 방식과 동일한 트릭(관리자 권한 예약 작업 등록 후 그 작업을 호출)을 앱 실행 파일에도 적용할 수 있다.

---

## 아이콘 교체

`app.ico`(블루투스 로고 + 톱니바퀴 배지)가 exe 파일 아이콘과 트레이 아이콘 양쪽에 쓰인다.
바꾸고 싶으면 `app.ico`를 원하는 아이콘으로 교체하면 끝이다 — `.csproj`의 `ApplicationIcon`이
exe 파일 아이콘을 설정하고, `TrayAppContext.cs`는 `Icon.ExtractAssociatedIcon(Application.ExecutablePath)`로
그 아이콘을 그대로 읽어와 트레이에 쓴다.

`TrayApp/_IconGen`은 `app.ico`를 코드로 그려서 생성한 스크립트다(여러 해상도를 하나의 .ico로 묶는 과정 포함).
직접 그린 아이콘을 다시 생성/수정하고 싶을 때 참고하면 된다.
