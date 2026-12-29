<h1 align="center">ClickShow++ — Windows 마우스 클릭 효과</h1>
<p align="center"><img src="docs/demo/motion.gif" width="100%" alt="ClickShow++: 드래그하면 파란 고리가 포인터를 따라가고 버튼을 놓으면 퍼집니다"></p>

[简体中文](README.md) | [English](README.en-US.md) | [日本語](README.ja-JP.md) | **한국어** | [Español](README.es-ES.md) | [Français](README.fr-FR.md) | [Deutsch](README.de-DE.md) | [Português (Brasil)](README.pt-BR.md) | [Русский](README.ru-RU.md) | [Italiano](README.it-IT.md)

[Windows x64용 다운로드](https://github.com/zhonglixun/ClickShowPlusPlus/releases/latest) · [릴리스 노트](https://github.com/zhonglixun/ClickShowPlusPlus/releases) · [문제 신고](https://github.com/zhonglixun/ClickShowPlusPlus/issues)

## 다운로드 및 설치

**어떤 파일을 받을지 모르겠다면 전체 버전 설치 파일을 선택하세요.** .NET이 포함되어 있습니다. 이미 [.NET 8 Desktop Runtime x64](https://dotnet.microsoft.com/download/dotnet/8.0)이 설치되어 있다면 기능은 같고 용량은 작은 Lite 버전을 쓰세요.

| 3.4.0 · Windows x64 | 설치형 (.exe) | 포터블 (.zip) |
| --- | :---: | :---: |
| 전체 버전 · .NET 포함 | **[64.1 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShow-Setup-3.4.0.exe)** | [63.6 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShowPlusPlus-Portable-3.4.0.zip) |
| Lite · .NET 미포함 | [2.5 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShow-Setup-3.4.0-lite.exe) | [555 KB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShowPlusPlus-Portable-3.4.0-lite.zip) |

- **Lite 설치 프로그램**이 런타임을 확인합니다. 찾지 못하면 ‘예’를 눌러 다운로드 페이지를 여세요. 런타임을 설치한 뒤 설치 프로그램을 다시 실행하세요.
- **포터블 버전**은 ZIP 파일을 풀고 `ClickShow.exe`를 실행하세요. 설치형과 포터블 버전은 `%APPDATA%\ClickShow\setting.json` 파일을 함께 사용합니다.

Windows 10 버전 1809 이상과 Windows 11(x64)을 지원합니다.

## 처음 시작하기

1. **원하는 효과를 고르세요.** 처음 설정을 열면 클래식과 글로우 중 하나를 고르고 화면 색상, 물결 크기와 속도, 추가 효과를 네 단계로 설정합니다. 다시 설정하려면 ‘일반 → 설정 파일 → 설정 가이드 다시 실행’을 선택하세요.
2. **적용하기 전에 확인하세요.** **모양**에서 8가지 색상 프리셋에 포인터를 올리면 버튼 5개의 물결이 보입니다. 마음에 드는 프리셋을 클릭한 뒤 위쪽 미리 보기 영역에서 클릭, 드래그, 스크롤을 해 보세요.
3. **설정 창을 닫아도 효과는 유지됩니다.** 설정을 다시 열거나 앱을 종료하려면 시스템 트레이의 ClickShow++ 아이콘을 마우스 오른쪽 버튼으로 클릭하세요.

> [!TIP]
> 추천 설정으로 바로 시작할 수도 있지만, 가이드를 한 번 따라가 보세요. 물결 크기의 기본값인 **150**은 원래 ClickShow에서 쓰던 값입니다. 보기 편한 크기와 속도부터 고르고 나머지는 나중에 조절해도 됩니다.

## 마우스 효과 미리 보기

<table>
<tr>
<td width="50%" valign="top"><img src="docs/demo/clicks.gif" alt="마우스 버튼 다섯 개를 누를 때 각각 다른 색으로 퍼지는 물결" width="100%"><br><strong>버튼별 클릭 물결</strong><br>왼쪽, 가운데, 오른쪽 버튼과 측면 버튼 X1, X2에 각각 다른 색을 지정하면 어떤 버튼을 눌렀는지 한눈에 알 수 있습니다.</td>
<td width="50%" valign="top"><img src="docs/demo/hold.gif" alt="드래그하는 동안 포인터를 따라가다가 버튼을 놓으면 퍼지는 고리" width="100%"><br><strong>길게 누르기와 드래그</strong><br>창을 빠르게 드래그해도 고리가 포인터를 더 가깝게 따라가며 버튼을 놓은 자리에서 퍼집니다. 이동 관성을 끄거나 텍스트를 선택할 때 고리를 숨길 수 있습니다.</td>
</tr>
<tr>
<td width="50%" valign="top"><img src="docs/demo/scroll.gif" alt="스크롤 방향에 따라 포인터 위아래에 나타나는 방향 표시" width="100%"><br><strong>스크롤 방향</strong><br>‘살짝 밀기’와 ‘이중 곡선’ 중에서 선택하세요. 위아래 표시의 시작 위치는 따로 정하고, 이동 거리는 두 방향에 공통으로 적용합니다.</td>
<td width="50%" valign="top"><img src="docs/demo/hover.gif" alt="포인터를 따라 움직이는 색상 마커" width="100%"><br><strong>포인터 강조</strong><br>속이 찬 원이나 테두리만 있는 고리를 선택하세요. 배경에 맞게 색상, 크기, 빛 효과를 조절할 수 있습니다.</td>
</tr>
<tr>
<td width="50%" valign="top"><img src="docs/demo/focus.gif" alt="은백색 고리가 포인터에 모여 잠시 따라가다가 바깥으로 퍼지는 모습" width="100%"><br><strong>포인터 조명(기본값: 꺼짐)</strong><br>‘장면’에서 켠 뒤 왼쪽 Ctrl을 두 번 누르세요. 은백색 고리가 포인터에 모여 움직임을 따라갑니다. 마우스를 6초간 멈추거나 클릭하면 고리가 퍼지며 사라집니다.</td>
<td width="50%" valign="top"><img src="docs/demo/double-click.gif" alt="빛의 합류 · 모아 피기 · 탄성 렌즈" width="100%"><br><strong>더블 클릭 이중 물결(기본값: 꺼짐)</strong><br>‘모양 → 클릭 물결’에서 두 번째 클릭 효과를 고르세요. 왼쪽부터 ‘빛의 합류’, ‘모아 피기’, ‘탄성 렌즈’입니다.</td>
</tr>
<tr>
<td colspan="2" valign="top"><img src="docs/demo/trail.gif" alt="빠르게 움직이는 포인터가 빛의 궤적으로 변했다가 멈추면 원래 커서로 돌아오는 모습" width="100%"><br><strong>고속 이동 궤적(기본값: 꺼짐)</strong><br>마우스를 빠르게 움직이면 빛의 궤적이 남습니다. ‘포인터 모양 변환’을 켜면 포인터가 궤적에 녹아들었다가 멈추면 원래 모습으로 돌아옵니다.</td>
</tr>
</table>

> 예시와 같은 클릭 효과를 내려면 ‘글로우’에서 물결 크기를 **150**, 시간을 **550ms**, 확산 방식을 ‘감속(자연)’으로 설정하세요.
>
> GIF는 스크립트로 지정한 마우스 동작을 ClickShow++로 렌더링한 것입니다. 마우스 경로와 배경은 예시입니다.

큰 화면에서 포인터를 찾기 어렵다면 ‘화면 전체 어둡게’(기본값: 꺼짐)를 켜 보세요. 포인터가 있는 화면만 어두워지고 고리 안쪽은 그대로 보입니다.

‘포인터 조명’ 실행 방법을 오른쪽 Ctrl 두 번 누르기, 마우스 흔들기, 사용자 지정 단축키로 바꿀 수도 있습니다. 네 가지 실행 방법은 [Microsoft PowerToys의 내 마우스 찾기](https://learn.microsoft.com/ko-kr/windows/powertoys/mouse-utilities#find-my-mouse)를 참고했습니다.

> [!WARNING]
> PowerToys에서도 같은 동작을 쓰면 두 고리가 동시에 나타날 수 있습니다. 서로 다른 동작을 선택하거나 한 앱에서만 포인터 찾기 기능을 켜세요.

## 자주 쓰는 설정

설정 창에서 <kbd>Ctrl+F</kbd> 또는 <kbd>/</kbd>를 눌러 검색하세요. 결과를 선택하면 해당 설정으로 이동해 잠시 강조 표시합니다.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/demo/settings-dark-ko-KR.png">
  <img src="docs/demo/settings-light-ko-KR.png" width="100%" alt="ClickShow++의 모양 설정과 효과 미리 보기">
</picture>

> 화면은 비활성 창의 단색 배경을 보여 줍니다. Mica를 지원하는 Windows 11 PC에서 투명 효과를 켜면 활성 창의 배경에 바탕 화면 배경 무늬의 색상이 반영됩니다.

- **작업을 보여 줄 때.** 기본 단축키 <kbd>Ctrl+Alt+2</kbd>로 ‘발표 모드’를 켜면 포인터 옆에 누른 버튼, 더블 클릭, 드래그, 스크롤 방향이 표시됩니다. 다시 누르면 평소 모습으로 돌아갑니다.
- **내 화면에만 효과 표시하기.** ‘장면’에서 ‘스크린샷과 화면 녹화에 효과 표시’를 끄세요. 내 화면에는 효과가 보이지만 이 기능을 지원하는 앱으로 캡처하거나 녹화하면 효과가 빠집니다. Windows 10 버전 2004 이상이 필요합니다.
- **잠시 끄기.** 기본 단축키 <kbd>Ctrl+Alt+1</kbd>로 ‘모든 효과’를 켜고 끕니다. 자동으로 다시 켜려면 ‘장면 → 일시 무음’에서 10분 또는 30분을 선택하세요.
- **발표 화면에만 표시하기.** 모니터가 여러 대라면 ‘장면 → 효과를 표시할 모니터’에서 선택하세요. 앱마다 다른 모양을 저장할 수도 있습니다.
- **마우스 점이 화면을 가린다면** ‘마우스 점 자동 표시’를 켜세요. 움직이면 나타나고 멈추면 사라지며 클릭할 때는 물결만 보입니다.
- **라이트와 다크.** **프로필 → 시스템 따르기**에서 Windows 테마를 바꾸지 않고도 **라이트 프로필**과 **다크 프로필**의 버튼 색을 따로 편집할 수 있습니다. 클래식과 글로우 중 선택한 스타일은 공통입니다. 가이드에서 바꾼 물결 설정과 추가 효과의 켜짐·꺼짐 상태도 양쪽에 적용됩니다.
- **색상 미리 보기.** 선택한 스타일이 색상 견본에 반영됩니다. 확정한 색은 앱을 종료할 때까지 색상 선택기의 ‘최근 사용’에서 다시 고를 수 있습니다. 스크롤과 궤적 메뉴에서 색을 미리 보거나 왼쪽 버튼 색을 따르도록 설정하세요.
- **필요한 부분만 복원.** 슬라이더의 기본값 표시를 누르면 값 하나만, 카드의 복원 버튼을 누르면 해당 카드만 초기화됩니다. 설정을 가져오거나 전체를 초기화한 뒤에는 10초 안에 **실행 취소**를 누를 수 있습니다.
- **측면 버튼.** 그림에서 위쪽 버튼은 X2, 아래쪽 버튼은 X1입니다. 파동 색상이 반대로 나오면 X1과 X2를 맞바꾸세요. 드라이버에서 버튼을 재지정했다면 실제 버튼이나 키 조합을 기록해 앱별 규칙으로 저장할 수 있습니다.
- **전체 화면 예외.** 전체 화면, 테두리 없는 전체 화면 또는 지정한 앱에서 효과를 숨길 수 있습니다. 발표용 앱을 예외로 등록하면 전체 화면에서도 효과가 보입니다.
- **데스크톱 알림.** 업데이트, 미지정 측면 버튼, 오류 알림은 **일반**에서 켜고 끕니다. 전체 화면이거나 Windows에서 알림을 차단하면 팝업이 뜨지 않습니다. 설정 창 안의 메시지는 그대로 표시됩니다.
- **버벅일 때 진단 보고서 내보내기.** ‘일반 → 문제 진단’에서 ‘상세 진단’을 켜고 문제를 재현한 뒤 보고서를 내보내세요. 최대 5분간 기록합니다. 보고서는 이 기기에만 저장되며 자동으로 전송되지 않습니다.

<details>
<summary>소스 코드로 빌드하기</summary>

Windows · PowerShell 7.4+ · .NET 8 SDK · [Inno Setup 6](https://jrsoftware.org/isinfo.php)

```powershell
pwsh -NoProfile -File ./tools/build-windows.ps1
```

테스트를 통과하면 일반 버전과 Lite 버전의 설치 프로그램, 포터블 ZIP 파일, 체크섬이 `release-assets/windows-*/packages/`에 저장됩니다. 이 명령은 서명이나 배포를 하지 않습니다.

</details>

---

[개인정보 처리방침](docs/privacy.md#english) (English / 中文)

[cuiliang/ClickShow](https://github.com/cuiliang/ClickShow)를 바탕으로 개발했으며 [MIT 라이선스](LICENSE)를 따릅니다. 혜성 궤적의 움직임과 거리장 렌더링은 [lyfiiu/FluidCursor](https://github.com/lyfiiu/FluidCursor)를 참고했습니다. [타사 MIT 라이선스 및 저작권 고지](ClickShow/THIRD-PARTY-NOTICES.txt)
