# Registro de decisiones de arquitectura (ADR)

Formato MADR corto. Una decisión por archivo; una ADR aceptada no se edita, se reemplaza.

| # | Decisión | Estado | Fecha |
|---|---|---|---|
| [0001](0001-red-local-sin-servidor.md) | Celular y PC hablan directo por la red local (TCP + UDP), sin servidor | Aceptada | 6 nov 2026 |
| [0002](0002-sendinput-unicode.md) | Escribir con `SendInput` Unicode desde un programa de bandeja en C# 5 compilado con el csc de Windows | Aceptada | 6 nov 2026 |
| [0003](0003-emparejar-con-pin-y-hmac.md) | Emparejar con PIN y autenticar con HMAC sobre un reto | Reemplazada por 0005 | 6 nov 2026 |
| [0004](0004-escritura-en-vivo-por-diferencias.md) | Escritura en vivo enviando solo la diferencia del texto | Aceptada | 6 nov 2026 |
| [0005](0005-protocolo-2-canal-seguro.md) | Protocolo 2: código de un uso, llave derivada, autenticación mutua y canal cifrado | Aceptada | 27 nov 2026 |
| [0006](0006-qr-para-emparejar.md) | Emparejar leyendo un QR: generador propio en Windows y ZXing en Android | Aceptada | 6 dic 2026 |

Plantilla: [plantilla.md](plantilla.md).
