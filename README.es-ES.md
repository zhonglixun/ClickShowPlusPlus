<h1 align="center">ClickShow++ — Efectos de clic y resaltado del cursor en Windows</h1>
<p align="center"><strong>En una grabación o al compartir pantalla, las ondas muestran dónde haces clic, el anillo sigue el arrastre y las flechas indican hacia dónde te desplazas.</strong></p>
<p align="center"><img src="docs/demo/motion.gif" width="100%" alt="ClickShow++: un anillo azul sigue al puntero al arrastrar y se expande al soltar"></p>

[简体中文](README.md) | [English](README.en-US.md) | [日本語](README.ja-JP.md) | [한국어](README.ko-KR.md) | **Español** | [Français](README.fr-FR.md) | [Deutsch](README.de-DE.md) | [Português (Brasil)](README.pt-BR.md) | [Русский](README.ru-RU.md) | [Italiano](README.it-IT.md)

[Descargar para Windows x64](https://github.com/zhonglixun/ClickShowPlusPlus/releases/latest) · [Notas de la versión](https://github.com/zhonglixun/ClickShowPlusPlus/releases) · [Notificar un problema](https://github.com/zhonglixun/ClickShowPlusPlus/issues)

## Descarga e instalación

Windows 10 (versión 1809 o posterior) o Windows 11, ambos de 64 bits (x64). **Para empezar, elige el instalador de la versión completa.** Incluye .NET. Para la versión portátil, descomprime el ZIP y ejecuta `ClickShow.exe`. Ambas usan `%APPDATA%\ClickShow\setting.json`.

| Versión estable 3.2.0 | Instalador | Portátil |
| --- | --- | --- |
| Completa · .NET incluido | [64,0 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.2.0/ClickShow-Setup-3.2.0.exe) | [63,5 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.2.0/ClickShowPlusPlus-Portable-3.2.0.zip) |
| Lite · requiere [.NET 8 Desktop Runtime x64](https://dotnet.microsoft.com/download/dotnet/8.0) | [2,4 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.2.0/ClickShow-Setup-3.2.0-lite.exe) | [462 KB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.2.0/ClickShowPlusPlus-Portable-3.2.0-lite.zip) |

## Primeros pasos

1. **Abre los ajustes.** Si eres nuevo, verás una guía de cuatro pasos: Clásico o Brillo, tema y color de acento de la interfaz, tamaño y ritmo de las ondas y efectos opcionales. Puedes omitirla y usar los ajustes recomendados. Para repetirla, ve a **General → Configuración → Volver a ejecutar la guía**.
2. **Prueba los colores.** En **Apariencia**, pasa el puntero sobre una de las ocho paletas para ver las ondas de los cinco botones. Haz clic para aplicarla. Prueba a hacer clic, arrastrar y girar la rueda en la vista previa superior.
3. **Cierra los ajustes.** Los efectos siguen activos. Haz clic con el botón derecho en el icono de ClickShow++ de la bandeja del sistema para volver a los ajustes o salir.

## Efectos del ratón

<table>
<tr>
<td width="50%" valign="top"><img src="docs/demo/clicks.gif" alt="Ondas de distintos colores para los cinco botones del ratón" width="100%"><br><strong>Cinco botones, cinco colores</strong><br>Asigna un color distinto a los botones izquierdo, central y derecho y a los laterales X1 y X2. Así se reconoce cada clic.</td>
<td width="50%" valign="top"><img src="docs/demo/hold.gif" alt="El anillo sigue al puntero durante el arrastre y se expande al soltar el botón" width="100%"><br><strong>Pulsación y arrastre</strong><br>Al arrastrar una ventana rápidamente, el anillo sigue más de cerca al puntero y se expande donde sueltas el botón. Puedes desactivar la inercia u ocultar el anillo al seleccionar texto.</td>
</tr>
<tr>
<td width="50%" valign="top"><img src="docs/demo/scroll.gif" alt="Indicadores de dirección que aparecen encima y debajo del puntero al desplazarse" width="100%"><br><strong>Dirección de la rueda</strong><br>Elige «Impulso suave» o «Doble arco». Los indicadores de subida y bajada tienen puntos de partida independientes y comparten la distancia recorrida.</td>
<td width="50%" valign="top"><img src="docs/demo/hover.gif" alt="Un marcador de color acompaña al puntero" width="100%"><br><strong>Puntero destacado</strong><br>Elige un círculo relleno o solo el contorno. Ajusta el tamaño, el color y el brillo para que destaque sobre el fondo.</td>
</tr>
<tr>
<td colspan="2" valign="top"><img src="docs/demo/trail.gif" alt="Un puntero que se mueve rápido se funde en una estela de luz y vuelve a ser el cursor original al detenerse" width="100%"><br><strong>Estela de alta velocidad</strong><br>Los movimientos rápidos dejan una estela de luz. Con «Transformar el puntero», el cursor se funde con ella y recupera su forma al detenerse.</td>
</tr>
</table>

> Los seis GIF se generaron con el motor de renderizado nativo de ClickShow++ 3.2.0, trayectorias programadas mediante scripts y fondos ilustrativos. Para reproducir el ritmo de las ondas de los cinco botones: tamaño **150**, duración **550 ms** y **Desacelerar (natural)**. **La estela está desactivada por defecto.**

## Ajustes útiles

En los ajustes, pulsa <kbd>Ctrl+F</kbd> y busca «desplazamiento». Elige un resultado con ↑ o ↓ y pulsa <kbd>Enter</kbd> para ir al control, que se resaltará unos instantes.

<picture><source media="(prefers-color-scheme: dark)" srcset="docs/demo/settings-dark-es-ES.png"><img src="docs/demo/settings-light-es-ES.png" width="100%" alt="Ajustes de apariencia de los efectos del ratón en ClickShow++"></picture>

> La captura muestra el fondo de color uniforme de la ventana inactiva. En equipos compatibles con Windows 11 y con los efectos de transparencia activados, Mica refleja los colores del fondo de escritorio en la ventana activa.

- **Perfiles claro y oscuro.** En **Perfiles → Seguir el sistema**, elige **Perfil claro** o **Perfil oscuro** para editar los colores de los botones sin cambiar el tema de Windows. Clásico o Brillo se aplica a ambos perfiles, al igual que los ajustes de las ondas y los interruptores de efectos que cambies en la guía.
- **Muestras de color.** Reflejan el estilo elegido. El selector conserva los colores confirmados en «Usados recientemente» hasta que sales de la aplicación. En los menús de la rueda y la estela puedes ver los colores y elegir el del botón izquierdo.
- **Restablecer solo una parte.** Pulsa la marca del valor predeterminado de un deslizador o restablece una tarjeta entera. Tras importar ajustes o restablecerlos todos, tienes 10 segundos para pulsar **Deshacer**.
- **Botones laterales.** En el dibujo, X2 está arriba y X1 abajo. Si los colores de las ondas están invertidos, intercambia X1 y X2. Si el controlador ha reasignado un botón, graba el botón o la combinación de teclas y guarda una regla por aplicación.
- **Excepciones a pantalla completa.** Oculta los efectos a pantalla completa, incluso sin bordes, o en aplicaciones concretas. Añade la aplicación de presentaciones a las excepciones para mantenerlos visibles.
- **Notificaciones de escritorio.** En **General** puedes activar o desactivar los avisos de actualizaciones, botones laterales sin asignar y errores. No aparecen a pantalla completa ni si Windows bloquea las notificaciones. Los mensajes de los ajustes siguen visibles.

<details>
<summary>Compilar desde el código fuente</summary>

Windows · .NET 8 SDK · [Inno Setup 6](https://jrsoftware.org/isinfo.php)

```powershell
dotnet test ClickShow.sln -c Release
dotnet publish ClickShow/ClickShow.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

Compila `installer/ClickShow.iss` con Inno Setup para crear el instalador.

</details>

---

Basado en [cuiliang/ClickShow](https://github.com/cuiliang/ClickShow), bajo [licencia MIT](LICENSE). El movimiento de la estela y el renderizado por campos de distancia toman como referencia [lyfiiu/FluidCursor](https://github.com/lyfiiu/FluidCursor). [Licencia MIT y derechos de autor de terceros](ClickShow/THIRD-PARTY-NOTICES.txt)
