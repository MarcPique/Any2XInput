# Any2XInput

Aplicación Windows para usar mandos de distintas marcas como Xbox 360 virtuales. Interfaz local con degradados rosa/naranja, perfiles, prueba de entrada, LED por mando y recurso 3D creado en TRELLIS Studio.

La versión 2.1.0 incluye diez idiomas en Ajustes y elimina los lemas decorativos. El idioma se guarda al seleccionarlo y también se aplica a la bandeja. Los nombres personalizados y las asignaciones se conservan.

También corrige los ejes duplicados del Nova Lite Home+A en Windows y cambia la prueba de entrada de 10 Hz a un canal sincronizado con el refresco de pantalla, sin acumular estados antiguos. La vista permite elegir **Entrada del mando** o **Salida del perfil**; no cambia tus perfiles guardados.

## Idiomas

Español, inglés, francés, alemán, italiano, portugués, ruso, chino simplificado, japonés y coreano. Selecciona **Ajustes → Idioma**. Las etiquetas y avisos se traducen; los registros técnicos y errores del sistema conservan su texto original.

[Descargar para Windows x64](https://github.com/MarcPique/Any2XInput/releases/latest).

## Abrir

Ejecuta **`app\Any2XInput.exe`**. Conserva toda la carpeta `app`; el ejecutable depende de sus archivos adjuntos. Windows 10/11 x64 y Microsoft Edge WebView2 Runtime. El runtime .NET está incluido. La salida Xbox requiere ViGEmBus (instalación separada).

1. Conecta el mando por USB o empareja con Windows y enciéndelo.
2. Selecciona su tarjeta en **Mandos**.
3. Elige un perfil y pulsa **Aplicar al mando**.
4. **Prueba de entrada** muestra botones, sticks, gatillos y sensores disponibles. **Entrada del mando** muestra los controles físicos normalizados; **Salida del perfil**, las asignaciones y zonas muertas aplicadas. El panel técnico se actualiza al desplegarlo.

La app no tiene un máximo artificial de entradas o grupos. **XInput solo ofrece cuatro plazas simultáneas por juego.** Las salidas adicionales dependen del driver y pueden aparecer como «sin plaza XInput». No se puede eliminar ese límite cambiando la interfaz.

## Color del LED

Está directamente en el panel del mando: colores rápidos, selector, hexadecimal y brillo 0–100%. Se guarda por mando, separado del color del perfil. Solo aparece activo si el dispositivo anuncia soporte RGB en su conexión actual. Un mando puede tener luces físicas sin permitir control RGB desde Windows.

## Perfiles y mandos genéricos

Incluye Xbox automático, Nintendo por etiquetas, Move izquierdo/derecho y bases editables para volante, HOTAS y arcade/retro. Puedes crear o duplicar perfiles, ajustar zona muerta, respuesta e inversión, activar vibración y asignar inclinación a un stick. Las asignaciones de volantes/pedales y HOTAS varían por modelo: ajusta sus ejes antes de jugar.

Los nombres comerciales se resuelven con un catálogo por fabricante/modelo. Por ejemplo, `3537:1041` aparece como **GameSir Nova Lite**. Los identificadores quedan en **Nombre y datos técnicos**. Allí también puedes guardar tu propio nombre. La identidad del dispositivo y sus perfiles no dependen de cómo lo llames.

En **Perfiles**, **Capturar** permite pulsar un botón o mover un eje del mando seleccionado. Guarda el perfil para aplicarlo. También puedes editar expresiones:

| Expresión | Función |
| --- | --- |
| `auto` / `none` | Mapa automático / desactivar |
| `b0` | Botón físico, índice desde cero |
| `a0` / `a1~` | Eje físico / eje invertido |
| `+a0` / `-a0` | Mitad positiva / negativa de un eje |
| `h0:1`, `h0:2`, `h0:4`, `h0:8` | Arriba, derecha, abajo e izquierda de la primera cruceta |
| `c:A`, `c:RT`, etc. | Reasignar una entrada ya normalizada |

## Move y combinación

La lectura de ZCM1/ZCM2 procede de [MarcPique/MoveWindows](https://github.com/MarcPique/MoveWindows), revisión `e61069d82c4b7d821ddee422b4ff1673a494eae5`, licencia MIT. Se incluyen sus bibliotecas Core e HID con pequeños ajustes de nulabilidad y rutas; este proyecto conserva la atribución y licencia originales.

Para el primer emparejamiento, usa MoveWindows por USB. Después cierra su traducción Xbox y sus acciones de teclado/ratón si vas a usar aquí el mismo mando. Pulsa PS. USB puede servir para cargar o emparejar sin transmitir botones: solo los datos recientes activan la salida.

Para combinar dos Moves, asigna **Move · Izquierdo** y **Move · Derecho** y pon el mismo número de grupo en ambos. Grupo **0** significa independiente; cualquier grupo positivo combina sus entradas. También admite combinar más de dos fuentes. **Centrar** toma la inclinación actual como reposo. Es control por acelerómetro, no seguimiento óptico ni un puntero absoluto sin deriva.

## Compatibilidad implementada y límites

| Familia | Ruta y condiciones |
| --- | --- |
| DualShock 3 / Sixaxis | SDL3 HIDAPI; depende del driver Windows instalado, como DsHidMini |
| DualShock 4, DualSense / Edge | SDL3; USB/Bluetooth según el dispositivo |
| Move ZCM1/ZCM2 | HID de MoveWindows; botones, gatillo, sensores, batería por rangos y salida LED/vibración |
| PlayStation antiguos y otros modelos | Adaptador compatible que los exponga como joystick a Windows; mapa manual si hace falta |
| Switch Pro, Joy-Con individual o par | SDL3; combinación Joy-Con habilitada |
| Wii / Wii U / GameCube | SDL3, sujeto a transporte, driver y adaptador compatible |
| GameSir y genéricos | Mapa SDL3 o editor; respaldo WinMM específico del Nova Lite Home+A |
| Backbone | Cuando el modelo y el modo ofrecen entrada de mando a Windows; no basta con su compatibilidad con un teléfono |
| XInput nativo | Se usa directamente por defecto. Puede habilitarse su traducción en Ajustes |
| 8BitDo, Logitech, Razer, HORI, Nacon, PDP, PowerA, Flydigi, Mayflash y otros | Nombres por modelo o fabricante; lectura SDL3 según driver y modo |
| Stadia, Amazon Luna, NVIDIA SHIELD, Valve/Steam y Steam Deck | Rutas HIDAPI habilitadas; disponibilidad según hardware y driver Windows |
| Switch 2 Pro / Joy-Con 2 | Ruta HIDAPI Switch 2 habilitada y catálogo de nombres; requiere prueba por revisión/transporte |
| Arcade, volantes/pedales, HOTAS, joysticks y retro | Se identifican por tipo SDL. Perfiles base y editor manual para traducir sus entradas a Xbox |
| Guitarras, baterías y alfombras de baile HID | Asignación de ejes/botones disponibles; no emulación específica de instrumentos ni force feedback completo |

**No se ha probado físicamente cada modelo, revisión y transporte.** La detección de un DualSense Bluetooth se observó en este equipo. Los tests de otros modelos utilizan informes o dispositivos sintéticos. La salida Xbox 360 no transmite audio, touchpad, gatillos adaptativos ni funciones que Xbox 360 no ofrece. Los Xbox 360 con VID 045e/PID 028e se excluyen de la traducción para evitar leer la propia salida virtual; mantienen su ruta nativa.

HidHide y Steam Input: evita ejecutar varios emuladores sobre el mismo mando. En Ajustes puedes autorizar esta app y abrir HidHide. Oculta solo el mando físico, conserva visible el Xbox virtual. No se instalan ni reemplazan drivers automáticamente.

## Datos y cierre

Perfiles, asignaciones y estado están en `%LOCALAPPDATA%\Any2XInput`. Si existe configuración de GameSirXInput, se importa sin borrar la anterior. Los perfiles se escriben de forma atómica. Al pausar o desconectar se neutraliza y retira la salida correspondiente.

**Cerrar con mandos conectados oculta la ventana y mantiene el motor funcionando**, con el nuevo icono en la bandeja. Haz clic en el icono para abrirla. Su menú muestra mandos/salidas, permite pausar y tiene **Salir**, que termina la aplicación por completo. Sin mandos conectados, cerrar termina la app, salvo que actives **Mantener en bandeja también sin mandos**. El apagado de Windows se respeta. Ejecutar otra copia muestra la ventana existente. El inicio con Windows se cambia desde Ajustes y arranca en bandeja.

## Comprobaciones

- 43 regresiones, incluidas independencia de sticks Nova, muestra física contrastada con WinMM y separación de entrada/salida en la telemetría.
- 19 comprobaciones de integración con SDL3, ViGEmBus y la API real XInput. Incluyen los sticks del Nova por separado, desconexión, pausa, combinación, seis fuentes simultáneas y exclusión de la salida virtual.
- 131 verificaciones de interfaz e idiomas: recurso TRELLIS original, cinco pantallas a 900/1000/1320 px sin recortes, cierre en bandeja, sticks visuales independientes y rendimiento del canal de entrada. En este equipo se midieron aproximadamente 60 refrescos por segundo.

Resultados y capturas en `validation`. Las pruebas sintéticas no sustituyen una prueba física con cada mando.

## Compilar

Necesitas .NET 8 SDK o posterior. Desde esta carpeta:

```powershell
dotnet publish .\source\Any2XInput.csproj -c Release -r win-x64 --self-contained true -o .\app
```

Comprobaciones reproducibles (cada argumento final es el archivo o directorio de salida):

```powershell
.\app\Any2XInput.exe --self-test C:\ruta\self-tests.json
.\app\Any2XInput.exe --integration-test C:\ruta\integration-tests.json
.\app\Any2XInput.exe --ui-test C:\ruta\ui-validation
```

Para integración, cierra otras copias para liberar plazas XInput. Las pruebas de integración solo traducen sus dispositivos sintéticos; no toman mandos físicos para crear salidas.

## Diseño y créditos

El modelo decorativo es un diseño original de mando, no una reproducción exacta del mando seleccionado. Referencia generada con imagegen integrado; geometría y materiales creados localmente con TRELLIS Studio. El modelo gira al pasar el puntero. La interfaz, botones y textos son controles adaptables reales. Detalles de procedencia en `design/PROVENANCE.json`.

Código nuevo MIT. Dependencias y licencias en `licenses`: MoveWindows, SDL3, Three.js y ViGEm.NET. El catálogo usa identificadores verificados en [usb_ids.h de SDL 3.4.22](https://github.com/libsdl-org/SDL/blob/release-3.4.22/src/joystick/usb_ids.h). WebView2 se distribuye conforme a los términos de su SDK. No se redistribuyen instaladores de drivers. Proyecto no oficial, sin afiliación con Sony, Nintendo, Microsoft, GameSir, Backbone ni Rockstar.
