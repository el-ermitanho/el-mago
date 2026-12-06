# 1. Visión y requisitos

## Visión
Escribir en el PC con el teclado del celular (incluido el dictado por voz): una burbuja flotante abre una ventanita, y lo que se escribe aparece en la ventana activa del PC con Windows, por el Wi-Fi de la casa.

## Alcance
| Dentro | Fuera |
|---|---|
| Texto, teclas especiales y combinaciones (Ctrl, Alt, Shift, Win) | Pantalla remota o archivos |
| Mouse: mover, clics, arrastrar y rueda | — |
| Escritura «en vivo» que sigue al autocorrector | Escribir en ventanas de administrador o en la pantalla de bloqueo (Windows no lo deja) |
| Emparejar con un QR o un código de un uso; varios celulares por PC | Uso por internet o fuera de la red de la casa |
| Buscar el PC en la red; IP a mano si el router lo impide | Redes de invitados con equipos aislados |

## Interesados
- **Usuario** (dueño del PC y del celular).
- **Otros equipos en la misma red Wi-Fi** (familia, visitas con la clave del Wi-Fi, aparatos de la casa): no deben poder escribir en el PC ni leer lo que se escribe. Ver el [modelo de amenazas](03b-amenazas.md).

## Requisitos no funcionales
| Atributo | Requisito | Cómo se cumple hoy |
|---|---|---|
| **Seguridad** | Solo un celular emparejado escribe en el PC | Protocolo 2: código de un uso, llave derivada, autenticación mutua, mensajes firmados ([ADR 0005](adr/0005-protocolo-2-canal-seguro.md)) |
| **Privacidad** | Lo escrito no lo ve nadie más | Canal cifrado con AES-256 |
| **Latencia** | Se siente como escribir en local | TCP sin Nagle, una línea JSON por cambio, cálculo mínimo de cambios |
| **Fidelidad** | Tildes, ñ y emojis sin depender del idioma del teclado | `SendInput` con `KEYEVENTF_UNICODE` |
| **Batería** | No gastar con la pantalla apagada | El celular suelta la conexión si la pantalla está apagada y el teclado cerrado |
| **Instalación** | Sin instalar nada en el PC | Se compila con el `csc.exe` de .NET Framework que trae Windows |
| **Robustez** | Mensajes malos no tumban el programa | Tope de 96 KB por línea (2 KB antes de autenticarse), 8000 caracteres por texto, 200 repeticiones, 16 conexiones (3 por equipo), 5 s para autenticarse |

## Restricciones
- Windows 10/11 con .NET Framework 4 (C# 5, sin librerías externas).
- Android 8+ (minSdk 26), sin librerías externas salvo ZXing para leer el QR ([ADR 0006](adr/0006-qr-para-emparejar.md)).
- Misma red Wi-Fi; el firewall solo abre los puertos en redes **privadas**.
