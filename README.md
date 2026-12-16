# u캡처

Windows에서 영역·전체 화면·창을 캡처하고 화살표·텍스트로 설명을 붙이는 도구입니다. 밝은 Windows 기본형 A안 디자인을 적용했습니다.

**0.5.1 설치파일을 게시했습니다. Windows 자동 환경에서 빌드·기능·앱 실행·설치·바로가기 검사를 통과했습니다.**

## 기능

- 영역 드래그, 전체 모니터, 선택 창 캡처
- 사용자 지정 전역 단축키
- 최근 캡처 최대 30개 보관·복원
- 사각형·화살표·펜·형광펜·텍스트·번호·불투명 가림·자르기
- PNG/JPG 저장 및 클립보드 복사
- 설치 시 바탕화면·시작 메뉴 바로가기
- 설치형 배포에서 패치 확인·다운로드 및 재시작 적용

## 설치

[Windows x64 설치파일 다운로드](https://github.com/lamprey15/UCapture/releases/download/v0.5.1/lamprey15.UCapture-win-Setup.exe) → 설치 → 바탕화면의 u캡처 아이콘을 실행하세요. SDK 설치나 Setup-and-Run.cmd 실행은 필요하지 않습니다.

기본 단축키는 영역 Ctrl+Shift+2, 전체 화면 Ctrl+Shift+3, 창 Ctrl+Shift+4입니다. 앱이 실행된 상태에서 동작하며 단축키 설정에서 변경할 수 있습니다.

[배포 페이지](https://github.com/lamprey15/UCapture/releases/tag/v0.5.1) · [성공한 검증 작업](https://github.com/lamprey15/UCapture/actions/runs/49683153917)

설치형 앱은 패치를 확인·다운로드하고 재시작해 적용하도록 구현했습니다. 두 버전 사이 실제 업데이트 적용/재시작 검증은 아직 완료하지 않았습니다.

Windows 10/11 x64를 대상으로 합니다. Windows 로그인 시 자동 실행은 아직 포함하지 않았습니다.

## 개발

C# / .NET 10 / WPF / Win32 / Velopack을 사용합니다.

Windows에서 Setup-and-Run.cmd를 실행하면 SDK 확인·설치와 개발용 빌드를 진행합니다. SDK가 있으면 PowerShell에서 scripts/test.ps1, scripts/build.ps1 순서로 실행할 수 있습니다.

## 검증 및 배포

main에 새 버전을 게시하면 GitHub Actions가 기존 기능 검사 → 앱 빌드 → 실제 exe 실행 검사 → 설치 패키지 생성 → 실제 설치·바로가기·설치된 앱 검사 순서로 진행합니다. 실패하면 Releases 게시는 중단합니다.

런타임 검사는 임시 데이터 폴더를 사용합니다. scripts/ui-smoke.ps1은 테스트 중 클립보드에 이미지를 기록합니다. scripts/install-smoke.ps1은 격리된 GitHub Windows runner에서 실행합니다. 검사 결과 JSON과 로그만 GitHub 아티팩트에 보관하며 캡처 이미지는 업로드하지 않습니다.

자동 검사가 실제 사용자의 모든 동작을 대체하지는 않습니다. 드래그·창 선택·혼합 배율 환경은 추가 확인 대상입니다.

## 데이터

최근 캡처와 단축키는 %LOCALAPPDATA%/UCapture에 저장됩니다. 캡처 이미지를 외부로 전송하지 않습니다. 업데이트 확인과 다운로드에는 GitHub 통신이 발생합니다.

UI 설계 이미지와 실행 검증 화면을 구분합니다. 기존 UCapture-ui-preview.png는 이전 설계도이며 실행 스크린샷이 아닙니다.

## 로컬 보관 원칙

캡처 이미지는 현재 Windows 사용자 PC에만 보관합니다. GitHub에는 프로그램과 업데이트를 배포하며 사용자 캡처는 업로드하지 않습니다. [데이터 보관 및 클립보드 안내](PRIVACY.md)를 확인하세요.

## 0.5.1 변경

100% 이미지 보기에 모니터 DPI를 보정하고 원본 픽셀 표시를 적용했습니다. 편집하지 않은 캡처는 원본 픽셀로 내보냅니다. 닫힌 배율/색상 선택창의 휠 입력을 막고 빈 배율 선택을 방어합니다. UI 예외는 팝업 대신 하단 안내와 로컬 진단으로 처리합니다.

원본 픽셀·PNG 왕복·휠 이벤트·기존 편집 검사와 앱 실행 검사는 Windows 자동 환경에서 수행했습니다. 사용자 PC의 동일 오류 및 혼합 DPI 실사용 재현 검증은 별도입니다.

0.5.1 검증: https://github.com/lamprey15/UCapture/actions/runs/49727341950
차이분 도구의 한글 경로 문제를 피하기 위해 전체 업데이트 패키지를 사용합니다.
