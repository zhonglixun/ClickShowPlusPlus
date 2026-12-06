[简体中文](README.md) | [English](README.en-US.md) | [日本語](README.ja-JP.md) | [한국어](README.ko-KR.md) | **Español** | [Français](README.fr-FR.md) | [Deutsch](README.de-DE.md) | [Português (Brasil)](README.pt-BR.md) | [Русский](README.ru-RU.md) | [Italiano](README.it-IT.md)

# ClickShow++ 2.7.1

Embellecedor de clics del ratón para Windows. Cada clic izquierdo, central, derecho, X1 y X2 extiende una onda de color junto al cursor.

![Demo de ondas](https://user-images.githubusercontent.com/1972649/122925974-f17ead00-d399-11eb-9c57-9b2f14dd5973.gif)

<p align="center">
  <img src="docs/screenshot-settings-light.png" width="49%" alt="Tema claro">
  <img src="docs/screenshot-settings-dark.png" width="49%" alt="Tema oscuro">
</p>

> Reescritura moderna de [cuiliang/ClickShow](https://github.com/cuiliang/clickshow) (basada en 1.4.1). Gracias al autor original. Interfaz y funciones totalmente reescritas; solo Windows 10/11.

## Comparado con el original

No es solo un cambio de aspecto. Frente a ClickShow 1.4.1, las mejoras más visibles son:

- Interfaz completa con Fluent Design / Mica de Windows 11 y 10 idiomas;
- Colores por botón, perfiles claro/oscuro, 8 temas y selector de color Fluent;
- Respuesta al mantener/arrastrar, 5 curvas de difusión, duración ajustable y frecuencia de actualización adaptativa;
- Silencio en pantalla completa y por programa, punto del ratón, controles de la bandeja e inicio automático;
- Actualizaciones integradas, importación/exportación, instalador/portátil y DPI Per-Monitor V2.

## Funciones

### Onda de clic
- Color y activación independientes para los cinco botones (izq/central/der/X1/X2), con selector de color y entrada hexadecimal;
- **8 temas de color predefinidos**: Clásico / Neón nocturno / Caramelo / Océano / Atardecer / Bosque / Baya / Macarrón — aplicación con un clic;


- **Duración de la animación** ajustable de 200 a 600 ms;
- **Frecuencia de fotogramas**: seguir automáticamente la pantalla actual o fijar en 30 / 60 / 90 / 120 fps;
- **Respuesta al mantener**: un anillo respirante sigue el cursor al pulsar o arrastrar y se expande al soltar;
- **5 estilos de difusión**: lineal / desaceleración (natural) / frenado fuerte (agua) / ligero rebote / elástico;
- Vista previa con doble fondo: prueba el efecto en escenas claras y oscuras al instante.

### Respuesta al desplazamiento
- Muestra la dirección junto al cursor al desplazar; permite ajustar los inicios hacia arriba/abajo y el recorrido común;
- Incluye una vista previa con la animación real a velocidad reducida.

### Perfiles claro y oscuro
Los temas claro y oscuro se guardan por separado (tamaño, colores, duración, estilo); cambian con el tema del sistema o se fijan a uno.

### Punto del ratón
Indicador circular que sigue al cursor, con tamaño y color ajustables y activación independiente.

### Silencio
- **Ocultar en pantalla completa**: sin efectos cuando la ventana en primer plano llena la pantalla — juegos y vídeos limpios;
- **Silencio por programa**: añade programas (escribiendo, explorando o capturando el primero plano) para ocultar el efecto mientras estén activos.

### Idioma de la interfaz
简体中文 / English / 日本語 / 한국어 / Español / Français / Deutsch / Português (Brasil) / Русский / Italiano. Sigue el idioma del sistema en el primer inicio; se cambia en Ajustes.

### Bandeja
- Clic izquierdo en el icono de la bandeja para abrir Ajustes;
- Menú contextual: abrir ajustes / mostrar ondas / punto del cursor / salir;
- Las ondas y el punto del cursor se activan o desactivan al instante sin cambiar su configuración.

## Requisitos

Windows 10 1809+ o Windows 11 (x64). Tiempo de ejecución incluido — **no se necesita .NET**.

## Instalación

**Elige versión**: `ClickShow-Setup-2.7.1.exe` incluye el runtime de .NET (~63 MB) y funciona en cualquier Windows 10/11; `ClickShow-Setup-2.7.1-lite.exe` ocupa solo ~2.3 MB pero **requiere .NET 8 Desktop Runtime (x64)**; sin él la aplicación no arranca (el instalador lo detecta y ofrece la descarga). Si dudas, usa la completa.

También hay dos portátiles: `ClickShowPlusPlus-Portable-2.7.1.zip` (completa, ~63 MB) y `ClickShowPlusPlus-Portable-2.7.1-lite.zip` (Lite, ~0,26 MB, mismo requisito).

1. Descarga ClickShow-Setup-2.7.1.exe desde la página de Releases de este repositorio;
2. Ejecuta el asistente: ruta de instalación personalizada (si eliges la raíz de una unidad se añade una carpeta automáticamente); accesos directos opcionales;
3. Si hay una versión anterior en ejecución, el instalador pedirá cerrarla.

Versión portátil: descarga ClickShowPlusPlus-Portable-2.7.1.zip, descomprime y ejecuta — sin instalación; la configuración vive en %APPDATA%/ClickShow.

## Actualizar desde 1.x

- Tus ajustes antiguos (`Documentos/ClickShow.setting`) migran automáticamente al primer inicio a `%APPDATA%/ClickShow/setting.json` — colores y opciones se conservan;
- Los perfiles claro y oscuro comienzan como copias idénticas;
- Instalar sobre la versión anterior mantiene ajustes y autoarranque.

## Compilar

```
dotnet publish ClickShow/ClickShow.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

Instalador: compila `installer/ClickShow.iss` con [Inno Setup 6](https://jrsoftware.org/isinfo.php).

## Preguntas frecuentes

- **¿No hay onda en pantalla completa?** "Ocultar en pantalla completa" está haciendo su trabajo — desactívalo en Ajustes;
- **¿"Pausar onda" en la bandeja está gris?** El gancho del ratón no se instaló (raro) — reinicia la aplicación;
- **¿Entrada de autoarranque rota tras desinstalar?** El desinstalador limpia la entrada del registro automáticamente.

## Historial

### 2.7.1 (2026-12)
- Corregida la respiración del anillo de pulsación, que se detenía tras un solo ciclo;
- Unificados tamaño, trazo y opacidad de respiración entre la vista previa y el efecto real; el anillo vuelve al 55% inicial y sigue ligeramente más grueso;
- Corregido el anillo que no se redimensionaba al pasar entre monitores con DPI distinto, con nuevas pruebas de DPI y respiración.

### 2.7.0 (2026-12)
- Se separó el runtime en segundo plano de la ventana de ajustes: el inicio silencioso en la bandeja es más rápido y usa menos recursos en reposo;
- Los efectos de clic, el anillo de pulsación, el punto del ratón y el aviso de desplazamiento usan ahora superficies nativas, con un seguimiento más fluido en pantallas de alta frecuencia;
- La configuración se guarda de forma atómica con copia de seguridad y la actualización añade tiempo límite, cancelación, selección de edición y verificación SHA-256;
- Se añadieron pruebas automatizadas, registros de diagnóstico y manejo global de excepciones para mejorar estabilidad y mantenimiento.

### 2.6.2 (2026-12)
- Corregida la ventana de ajustes completamente blanca introducida en 2.6.1;
- La integración de bandeja WinForms/WPF se sustituyó por un TaskbarIcon WPF dedicado, conservando el menú Fluent y mejorando el primer clic derecho, las notificaciones y la recuperación tras reiniciar la barra de tareas.

### 2.6.1 (2026-12)
- Se corrigió la actualización repetida o el parpadeo de los iconos de notificación al activar el aviso de rueda sobre la barra de tareas o el área de notificación;
- El primer clic derecho en el icono de la bandeja tras un inicio silencioso ahora responde correctamente.

### 2.6.0 (2026-12)
- Añadido un color de acento personalizado junto a los ocho preajustes, aplicado al instante en toda la interfaz;
- El color del aviso de rueda ahora puede seguir cualquier botón del ratón o usar un color personalizado;
- El aviso de rueda se activa de forma predeterminada en instalaciones nuevas; las configuraciones existentes conservan su estado anterior;
- Seguimiento del puntero reelaborado para mantenerse fluido al mover el ratón rápido, sin temblores, arrastre ni indicadores residuales;
- Mejorada la compatibilidad de importación/exportación y la cobertura de los diez idiomas.

### 2.5.0 (2026-12)
- Respuesta de dirección al usar la rueda, con inicios ajustables, recorrido común y vista previa real;
- Iconos de aplicaciones en la lista de silencio y marcas predeterminadas en los controles deslizantes;
- Barra de desplazamiento estática más discreta y mejor adaptación de ventanas estrechas, textos y traducciones.

### 2.4.0 (2026-12)
- Avisos proactivos de actualización mediante notificación de bandeja, indicador en navegación y menú de bandeja;
- Ocho paletas de acento y modos de interfaz Sistema / Claro / Oscuro;
- Sombras y estados más coherentes en tarjetas, controles segmentados, interruptores, muestras y menús, con una fuente de sistema unificada;
- Selector de color, exportación con marca de tiempo y ciclo de vida del anillo de pulsación mejorados.

### 2.3.0 (2026-12)
- Respuesta al mantener/arrastrar con respiración opcional y ocultación al seleccionar texto;
- Selección Automático / 30 / 60 / 90 / 120 fps con adaptación por pantalla;
- Animaciones de vista previa movidas a una capa de composición aislada;
- Corregidos el cierre desde la bandeja, la reapertura de instancia única y las fugas de suscripciones.

### 2.2.0 (2026-11)
- Interfaz de ajustes reconstruida con Fluent Design / Mica de Windows 11 y una superficie continua para barra de título, navegación y contenido.
- Nuevos controles segmentados, interruptores, deslizadores, filas de color, temas predefinidos y menú de bandeja.
- Selector de color rediseñado con teclado, vista previa de transparencia y validación clara.
- Revisión de los 10 idiomas y del diseño adaptable para eliminar textos cortados.
- Compatibilidad DPI Per-Monitor V2 y ajustes de renderizado claro/oscuro.

### 2.1.8 (2026-11)
- Esquinas redondeadas con borde de 1px, acorde con las tarjetas;
- La tarjeta «Personalizado» muestra los cinco colores actuales;
- El botón de actualización usa el color de acento solo cuando hay novedades.

### 2.1.7 (2026-11)
- Iconos de ratón completos con el botón correspondiente resaltado; X1/X2 comparten los dos botones laterales izquierdos;
- El punto usa un icono circular con el color actual;
- La tarjeta «Personalizado» muestra los cinco colores actuales en vivo;
- Se eliminan los botones «Cerrar» redundantes de cada página.

### 2.1.6 (2026-11)
- Barra de título dibujada por la app: los botones de ventana se integran arriba a la derecha y maximizar no deja bordes negros;
- Los temas predefinidos pasan a tarjetas que muestran los cinco colores;
- Iconos de ratón para izquierdo, central, derecho, X1, X2 y el punto;
- Selector de color renovado: cuadrado SV, barra de tono, alfa, HEX/RGB y muestras.

### 2.1.5 (2026-11)
- Restaurados los ocho temas predefinidos (Forest, Berry y Macaron se perdieron en el rediseño de la 2.1);
- Los campos hexadecimales se actualizan al instante al elegir un tema o un color.

### 2.1.4 (2026-11)
- La tarjeta de actualización cambia de idioma al instante al cambiar el idioma de la interfaz;
- Se sustituyó el rectángulo de foco punteado por un contorno redondeado suave.

### 2.1.3 (2026-11)
- Corregido el error «descarga fallida» tras completarse la descarga en la actualización integrada (el archivo seguía abierto al verificarlo);
- La barra de progreso ahora muestra el progreso real, con el porcentaje y el tamaño en su propia línea;
- Corregido el análisis de versión en la ruta alternativa de comprobación.

### 2.1.2 (2026-11)
- Corregido el retraso del punto del ratón al moverlo rápido;
- Corregido el cierre inesperado al abrir el selector de color; el campo hexadecimal ya no corta el texto;
- Nuevos iconos laterales (aspecto, silencio, ondas y punto); el del punto muestra el color actual en tiempo real.

### 2.1.1 (2026-10)
- Interfaz reescrita: ajustes en una sola ventana, temas claro/oscuro según el sistema, 10 idiomas;
- Render de la onda rehecho: animación por transformación de escala (fotogramas completos en pantallas de alta frecuencia), antialiasing vectorial, duración y estilo de difusión ajustables;
- 8 temas de color predefinidos, perfiles claro y oscuro independientes;
- Ocultación en pantalla completa y silencio por programa;
- Selector de color + hexadecimal; pausa desde la bandeja; importar/exportar configuración;
- .NET Framework 4.7.2 → .NET 8 (archivo único autocontenido), instalador con Inno Setup.

### 1.4.1 y anteriores
Ve las [versiones del proyecto original](https://github.com/cuiliang/clickshow/releases).

## Licencia
Misma licencia que el proyecto original (ver LICENSE). Gracias a [cuiliang](https://github.com/cuiliang) por el ClickShow original.
