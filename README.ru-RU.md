<h1 align="center">ClickShow++ — эффекты мыши для Windows</h1>
<p align="center"><strong>Доработанная визуальная реакция мыши в Windows: волны для пяти кнопок, кольца удержания, подсказки прокрутки, маркеры указателя и дополнительный световой след.</strong></p>
<p align="center"><img src="docs/demo/motion.gif" width="100%" alt="Демонстрация эффектов мыши ClickShow++ в Windows: волны от щелчков, кольца удержания, подсказки прокрутки и маркеры указателя"></p>

[简体中文](README.md) | [English](README.en-US.md) | [日本語](README.ja-JP.md) | [한국어](README.ko-KR.md) | [Español](README.es-ES.md) | [Français](README.fr-FR.md) | [Deutsch](README.de-DE.md) | [Português (Brasil)](README.pt-BR.md) | **Русский** | [Italiano](README.it-IT.md)

**ClickShow++** подсвечивает щелчки мыши, перетаскивание и прокрутку в Windows. Курсор остаётся таким, к какому вы привыкли.

[Скачать для Windows x64](https://github.com/zhonglixun/ClickShowPlusPlus/releases/latest) · [Что нового](https://github.com/zhonglixun/ClickShowPlusPlus/releases) · [Сообщить о проблеме](https://github.com/zhonglixun/ClickShowPlusPlus/issues)


## Эффекты в действии

> Анимации получены с нативных эффектов 3.0.1 в реальной скорости и равномерно увеличены для наглядности; фон и указатель — иллюстративные. След при быстром движении по умолчанию выключен и включается только для своей демонстрации.

<table>
<tr>
<td width="50%" valign="top"><img src="docs/demo/clicks.gif" alt="Цветные волны от щелчков каждой из пяти кнопок мыши" width="100%"><br><strong>Пять кнопок, пять цветов.</strong> Назначьте цвет каждой кнопке, переключайте весь набор между «Сиянием» и «Классикой» или начните с одной из восьми палитр.</td>
<td width="50%" valign="top"><img src="docs/demo/hold.gif" alt="Кольцо следует за курсором при перетаскивании и расширяется при отпускании кнопки" width="100%"><br><strong>Удержание и перетаскивание.</strong> Кольцо следует за курсором и мягко пульсирует, а при отпускании раскрывается в выбранном стиле. Пульсацию можно отключить или скрыть кольцо при выделении текста.</td>
</tr>
<tr>
<td width="50%" valign="top"><img src="docs/demo/scroll.gif" alt="Указатели направления появляются над и под курсором при прокрутке" width="100%"><br><strong>Направление прокрутки.</strong> Выберите сдержанный стиль «Толчок» или «Двойная дуга». Указатели вверх и вниз появляются над и под курсором; цвет, начальная точка и путь настраиваются.</td>
<td width="50%" valign="top"><img src="docs/demo/hover.gif" alt="Цветной маркер следует за указателем мыши" width="100%"><br><strong>Курсор на виду.</strong> Отдельно выберите сплошной или контурный маркер и световой эффект, затем настройте цвет и размер. В полноэкранном режиме и выбранных приложениях эффекты можно скрыть.</td>
</tr>
<tr>
<td colspan="2" valign="top"><img src="docs/demo/trail.gif" alt="Быстро движущийся указатель превращается в световой след и при остановке снова становится исходным курсором" width="100%"><br><strong>Световой след и превращение курсора (необязательно, по умолчанию выключено).</strong> При быстром движении указатель превращается в световой след, а при остановке возвращается исходный курсор Windows. Включите и настройте его в параметрах. Алгоритмы движения и следа вдохновлены <a href="https://github.com/lyfiiu/FluidCursor">FluidCursor</a> от lyfiiu. <a href="ClickShow/THIRD-PARTY-NOTICES.txt">Лицензия MIT и авторские права</a></td>
</tr>
</table>

## Настройте под себя

Светлый и тёмный профили переключаются вместе с темой Windows. Попробуйте каждый эффект прямо в настройках. Если закрыть окно настроек, ClickShow++ продолжит работать в области уведомлений. Чтобы выйти, щёлкните значок правой кнопкой мыши и выберите «Выход».

<picture><source media="(prefers-color-scheme: dark)" srcset="docs/demo/settings-dark-ru-RU.png"><img src="docs/demo/settings-light-ru-RU.png" width="100%" alt="Настройки внешнего вида и предпросмотр эффектов ClickShow++"></picture>

## Установка

Windows 10 (версия 1809 или новее) или Windows 11 · x64. **Если сомневаетесь, выберите установщик.** Портативную версию можно запустить сразу после распаковки архива. Обе версии используют общий файл настроек `%APPDATA%\ClickShow\setting.json`.

| Стабильная версия 3.0.1 | Установщик | Портативная версия |
| --- | --- | --- |
| Полная версия · .NET в комплекте | [63,9 МБ](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.0.1/ClickShow-Setup-3.0.1.exe) | [63,4 МБ](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.0.1/ClickShowPlusPlus-Portable-3.0.1.zip) |
| Lite · требуется [.NET 8 Desktop Runtime x64](https://dotnet.microsoft.com/download/dotnet/8.0) | [2,3 МБ](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.0.1/ClickShow-Setup-3.0.1-lite.exe) | [369 КБ](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.0.1/ClickShowPlusPlus-Portable-3.0.1-lite.zip) |

<details>
<summary>Сборка из исходного кода</summary>

Windows · .NET 8 SDK · [Inno Setup 6](https://jrsoftware.org/isinfo.php)

```powershell
dotnet test ClickShow.sln -c Release
dotnet publish ClickShow/ClickShow.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

Чтобы создать установщик, скомпилируйте `installer/ClickShow.iss` в Inno Setup.

</details>

Основано на [cuiliang/ClickShow](https://github.com/cuiliang/ClickShow). ClickShow++ добавляет отклик на удержание и прокрутку, скрытие эффектов для отдельных приложений, два профиля — светлый и тёмный, переключаемые стили «Классика/Сияние» и необязательный след курсора. [MIT](LICENSE).
