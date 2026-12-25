<h1 align="center">ClickShow++ — Windows 마우스 효과 및 시각적 피드백</h1>
<p align="center"><strong>다섯 버튼 클릭 물결, 길게 누르기 고리, 스크롤 방향 표시, 포인터 마커와 선택형 혜성 꼬리를 갖춘 세련된 Windows 마우스 피드백.</strong></p>
<p align="center"><img src="docs/demo/motion.gif" width="100%" alt="ClickShow++ Windows 마우스 효과 데모: 클릭 물결, 길게 누르기 고리, 스크롤 표시와 포인터 마커"></p>

[简体中文](README.md) | [English](README.en-US.md) | [日本語](README.ja-JP.md) | **한국어** | [Español](README.es-ES.md) | [Français](README.fr-FR.md) | [Deutsch](README.de-DE.md) | [Português (Brasil)](README.pt-BR.md) | [Русский](README.ru-RU.md) | [Italiano](README.it-IT.md)

**ClickShow++** 앱은 Windows에서 클릭, 드래그, 스크롤 동작을 색으로 보여 줍니다. 평소 쓰던 커서는 그대로 유지됩니다.

[Windows x64용 다운로드](https://github.com/zhonglixun/ClickShowPlusPlus/releases/latest) · [릴리스 노트](https://github.com/zhonglixun/ClickShowPlusPlus/releases) · [문제 신고](https://github.com/zhonglixun/ClickShowPlusPlus/issues)


## 동작 미리 보기

> 애니메이션은 3.0.1 네이티브 효과를 실제 속도로 캡처한 뒤 보기 쉽도록 균등하게 확대한 것입니다. 배경과 포인터는 연출용입니다. 고속 이동 궤적은 기본적으로 꺼져 있으며 궤적 데모에서만 켭니다.

<table>
<tr>
<td width="50%" valign="top"><img src="docs/demo/clicks.gif" alt="마우스 버튼 다섯 개를 누를 때 각각 다른 색으로 퍼지는 물결" width="100%"><br><strong>버튼 다섯 개에 다섯 가지 색.</strong> 버튼마다 색을 지정하고 전체 세트를 ‘글로우’와 ‘클래식’으로 전환하거나 미리 준비된 팔레트 8개 중에서 시작할 수 있습니다.</td>
<td width="50%" valign="top"><img src="docs/demo/hold.gif" alt="드래그하는 동안 포인터를 따라가다가 버튼을 놓으면 퍼지는 고리" width="100%"><br><strong>길게 누르기와 드래그.</strong> 고리는 포인터를 따라가며 부드럽게 호흡하고, 놓으면 선택한 스타일로 퍼집니다. 호흡을 끄거나 텍스트 선택 중에는 숨길 수 있습니다.</td>
</tr>
<tr>
<td width="50%" valign="top"><img src="docs/demo/scroll.gif" alt="스크롤 방향에 따라 포인터 위아래에 나타나는 방향 표시" width="100%"><br><strong>스크롤 방향 표시.</strong> 절제된 ‘푸시’와 ‘더블 아크’ 두 스타일을 제공합니다. 위아래 방향은 포인터 위와 아래에 나타나며 색, 시작 위치, 이동 거리를 조절할 수 있습니다.</td>
<td width="50%" valign="top"><img src="docs/demo/hover.gif" alt="포인터를 따라 움직이는 색상 마커" width="100%"><br><strong>포인터를 더 눈에 띄게.</strong> 채움/윤곽과 빛 효과를 각각 고르고 색과 크기를 조정할 수 있습니다. 전체 화면이나 지정한 앱에서는 효과를 숨깁니다.</td>
</tr>
<tr>
<td colspan="2" valign="top"><img src="docs/demo/trail.gif" alt="빠르게 움직이는 포인터가 빛의 궤적으로 변했다가 멈추면 원래 커서로 돌아오는 모습" width="100%"><br><strong>고속 이동 궤적과 커서 변형(선택, 기본 꺼짐).</strong> 빠르게 움직이면 포인터가 빛의 궤적으로 변하고, 멈추면 원래 Windows 커서로 돌아옵니다. 설정에서 켜고 조정할 수 있습니다. 변형과 궤적 알고리즘은 lyfiiu 님의 <a href="https://github.com/lyfiiu/FluidCursor">FluidCursor</a>를 참고했습니다. <a href="ClickShow/THIRD-PARTY-NOTICES.txt">MIT 라이선스 및 저작권</a></td>
</tr>
</table>

## 내 취향에 맞게 설정하기

Windows 테마에 따라 라이트 프로필과 다크 프로필이 자동으로 전환됩니다. 설정 창에서 각 효과를 직접 확인해 보세요. 설정 창을 닫아도 ClickShow++는 시스템 트레이에서 계속 실행됩니다. 앱을 종료하려면 트레이 아이콘을 마우스 오른쪽 버튼으로 클릭하고 ‘종료’를 선택하세요.

<picture><source media="(prefers-color-scheme: dark)" srcset="docs/demo/settings-dark-ko-KR.png"><img src="docs/demo/settings-light-ko-KR.png" width="100%" alt="ClickShow++의 모양 설정과 효과 미리 보기"></picture>

## 설치

Windows 10 버전 1809 이상 또는 Windows 11(x64)에서 사용할 수 있습니다. **어떤 파일을 받을지 모르겠다면 설치형을 선택하세요.** 포터블 버전은 압축을 풀면 바로 실행할 수 있습니다. 두 버전 모두 `%APPDATA%\ClickShow\setting.json`에 저장된 설정을 공유합니다.

| 공개 버전 3.1.0 | 설치형 | 포터블 |
| --- | --- | --- |
| 전체 버전 · .NET 포함 | [63.9 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.1.0/ClickShow-Setup-3.1.0.exe) | [63.5 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.1.0/ClickShowPlusPlus-Portable-3.1.0.zip) |
| Lite · [.NET 8 Desktop Runtime x64](https://dotnet.microsoft.com/download/dotnet/8.0) 필요 | [2.3 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.1.0/ClickShow-Setup-3.1.0-lite.exe) | [403 KB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.1.0/ClickShowPlusPlus-Portable-3.1.0-lite.zip) |

<details>
<summary>소스 코드로 빌드하기</summary>

Windows · .NET 8 SDK · [Inno Setup 6](https://jrsoftware.org/isinfo.php)

```powershell
dotnet test ClickShow.sln -c Release
dotnet publish ClickShow/ClickShow.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

설치 프로그램을 만들려면 Inno Setup에서 `installer/ClickShow.iss`를 컴파일하세요.

</details>

[cuiliang/ClickShow](https://github.com/cuiliang/ClickShow)를 기반으로 만든 ClickShow++에는 길게 누르기와 스크롤 피드백, 앱별 숨기기, 라이트/다크 프로필, 전환 가능한 ‘클래식/글로우’ 효과, 선택형 커서 궤적이 추가되었습니다. [MIT](LICENSE).
