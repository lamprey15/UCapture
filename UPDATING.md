# GitHub 자동 업데이트 구성

## 앱

Velopack 1.2.161을 NuGet 패키지와 vpk 로컬 도구에 동일하게 고정했습니다. 부트스트랩은 Program.Main에서 WPF 초기화·중복 실행 잠금 전에 실행합니다.

UpdateService는 공개 저장소 `https://github.com/lamprey15/UCapture`의 안정 릴리스만 조회합니다. 앱에 GitHub 토큰을 넣지 않습니다. 시작할 때 및 6시간 주기로 확인·다운로드하며, 재시작은 현재 편집 결과를 먼저 저장한 후 별도 업데이터에게 맡깁니다. 다운로드된 패치는 다음 실행 시에도 적용할 수 있습니다. 캡처 파일은 외부에 업로드하지 않습니다. 업데이트 확인·다운로드를 위한 GitHub 통신은 발생합니다.

최근 캡처·설정 폴더는 `%LOCALAPPDATA%\UCapture`, 설치 ID는 `lamprey15.UCapture`입니다. 업데이트 패키지에 사용자 데이터 폴더를 넣지 않습니다.

## 배포

1. csproj의 Version을 예: 0.4.0 → 0.4.1로 변경.
2. main에 커밋. 단순 문서 변경으로 같은 버전을 다시 배포하지 않음.
3. Windows runner에서 기존 기능 검사 후 앱 전체를 컴파일.
4. 이전 릴리스가 있으면 다운로드하여 변경분 패키지 생성에 사용.
5. 동일 버전 vpk로 Setup.exe·패키지·업데이트 피드 생성.
6. 새 버전의 GitHub Release와 파일을 공개.

별도 유료 서버가 필요한 구조는 아닙니다. GitHub 자체 정책·이용 제한은 적용됩니다. 첫 릴리스는 이전 패키지가 없으므로 전체 설치 패키지로 생성합니다. 이후 변경분이 가능하면 사용하고 그렇지 않으면 전체 패키지로 처리합니다.

## 권한

검사 job은 contents:read, 게시 job만 contents:write를 요청합니다. 게시 인증은 GitHub Actions가 제공하는 단기 github.token을 VPK_TOKEN 환경변수로 전달합니다. 소스와 실행파일에 토큰을 하드코딩하지 않습니다.

## 검증 상태

현재 Linux 환경에는 .NET SDK가 없고 다운로드 연결도 차단되어 실제 빌드·설치·업데이트 왕복 검증은 남아 있습니다. GitHub 로그인 후 저장소 생성 및 워크플로 실행이 필요합니다. 실제 자동 업데이트 검증은 설치형 버전 두 개(예: 0.4.0 → 0.4.1)로 수행해야 합니다.

참고한 공식 문서:
- https://docs.velopack.io/getting-started/csharp
- https://docs.velopack.io/integrating/update-sources
- https://docs.velopack.io/distributing/github-actions
- https://docs.velopack.io/reference/cs/Velopack/UpdateManager

## 설치 바로가기

설치 패키지는 `--shortcuts Desktop,StartMenuRoot`로 바탕화면과 시작 메뉴에 u캡처 바로가기를 생성하도록 명시합니다. 이름은 packTitle에서, 아이콘은 u캡처 ICO에서 가져옵니다. 자동 시작은 별도 설정이며 이번 변경에는 포함하지 않습니다. Windows 설치 실기 검증은 아직 수행하지 못했습니다.
