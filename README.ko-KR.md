<h1 align="center">ClickShow++ — Windows 마우스 클릭 효과와 커서 강조 표시</h1>
<p align="center"><strong>화면을 녹화하거나 공유할 때 클릭한 곳은 물결로, 드래그는 고리로, 스크롤 방향은 화살표로 보여 주세요.</strong></p>
<p align="center"><img src="docs/demo/motion.gif" width="100%" alt="ClickShow++: 드래그하면 파란 고리가 포인터를 따라가고 버튼을 놓으면 퍼집니다"></p>

[简体中文](README.md) | [English](README.en-US.md) | [日本語](README.ja-JP.md) | **한국어** | [Español](README.es-ES.md) | [Français](README.fr-FR.md) | [Deutsch](README.de-DE.md) | [Português (Brasil)](README.pt-BR.md) | [Русский](README.ru-RU.md) | [Italiano](README.it-IT.md)

[Windows x64용 다운로드](https://github.com/zhonglixun/ClickShowPlusPlus/releases/latest) · [릴리스 노트](https://github.com/zhonglixun/ClickShowPlusPlus/releases) · [문제 신고](https://github.com/zhonglixun/ClickShowPlusPlus/issues)

## 다운로드 및 설치

Windows 10 버전 1809 이상과 Windows 11(x64)을 지원합니다. **처음이라면 .NET이 포함된 전체 버전 설치형을 권장합니다.** 포터블 버전은 ZIP 파일을 풀고 `ClickShow.exe`를 실행하세요. 두 버전은 `%APPDATA%\ClickShow\setting.json`에 저장된 설정을 공유합니다.

| 공개 버전 3.2.0 | 설치형 | 포터블 |
| --- | --- | --- |
| 전체 버전 · .NET 포함 | [64.0 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.2.0/ClickShow-Setup-3.2.0.exe) | [63.5 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.2.0/ClickShowPlusPlus-Portable-3.2.0.zip) |
| Lite · [.NET 8 Desktop Runtime x64](https://dotnet.microsoft.com/download/dotnet/8.0) 필요 | [2.4 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.2.0/ClickShow-Setup-3.2.0-lite.exe) | [462 KB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.2.0/ClickShowPlusPlus-Portable-3.2.0-lite.zip) |

## 처음 시작하기

1. **설정 창을 여세요.** 처음 사용하는 경우 가이드가 열립니다. 클래식 또는 글로우, 화면 테마와 강조색, 물결 크기와 속도, 추가 효과를 네 단계로 설정합니다. 건너뛰면 추천 설정으로 시작합니다. 나중에 **일반 → 설정 파일 → 설정 가이드 다시 실행**에서 다시 선택할 수 있습니다.
2. **적용하기 전에 확인하세요.** **모양**에서 8가지 색상 프리셋에 포인터를 올리면 버튼 5개의 물결이 보입니다. 마음에 드는 프리셋을 클릭한 뒤 위쪽 미리 보기 영역에서 클릭, 드래그, 스크롤을 해 보세요.
3. **설정 창을 닫아도 효과는 유지됩니다.** 설정을 다시 열거나 앱을 종료하려면 시스템 트레이의 ClickShow++ 아이콘을 마우스 오른쪽 버튼으로 클릭하세요.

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
<td colspan="2" valign="top"><img src="docs/demo/trail.gif" alt="빠르게 움직이는 포인터가 빛의 궤적으로 변했다가 멈추면 원래 커서로 돌아오는 모습" width="100%"><br><strong>고속 이동 궤적</strong><br>마우스를 빠르게 움직이면 빛의 궤적이 남습니다. ‘포인터 모양 변환’을 켜면 포인터가 궤적에 녹아들었다가 멈추면 원래 모습으로 돌아옵니다.</td>
</tr>
</table>

> GIF 6개는 스크립트로 지정한 이동 경로를 따라 ClickShow++ 3.2.0의 네이티브 렌더러로 그렸습니다. 배경은 설명용입니다. 다섯 버튼의 물결 효과를 따라 하려면 크기는 **150**, 시간은 **550ms**, 확산 방식은 **감속(자연)**으로 설정하세요. **고속 이동 궤적은 기본적으로 꺼져 있습니다.**

## 자주 쓰는 설정

설정 창에서 <kbd>Ctrl+F</kbd>를 누르고 ‘스크롤’을 검색해 보세요. ↑ ↓로 결과를 고른 뒤 <kbd>Enter</kbd>를 누르면 해당 항목으로 이동하고 잠시 강조 표시됩니다.

<picture><source media="(prefers-color-scheme: dark)" srcset="docs/demo/settings-dark-ko-KR.png"><img src="docs/demo/settings-light-ko-KR.png" width="100%" alt="ClickShow++의 모양 설정과 효과 미리 보기"></picture>

> 화면은 비활성 창의 단색 배경을 보여 줍니다. Mica를 지원하는 Windows 11 PC에서 투명 효과를 켜면 활성 창의 배경에 바탕 화면 배경 무늬의 색상이 반영됩니다.

- **라이트와 다크.** **프로필 → 시스템 따르기**에서 Windows 테마를 바꾸지 않고도 **라이트 프로필**과 **다크 프로필**의 버튼 색을 따로 편집할 수 있습니다. 클래식과 글로우 중 선택한 스타일은 공통입니다. 가이드에서 바꾼 물결 설정과 추가 효과의 켜짐·꺼짐 상태도 양쪽에 적용됩니다.
- **색상 미리 보기.** 선택한 스타일이 색상 견본에 반영됩니다. 확정한 색은 앱을 종료할 때까지 색상 선택기의 ‘최근 사용’에서 다시 고를 수 있습니다. 스크롤과 궤적 메뉴에서 색을 미리 보거나 왼쪽 버튼 색을 따르도록 설정하세요.
- **필요한 부분만 복원.** 슬라이더의 기본값 표시를 누르면 값 하나만, 카드의 복원 버튼을 누르면 해당 카드만 초기화됩니다. 설정을 가져오거나 전체를 초기화한 뒤에는 10초 안에 **실행 취소**를 누를 수 있습니다.
- **측면 버튼.** 그림에서 위쪽 버튼은 X2, 아래쪽 버튼은 X1입니다. 파동 색상이 반대로 나오면 X1과 X2를 맞바꾸세요. 드라이버에서 버튼을 재지정했다면 실제 버튼이나 키 조합을 기록해 앱별 규칙으로 저장할 수 있습니다.
- **전체 화면 예외.** 전체 화면, 테두리 없는 전체 화면 또는 지정한 앱에서 효과를 숨길 수 있습니다. 발표용 앱을 예외로 등록하면 전체 화면에서도 효과가 보입니다.
- **데스크톱 알림.** 업데이트, 미지정 측면 버튼, 오류 알림은 **일반**에서 켜고 끕니다. 전체 화면이거나 Windows에서 알림을 차단하면 팝업이 뜨지 않습니다. 설정 창 안의 메시지는 그대로 표시됩니다.

<details>
<summary>소스 코드로 빌드하기</summary>

Windows · .NET 8 SDK · [Inno Setup 6](https://jrsoftware.org/isinfo.php)

```powershell
dotnet test ClickShow.sln -c Release
dotnet publish ClickShow/ClickShow.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

설치 프로그램을 만들려면 Inno Setup에서 `installer/ClickShow.iss`를 컴파일하세요.

</details>

---

[cuiliang/ClickShow](https://github.com/cuiliang/ClickShow)를 바탕으로 개발했으며 [MIT 라이선스](LICENSE)를 따릅니다. 혜성 궤적의 움직임과 거리장 렌더링은 [lyfiiu/FluidCursor](https://github.com/lyfiiu/FluidCursor)를 참고했습니다. [타사 MIT 라이선스 및 저작권 고지](ClickShow/THIRD-PARTY-NOTICES.txt)
