<h1 align="center">ClickShow++ — Efectos de clic para Windows</h1>
<p align="center"><img src="docs/demo/motion.gif" width="100%" alt="ClickShow++: un anillo azul sigue al puntero al arrastrar y se expande al soltar"></p>

[简体中文](README.md) | [English](README.en-US.md) | [日本語](README.ja-JP.md) | [한국어](README.ko-KR.md) | **Español** | [Français](README.fr-FR.md) | [Deutsch](README.de-DE.md) | [Português (Brasil)](README.pt-BR.md) | [Русский](README.ru-RU.md) | [Italiano](README.it-IT.md)

[Descargar para Windows x64](https://github.com/zhonglixun/ClickShowPlusPlus/releases/latest) · [Notas de la versión](https://github.com/zhonglixun/ClickShowPlusPlus/releases) · [Notificar un problema](https://github.com/zhonglixun/ClickShowPlusPlus/issues)

## Descarga e instalación

**¿No sabes qué descargar? Elige el instalador de la versión completa.** Ya incluye .NET. Si tienes instalado [.NET 8 Desktop Runtime x64](https://dotnet.microsoft.com/download/dotnet/8.0), Lite ocupa menos y ofrece las mismas funciones.

| 3.4.0 · Windows x64 | Instalador (.exe) | Portátil (.zip) |
| --- | :---: | :---: |
| Completa · .NET incluido | **[64,1 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShow-Setup-3.4.0.exe)** | [63,6 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShowPlusPlus-Portable-3.4.0.zip) |
| Lite · sin .NET | [2,5 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShow-Setup-3.4.0-lite.exe) | [555 KB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShowPlusPlus-Portable-3.4.0-lite.zip) |

- **El instalador de Lite** comprueba si tienes el entorno de ejecución. Si no lo encuentra, pulsa **Sí** para abrir la página de descarga. Instálalo y vuelve a ejecutar el instalador de Lite.
- **Versión portátil:** descomprime el ZIP y ejecuta `ClickShow.exe`. La versión instalada y la portátil comparten el archivo `%APPDATA%\ClickShow\setting.json`.

Windows 10 (versión 1809 o posterior) o Windows 11, ambos de 64 bits (x64).

## Primeros pasos

1. **Elige tus efectos.** La guía inicial tiene cuatro pasos: estilo (Clásico o Brillo), colores de la interfaz, tamaño y ritmo de las ondas y efectos opcionales. Para repetirla, ve a **General → Configuración → Volver a ejecutar la guía**.
2. **Prueba los colores.** En **Apariencia**, pasa el puntero sobre una de las ocho paletas para ver las ondas de los cinco botones. Haz clic para aplicarla. Prueba a hacer clic, arrastrar y girar la rueda en la vista previa superior.
3. **Cierra los ajustes.** Los efectos siguen activos. Haz clic con el botón derecho en el icono de ClickShow++ de la bandeja del sistema para volver a los ajustes o salir.

> [!TIP]
> Aunque puedes saltarte la guía y usar los ajustes recomendados, te aconsejo probarla. El tamaño de onda de **150** viene del ClickShow original. Elige un tamaño y una velocidad que te resulten cómodos y deja los detalles para después.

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
<td width="50%" valign="top"><img src="docs/demo/focus.gif" alt="Un halo plateado se cierra alrededor del puntero, lo sigue brevemente y se expande" width="100%"><br><strong>Foco del puntero (desactivado por defecto)</strong><br>Actívalo en «Escenas» y pulsa dos veces la tecla Ctrl izquierda. Un halo plateado sigue al puntero y se expande al hacer clic o tras 6 segundos sin mover el ratón.</td>
<td width="50%" valign="top"><img src="docs/demo/double-click.gif" alt="Fusión · Floración · Lente" width="100%"><br><strong>Eco de doble clic (desactivado por defecto)</strong><br>Elige el efecto del segundo clic en «Apariencia → Onda de clic». De izquierda a derecha: Fusión, Floración y Lente.</td>
</tr>
<tr>
<td colspan="2" valign="top"><img src="docs/demo/trail.gif" alt="Un puntero que se mueve rápido se funde en una estela de luz y vuelve a ser el cursor original al detenerse" width="100%"><br><strong>Estela de alta velocidad (desactivada por defecto)</strong><br>Los movimientos rápidos dejan una estela de luz. Con «Transformar el puntero», el cursor se funde con ella y recupera su forma al detenerse.</td>
</tr>
</table>

> Para conseguir el ritmo de los clics de la demostración, elige **Brillo**, tamaño **150**, duración **550 ms** y **Desacelerar (natural)**.
>
> ClickShow++ generó los GIF a partir de acciones programadas del ratón. Los movimientos y los fondos son ilustrativos.

En pantallas grandes, prueba «Oscurecer toda la pantalla» (desactivado por defecto). Solo se oscurece la pantalla en la que está el puntero, excepto el interior del halo.

Para activar el foco del puntero también puedes pulsar dos veces la tecla Ctrl derecha, agitar el ratón o definir un atajo. Las cuatro opciones se inspiran en [Find My Mouse de Microsoft PowerToys](https://learn.microsoft.com/es-es/windows/powertoys/mouse-utilities#find-my-mouse).

> [!WARNING]
> Si PowerToys usa el mismo gesto, pueden aparecer los dos halos a la vez. Elige gestos distintos o activa la localización del puntero en una sola aplicación.

## Ajustes útiles

Busca en los ajustes con <kbd>Ctrl+F</kbd> o <kbd>/</kbd>. Selecciona un resultado para ir al ajuste, que se resaltará brevemente.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/demo/settings-dark-es-ES.png">
  <img src="docs/demo/settings-light-es-ES.png" width="100%" alt="Ajustes de apariencia de los efectos del ratón en ClickShow++">
</picture>

> La captura muestra el fondo de color uniforme de la ventana inactiva. En equipos compatibles con Windows 11 y con los efectos de transparencia activados, Mica refleja los colores del fondo de escritorio en la ventana activa.

- **Muestra lo que haces.** El atajo predeterminado <kbd>Ctrl+Alt+2</kbd> activa el **Modo presentación**. Junto al puntero verás el botón pulsado, los dobles clics, los arrastres y la dirección de la rueda. Púlsalo de nuevo para recuperar tu apariencia habitual.
- **Que solo tú veas los efectos.** En «Escenas», desactiva «Mostrar efectos en capturas y grabaciones de pantalla». Seguirás viendo los efectos, pero las aplicaciones compatibles no los capturarán. Requiere Windows 10, versión 2004 o posterior.
- **Pausa los efectos.** Por defecto, <kbd>Ctrl+Alt+1</kbd> activa y desactiva todos los efectos. Para que se reanuden solos, elige 10 o 30 minutos en **Escenas → Silencio temporal**.
- **Solo en la pantalla de la presentación.** Si usas varias pantallas, selecciónalas en **Escenas → Pantallas con efectos**. También puedes guardar una apariencia distinta para cada aplicación.
- **Menos distracciones.** El **Punto adaptable** aparece al mover el ratón, se desvanece al parar y deja paso a la onda al hacer clic.
- **Perfiles claro y oscuro.** En **Perfiles → Seguir el sistema**, elige **Perfil claro** o **Perfil oscuro** para editar los colores de los botones sin cambiar el tema de Windows. Clásico o Brillo se aplica a ambos perfiles, al igual que los ajustes de las ondas y los interruptores de efectos que cambies en la guía.
- **Muestras de color.** Reflejan el estilo elegido. El selector conserva los colores confirmados en «Usados recientemente» hasta que sales de la aplicación. En los menús de la rueda y la estela puedes ver los colores y elegir el del botón izquierdo.
- **Restablecer solo una parte.** Pulsa la marca del valor predeterminado de un deslizador o restablece una tarjeta entera. Tras importar ajustes o restablecerlos todos, tienes 10 segundos para pulsar **Deshacer**.
- **Botones laterales.** En el dibujo, X2 está arriba y X1 abajo. Si los colores de las ondas están invertidos, intercambia X1 y X2. Si el controlador ha reasignado un botón, graba el botón o la combinación de teclas y guarda una regla por aplicación.
- **Excepciones a pantalla completa.** Oculta los efectos a pantalla completa, incluso sin bordes, o en aplicaciones concretas. Añade la aplicación de presentaciones a las excepciones para mantenerlos visibles.
- **Notificaciones de escritorio.** En **General** puedes activar o desactivar los avisos de actualizaciones, botones laterales sin asignar y errores. No aparecen a pantalla completa ni si Windows bloquea las notificaciones. Los mensajes de los ajustes siguen visibles.
- **Si notas que la aplicación va lenta.** En «General → Diagnóstico», activa «Diagnóstico detallado», reproduce el problema y exporta el informe. Se registran datos durante un máximo de 5 minutos. El informe se guarda en tu equipo y no se envía automáticamente.

<details>
<summary>Compilar desde el código fuente</summary>

Windows · PowerShell 7.4+ · .NET 8 SDK · [Inno Setup 6](https://jrsoftware.org/isinfo.php)

```powershell
pwsh -NoProfile -File ./tools/build-windows.ps1
```

Si las pruebas pasan, encontrarás los instaladores, los ZIP portátiles y las sumas de comprobación de las versiones completa y Lite en `release-assets/windows-*/packages/`. El comando no firma ni publica archivos.

</details>

---

[Privacidad](docs/privacy.md#english) (English / 中文)

Basado en [cuiliang/ClickShow](https://github.com/cuiliang/ClickShow), bajo [licencia MIT](LICENSE). El movimiento de la estela y el renderizado por campos de distancia toman como referencia [lyfiiu/FluidCursor](https://github.com/lyfiiu/FluidCursor). [Licencia MIT y derechos de autor de terceros](ClickShow/THIRD-PARTY-NOTICES.txt)
