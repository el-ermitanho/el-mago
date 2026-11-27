# 0005. Protocolo 2: código de un uso, llave derivada, autenticación mutua y canal cifrado

- **Estado:** Aceptada (reemplaza a [0003](0003-emparejar-con-pin-y-hmac.md))
- **Fecha:** 2026-11-27

## Contexto
La auditoría del 26 nov 2026 confirmó que, con el protocolo 1, un equipo de la misma red podía escribir en el PC (reenviando la autenticación o con la llave vista al emparejar) y leer lo que se escribe. Restricciones: C# 5 con lo que trae .NET Framework 4 y Android sin librerías; sin TLS ni PAKE disponibles de fábrica en ambos lados.

## Decisión
1. **Emparejar** solo mientras el usuario pulsa «Emparejar celular» (2 minutos), con un **código de 16 caracteres (80 bits)** de un solo uso. Los dos lados derivan la llave con HMAC del código: **la llave no viaja**.
2. **Autenticación mutua atada a la conexión:** el PC manda un reto, el celular su nonce, y ambos firman (HMAC-SHA256) la misma transcripción `etiqueta|reto|nonce|idPc|idCel`. El celular exige además el id del PC que ya conoce.
3. **Canal seguro:** llaves de sesión derivadas de `llave + reto + nonce`; cada mensaje con AES-256-CBC, luego HMAC-SHA256 sobre `dirección|número|iv|cifrado` (se revisa antes de descifrar) y número de orden estricto.
4. **Freno de 5 intentos por equipo** y **tope de 3 conexiones por equipo** (8 en total).
5. Las llaves del protocolo 1 se borran al actualizar: hay que emparejar otra vez.

## Alternativas consideradas
- **TLS con certificado fijado:** el estándar, pero en C# 5 sin librerías y en Android sin dependencias exige manejar certificados a mano; más código que el problema.
- **PAKE con el PIN de 6 cifras (SPAKE2/CPace):** permite un PIN corto, pero no hay implementación de fábrica en ninguno de los dos lados y escribirla es arriesgado. Un código de 80 bits que se escribe una vez evita necesitarla.
- **Código QR con la huella del PC:** cómodo, pero leer QR en Android sin librerías no es práctico.

## Consecuencias
- Positivas: ni observar ni ponerse en medio permite escribir en el PC ni leer lo escrito; el intruso que prueba códigos solo se bloquea a sí mismo.
- Negativas: el código es más largo de escribir (una vez por celular); hay que actualizar el PC y el celular juntos y emparejar de nuevo.
- Vigilar: si algún día se agregan librerías, TLS 1.3 con certificado fijado reemplazaría el canal propio.
