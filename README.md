# Glass Controls

Remapeador de teclado para Roblox con interfaz de cristal. Traduce tus teclas
solo mientras la ventana del juego está en primer plano; fuera del juego el
teclado funciona normal.

## Qué hace

- 12 acciones remapeables: movimiento, acciones y cámara.<img width="1152" height="864" alt="a" src="https://github.com/user-attachments/assets/a00b7d33-82fd-456e-b5b4-afaac6824bcc" />
<img width="1152" height="864" alt="Gemini_Generated_Image_k8okcwk8okcwk8ok" src="https://github.com/user-attachments/assets/6f11b44a-bdeb-4334-b075-19c6ec5fc428" />
<img width="1152" height="864" alt="Gemini_Generated_Image_co4e3wco4e3wco4e" src="https://github.com/user-attachments/assets/bd84cb64-4fce-46e1-93b6-0e6e006e611b" />



- Hasta 12 perfiles independientes, con nombre, duplicado y borrado.
- 12 idiomas (ES, EN, PT, FR, DE, IT, RU, JA, KO, ZH, TR, AR). Se elige en el
  primer arranque y se cambia desde el chip del encabezado.
- `F9` activa o pausa el remapeo. `F9` está reservada y no se puede asignar.
- Sin macros: cada pulsación física produce exactamente una pulsación del juego.
- El remapeo se aplica únicamente con Roblox en primer plano.

## Requisitos

- Windows 10 u 11, 64 bits.
- .NET Framework 4.x (viene incluido en Windows).
- Roblox Player. Se recomienda modo ventana o ventana sin bordes.

No requiere permisos de administrador. No modifica archivos de Roblox, no
inyecta DLLs y no instala controladores.

## Uso

1. Ejecuta `GlassControls.exe`.
2. Elige el idioma en la pantalla inicial.
3. Selecciona un perfil de la lista izquierda o pulsa **Nuevo perfil**.
4. Pulsa la tecla que quieres cambiar en una fila (por ejemplo, **Adelante**).
5. Pulsa la tecla nueva. La fila queda marcada como **Personalizada**.
6. Entra a Roblox. El estado pasa a **Remapeo en vivo** cuando el juego tiene el
   foco.
7. `F9` pausa o reanuda el remapeo en cualquier momento.

Los cambios se guardan solos. Al cerrar y abrir la app se conserva el perfil
activo, las teclas y el idioma.

## Cómo funciona

La app instala un hook de teclado de bajo nivel (`WH_KEYBOARD_LL`). Cuando una
tecla física coincide con una acción del perfil activo **y** Roblox es la
ventana en primer plano, la tecla se intercepta y se envía al juego la tecla
correspondiente mediante `SendInput` con el scan code de hardware, igual que una
pulsación real. Si Roblox no tiene el foco, la tecla pasa sin tocar.

La comprobación de foco usa el PID de la ventana en primer plano contra una
caché de procesos de Roblox que se actualiza cada dos segundos desde el hilo de
la interfaz. El callback del hook no enumera procesos ni escribe en disco, así
que nunca se queda sin tiempo y Windows no lo desactiva.

## Datos guardados

- Perfiles: `%APPDATA%\GlassControls\profiles.dat`
- Idioma: `%APPDATA%\GlassControls\settings.dat`

Borrar esos archivos restaura los perfiles de fábrica (Clásico, Zurdo, Flechas)
y vuelve a pedir el idioma.

## Compilar desde el código

El proyecto usa C# 5 para compilar con el `csc` incluido en Windows. Desde la
carpeta del proyecto:

```
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe ^
  /out:GlassControls.exe /codepage:65001 /win32icon:src\app.ico ^
  /win32manifest:src\app.manifest /optimize+ ^
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
  /resource:src\FredokaOne-Regular.ttf,FredokaOne src\*.cs
```

## Problemas frecuentes

- **Windows SmartScreen avisa al abrir el exe.** Es normal en un ejecutable sin
  firma digital: *Más información → Ejecutar de todas formas*.
- **El estado dice "Roblox en segundo plano".** El juego está abierto pero otra
  ventana tiene el foco. Vuelve a Roblox y el remapeo se activa solo.
- **Una tecla no responde en el juego.** Usa ventana sin bordes en lugar de
  pantalla completa exclusiva. Algunos overlays con su propio hook de teclado
  pueden competir por las teclas; ciérralos si el problema continúa.
- **Quiero volver a los valores de fábrica.** Elimina
  `%APPDATA%\GlassControls\profiles.dat` con la app cerrada.
