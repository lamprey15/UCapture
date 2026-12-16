# u캡처 0.6.0 · WPF UI 밝은 테마

선택한 1번 WPF UI를 실제 프로그램에 적용했습니다. 시안 이미지가 아닙니다.

## 적용

- WPF-UI 4.3.0을 앱과 테스트에 동일하게 고정했습니다. .NET 10 대상 공식 패키지를 사용합니다.
- 공식 ThemesDictionary(Light)와 ControlsDictionary를 시작 시 로드합니다.
- 공통 버튼은 Wpf.Ui.Controls.Button, 설명/단축키 입력은 Wpf.Ui.Controls.TextBox를 사용합니다.
- 실행창·결과창·설정창은 FluentWindow를 사용하고 기존 캡처 선택 오버레이는 유지합니다.
- 최근 캡처 카드는 밝은 테마에 맞춰 테두리·모서리·선택 상태와 간격을 통일했습니다.
- 첫 줄: 설명 입력, 되돌리기, 다시 실행, 색상, 두께.
- 둘째 줄: 주석 도구, 배율, 복사, 저장. 작은 창에서는 가로 스크롤하며 세 번째 도구줄로 접히지 않습니다.
- 설명 입력은 실제 텍스트 대신 placeholder를 사용합니다. 입력이 없으면 설명을 먼저 작성하도록 안내합니다.
- 결과창 제목에 현재 버전이 표시됩니다.

## 검증

https://github.com/lamprey15/UCapture/actions/runs/49741735946

Windows 기능 검사·빌드·NuGet 알려진 취약점 조회·실제 exe 실행·설치·바로가기·설치된 exe 실행을 통과했습니다. 추가로 2줄 구조, 위쪽 설명/undo/redo의 실제 WPF UI 타입, 테마 리소스 및 배포 라이선스 파일을 확인했습니다. 기존 화질·휠 overflow·일괄 저장·클립보드 제외 표식·기록 삭제·중복 실행 검사도 통과했습니다.

자동 검사는 미적 평가를 대신하지 않습니다. 사용자 PC의 외형/혼합 DPI/실제 입력 동작 검증은 추가 확인 대상입니다. 검사 이미지와 사용자 캡처는 GitHub에 업로드하지 않습니다.

## 라이선스

공식 WPF UI 및 포함 Fluent System Icons의 MIT 고지는 THIRD-PARTY-NOTICES에 보관하고, 게시/설치 폴더의 Licenses에 복사합니다. 설치된 exe 검사에서도 두 파일 존재를 확인합니다. 별도로 Segoe Fluent Icons 글꼴을 복사하지 않았습니다.

공식 출처:
- https://github.com/lepoco/wpfui/tree/4.3.0
- https://github.com/lepoco/wpfui/blob/4.3.0/LICENSE
- https://github.com/microsoft/fluentui-system-icons/blob/main/LICENSE
