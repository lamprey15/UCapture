# 설치파일 배포 상태 · 2026-12-16

u캡처 0.5.0을 GitHub Releases에 게시했습니다.

| 단계 | 상태 | 근거 |
|---|---|---|
| 코드 작성 | 완료 | A안 UI, 3가지 캡처 모드, 사용자 단축키, 최근 30개, 편집/저장, 업데이트 구성 |
| Windows 빌드 | 성공 | .NET 10 SDK, win-x64 self-contained publish |
| 기능 검사 | 통과 | 좌표·단축키·30개 기록·복원·손상 파일·내보내기 픽셀·undo/redo |
| 앱 실행 | 통과 | 게시용 exe의 시작·전역 단축키 등록·트레이·창 렌더링·GDI 화면 캡처·클립보드 |
| 실제 설치 | 통과 | Setup.exe 설치, 바탕화면/시작 메뉴 바로가기 대상 경로, 설치된 앱 실행 검사 |
| GitHub 소스/설치파일 | 게시 완료 | 공개 저장소 main 및 v0.5.0 |
| 두 버전 사이 업데이트 | 미실행 | 첫 버전 게시 완료, 후속 버전으로 검증 필요 |
| 사용자 PC 실사용 | 미실행 | Windows 10/11, 드래그·창 선택·혼합 DPI 추가 확인 필요 |

검증 작업: https://github.com/lamprey15/UCapture/actions/runs/49683153917

테스트된 코드: 3c02d50415518452de4f355a11a4bbe682264f9e

배포: https://github.com/lamprey15/UCapture/releases/tag/v0.5.0

GitHub runner 운영체제는 Windows Server 2025입니다. Windows 10/11에서 검사를 수행했다고 표현하지 않습니다. 실행 성능·메모리 벤치마크와 코드 서명은 완료하지 않았습니다. Windows 로그인 자동 실행은 아직 구현하지 않았습니다.

## 발견한 문제와 조치

- 편집 화면의 배치/스크롤 상태에 의존한 내보내기에서 투명 이미지가 발생했습니다. 원본 이미지와 주석 요소를 별도로 합성하도록 수정한 후 가림·배경·해상도·undo/redo 픽셀 검사를 통과했습니다.
- 설치된 한글 바로가기의 대상 경로를 WScript.Shell에서 읽지 못했습니다. Unicode IShellLinkW와 경로 정규화를 사용하도록 검사 코드를 수정한 후 두 바로가기의 실제 대상 파일을 확인했습니다.
- 실패한 검사에서 배포를 중단했으며 모든 단계를 통과한 여섯 번째 작업에서 첫 설치파일을 게시했습니다.

실행 검증 이미지와 결과 JSON은 Actions의 UCapture-Windows-validation 및 UCapture-installer-validation 아티팩트에 있습니다. UCapture-ui-preview.png는 이전 설계 이미지이며 실행 화면이 아닙니다.

RuntimeSmoke는 임시 데이터 폴더와 별도 인스턴스 잠금을 사용하며 업데이트 통신을 하지 않습니다. 자동 실행 검사는 클립보드에 캡처 이미지를 씁니다. 설치 검사는 격리 GitHub Actions 환경에서만 실행하도록 제한했습니다.

## 로컬 보관 기준 보강 · 2026-12-16

PRIVACY.md에 사용자별 로컬 보관·외부 통신·클립보드 범위를 명시했습니다. 검사 이미지 업로드를 제외하고 JSON/로그만 업로드하도록 변경했습니다.

검증 작업 https://github.com/lamprey15/UCapture/actions/runs/49722074373 에서 기능 검사·빌드·실제 앱 실행을 통과했습니다. UCapture-Windows-validation 아티팩트를 내려받아 runtime-results.json만 있으며 이미지 파일이 없음을 확인했습니다. 기존 0.5.0 설치파일과 앱 실행 코드는 변경하지 않았습니다. 이전 작업의 테스트 화면 아티팩트는 과거 기록으로 남아 있습니다.
