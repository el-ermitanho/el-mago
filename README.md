# I · El Mago — teclado y mouse del PC desde el celular

<p align="center"><img src="docs/carta.svg" alt="I · El Mago" width="180"></p>

Una burbuja ⌨ flotante en el celular Android. Al tocarla se abre una ventanita con un campo de texto:
lo que escribes ahí (con tu teclado de siempre, dictado por voz incluido) aparece en la ventana
que esté al frente en el PC con Windows, por el Wi-Fi de la casa.

```
Celular (Android)                         PC (Windows)
 burbuja ⌨ ─► teclado ─► Wi-Fi ─► El Mago (ícono junto al reloj) ─► SendInput ─► ventana activa
              ◄── "Conectado · Escribiendo en: Bloc de notas" ──┘
```

**Arquitectura:** visión, lineamientos, diagramas, amenazas, decisiones (ADR), riesgos y operación en [`docs/arquitectura/`](docs/arquitectura/README.md).

## Partes

| Carpeta | Qué es | Cómo se usa |
|---|---|---|
| `windows/` | Programa de bandeja en C# 5 (WinForms). Se compila solo con el `csc.exe` que trae Windows: no hay que instalar nada. | `Instalar.bat` (arranque con Windows + firewall) o `Probar.bat` |
| `android/` | App en Kotlin; su única librería es ZXing (leer el QR). AGP 9.4.0, Gradle 9.6.0, compileSdk 37, minSdk 26. | Abrir la carpeta en Android Studio y ejecutar en el Motorola |

## Primer uso

1. **PC:** doble clic en `windows\Instalar.bat`. Windows pide permiso de administrador para el firewall:
   pulsa **Sí**. Si tu Wi-Fi está como red **pública**, te pregunta si la marcas como privada (en casa: S).
2. Se abre la ventana de El Mago con la IP del PC. Pulsa **Emparejar celular (QR)**: aparecen un **QR** y un **código** (duran 2 minutos y sirven una vez).
3. **Celular:** abre El Mago → **Leer QR del PC** y apunta a la pantalla: no hay que escribir nada. (Sin cámara: **Buscar PC** o **Escribir IP**, y el código.)
4. Activa **Burbuja flotante** (pide «Mostrar sobre otras apps» y notificaciones).
5. La burbuja sale cuando estás conectado al PC y fuera de la app. Tócala: hay tres pestañas.
   - **Teclado:** lo que escribes aparece en el PC.
   - **Mouse:** un dedo mueve el puntero y un toque es clic; dos dedos son la rueda, y un toque con dos, clic derecho.
     También hay botones de clic: mantén uno y mueve otro dedo en el panel para arrastrar.
   - **Atajos:** los guardados (Ctrl+D, Ctrl+C…) o arma el tuyo: elige Ctrl/Alt/Shift/Win y toca la tecla. Con ★ lo guardas; mantén presionado uno guardado para quitarlo.

## Cómo funciona

- **Descubrir:** el celular pregunta `MAGO?v2` por difusión UDP (puerto 47801); el PC responde con su nombre.
- **Conexión (protocolo 2):** TCP 47800, una línea JSON por mensaje. El PC manda un reto; el celular responde con
  su propio número al azar y una firma HMAC-SHA256 de los dos; el PC devuelve su propia firma, así **los dos
  demuestran quién son** en cada conexión. Ver [arquitectura](docs/arquitectura/03-arquitectura.md#33-protocolo-versión-2).
  - **Emparejar:** solo mientras pulsas **Emparejar celular** en el PC (2 minutos), con un código de un solo uso de
    80 bits. La llave **no viaja por la red**: el PC y el celular la calculan a partir del código.
  - **Después de conectar, todo va cifrado y firmado** (AES-256 y HMAC-SHA256, con número de orden): nadie en el
    Wi-Fi puede leer lo que escribes ni meter teclas.
  - PC: llaves cifradas con DPAPI en `%APPDATA%\ElMago\config.json`. 5 códigos fallidos desde un mismo equipo = 1 minuto
    bloqueado para ese equipo; máximo 3 conexiones por equipo y 5 segundos para autenticarse.
  - Celular: llave cifrada con el Android Keystore.
- **Mensajes:** `texto`, `tecla` (enter, backspace, tab, esc, flechas, inicio, fin, supr, f1–f12),
  `combo` (ctrl/alt/shift/win + tecla), `mover`/`boton`/`rueda` (mouse), `edicion` y `ping`/`pong` (el PC contesta con la ventana activa).
- **En vivo:** cada cambio del campo se convierte en lo mínimo para el PC. Si el autocorrector cambia una
  palabra de atrás, el PC hace ← n, ⌫ m, escribe y → n (función `Protocolo.cambios`). Cuenta emojis como una tecla.
- **Escribir:** `SendInput` con `KEYEVENTF_UNICODE` (tildes, ñ y emojis sin depender del idioma del teclado).
- **Wi-Fi:** el celular usa siempre la red Wi-Fi (aunque tenga datos móviles) y avisa si no hay Wi-Fi.
  Con la pantalla apagada y el teclado cerrado no mantiene la conexión (ahorra batería).

## Límites conocidos

- El mouse y las teclas nuevas necesitan la versión nueva en el PC **y** en el celular (el PC viejo ignora esos mensajes).
- Windows reserva Ctrl+Alt+Supr y Win+L: no se pueden mandar.

- Windows no deja escribir en ventanas abiertas **como administrador** (si El Mago no lo es) ni en la pantalla de bloqueo.
- Al pasar a la versión 2 (27 nov 2026) hay que **emparejar otra vez** los celulares: las llaves viejas se borran.
- Si el router aísla los equipos (red de invitados), la búsqueda no encuentra el PC y tampoco conecta.
- En vivo supone que nadie mueve el cursor del PC mientras escribes. Si lo mueves, pulsa **Limpiar** (vacía el campo sin borrar nada en el PC).

## Pruebas

- Windows (mono): `cd windows/tests && mcs -langversion:5 -r:System.Web.Extensions.dll -r:System.Security.dll -r:System.Core.dll -out:p.exe ../src/Protocolo.cs ../src/Config.cs ../src/Qr.cs ../src/Servidor.cs ../src/Teclado.cs Pruebas.cs && mono p.exe` → 65 comprobaciones, con un servidor TCP real y teclado simulado (emparejar, código de un solo uso y con vencimiento, canal cifrado, mensajes repetidos/cambiados/en claro, freno y tope por IP, conexiones que gotean datos).
- Android (JUnit): `ProtocoloTest` (10, incluidas 3000 ediciones al azar) `CifraTest` (6, con los mismos vectores que Windows), `MouseTest` (7) e `InvitacionTest` (3: lee con ZXing el QR que dibuja Windows, `windows/tests/qr-ejemplo.txt`).
- Cruce del canal: marcos cifrados en Kotlin se abren en C# y al revés.
- Cruce: 2003 ediciones generadas por el código Kotlin y aplicadas por el traductor de C# dan el mismo texto.
