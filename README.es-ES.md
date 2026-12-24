<h1 align="center">ClickShow++ — Efectos de ratón para Windows</h1>
<p align="center"><strong>Respuesta visual refinada para el ratón en Windows: ondas de cinco botones, anillos al mantener pulsado, indicadores de desplazamiento, marcadores del puntero y una estela opcional.</strong></p>
<p align="center"><img src="docs/demo/motion.gif" width="100%" alt="Demostración de efectos de ratón en Windows de ClickShow++: ondas de clic, anillos de pulsación, indicadores de desplazamiento y marcadores del puntero"></p>

[简体中文](README.md) | [English](README.en-US.md) | [日本語](README.ja-JP.md) | [한국어](README.ko-KR.md) | **Español** | [Français](README.fr-FR.md) | [Deutsch](README.de-DE.md) | [Português (Brasil)](README.pt-BR.md) | [Русский](README.ru-RU.md) | [Italiano](README.it-IT.md)

**ClickShow++** da color a los clics, los arrastres y el desplazamiento en Windows. Tu puntero sigue siendo el de siempre.

[Descargar para Windows x64](https://github.com/zhonglixun/ClickShowPlusPlus/releases/latest) · [Notas de la versión](https://github.com/zhonglixun/ClickShowPlusPlus/releases) · [Notificar un problema](https://github.com/zhonglixun/ClickShowPlusPlus/issues)


## Los efectos en acción

> Los GIF se capturaron de los efectos nativos de 3.0.1 a velocidad real y se ampliaron de forma uniforme para verlos mejor; el fondo y el puntero son ilustrativos. La estela de alta velocidad está desactivada por defecto y solo se activa en su propia demostración.

<table>
<tr>
<td width="50%" valign="top"><img src="docs/demo/clicks.gif" alt="Ondas de distintos colores para los cinco botones del ratón" width="100%"><br><strong>Cinco botones, cinco colores.</strong> Asigna un color a cada botón, cambia todo el conjunto entre «Brillo» y «Clásico» o parte de una de las ocho paletas.</td>
<td width="50%" valign="top"><img src="docs/demo/hold.gif" alt="El anillo sigue al puntero durante el arrastre y se expande al soltar el botón" width="100%"><br><strong>Mantén pulsado y arrastra.</strong> El anillo sigue al puntero y late suavemente; al soltar se abre con el estilo elegido. Puedes desactivar la respiración u ocultarlo al seleccionar texto.</td>
</tr>
<tr>
<td width="50%" valign="top"><img src="docs/demo/scroll.gif" alt="Indicadores de dirección que aparecen encima y debajo del puntero al desplazarse" width="100%"><br><strong>Indicación de desplazamiento.</strong> Elige entre «Empuje» y «Doble arco». Las señales hacia arriba y hacia abajo aparecen encima y debajo del puntero, con color, inicio y recorrido ajustables.</td>
<td width="50%" valign="top"><img src="docs/demo/hover.gif" alt="Un marcador de color acompaña al puntero" width="100%"><br><strong>Mantén el puntero a la vista.</strong> Elige el marcador relleno o hueco y el brillo por separado, y ajusta color y tamaño. Puedes ocultar los efectos a pantalla completa o en aplicaciones concretas.</td>
</tr>
<tr>
<td colspan="2" valign="top"><img src="docs/demo/trail.gif" alt="Un puntero que se mueve rápido se funde en una estela de luz y vuelve a ser el cursor original al detenerse" width="100%"><br><strong>Estela de alta velocidad y transformación del cursor (opcional, desactivada de forma predeterminada).</strong> Al moverte rápido, el puntero se funde en una estela de luz; al detenerte, vuelve tu cursor original de Windows. Actívala y ajústala en Ajustes. Los algoritmos de movimiento y estela se inspiran en <a href="https://github.com/lyfiiu/FluidCursor">FluidCursor</a> de lyfiiu. <a href="ClickShow/THIRD-PARTY-NOTICES.txt">Licencia MIT y derechos de autor</a></td>
</tr>
</table>

## A tu gusto

Los perfiles claro y oscuro cambian con el tema de Windows. Prueba cada efecto en Ajustes. Al cerrar la ventana, ClickShow++ sigue en la bandeja del sistema. Para salir, haz clic con el botón derecho en su icono y elige «Salir».

<picture><source media="(prefers-color-scheme: dark)" srcset="docs/demo/settings-dark-es-ES.png"><img src="docs/demo/settings-light-es-ES.png" width="100%" alt="Ajustes de apariencia de los efectos del ratón en ClickShow++"></picture>

## Instalación

Windows 10 a partir de la versión 1809 o Windows 11 · x64. **Si tienes dudas, elige el instalador.** Para usar la versión portátil, descomprime el archivo y ejecuta la aplicación. Ambas versiones comparten el archivo de configuración `%APPDATA%\ClickShow\setting.json`.

| Versión estable 3.0.1 | Instalador | Portátil |
| --- | --- | --- |
| Completa · .NET incluido | [63,9 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.0.1/ClickShow-Setup-3.0.1.exe) | [63,4 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.0.1/ClickShowPlusPlus-Portable-3.0.1.zip) |
| Lite · requiere [.NET 8 Desktop Runtime x64](https://dotnet.microsoft.com/download/dotnet/8.0) | [2,3 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.0.1/ClickShow-Setup-3.0.1-lite.exe) | [369 KB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.0.1/ClickShowPlusPlus-Portable-3.0.1-lite.zip) |

<details>
<summary>Compilar desde el código fuente</summary>

Windows · .NET 8 SDK · [Inno Setup 6](https://jrsoftware.org/isinfo.php)

```powershell
dotnet test ClickShow.sln -c Release
dotnet publish ClickShow/ClickShow.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

Compila `installer/ClickShow.iss` con Inno Setup para crear el instalador.

</details>

Basado en [cuiliang/ClickShow](https://github.com/cuiliang/ClickShow). ClickShow++ añade indicación al mantener pulsado y al desplazarse, silencio por aplicación, perfiles claro y oscuro, efectos «Clásico» y «Brillo» intercambiables y una estela opcional para el cursor. [MIT](LICENSE).
