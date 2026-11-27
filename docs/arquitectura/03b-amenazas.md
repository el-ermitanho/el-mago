# 3b. Modelo de amenazas

Método **STRIDE** sobre las fronteras de confianza, actualizado con una auditoría de seguridad (26 nov 2026, perfil `quick` de la skill *security-audit* de Cloudflare, con pruebas en local sin red externa y verificación independiente).

## Fronteras de confianza
```mermaid
flowchart LR
    O["Otros equipos de la red<br/>(no confiables)"] -. "pueden ver, suplantar o reenviar" .- RED(("Wi-Fi de la casa"))
    C["Celular emparejado"] --> RED --> P["El Mago en el PC"] --> V["Ventana activa<br/>(sesión del usuario)"]
```
La frontera importante es **la red Wi-Fi**: cualquier equipo conectado a ella (visitas con la clave, aparatos de la casa) está del lado no confiable. Escribir en el PC equivale a poder ejecutar programas como el usuario de Windows.

## Amenazas

| # | STRIDE | Amenaza | Estado |
|---|---|---|---|
| T1 | Spoofing / Elevation | Un equipo de la red se hace pasar por el celular y escribe en el PC. | **Abierta (alta).** La autenticación es solo al inicio y no queda atada a la conexión; los mensajes siguientes no se firman. |
| T2 | Information disclosure | Quien observa el emparejamiento obtiene la llave del celular o el PIN. | **Abierta (alta).** Hoy la llave se entrega sin cifrar y el PIN se puede deducir del intercambio. |
| T3 | Spoofing / Disclosure | Un equipo se hace pasar por el PC y recibe lo que el usuario escribe. | **Abierta (media).** El celular no comprueba que habla con su PC. |
| T4 | Information disclosure | Alguien en la red lee lo que se escribe. | **Abierta.** El texto viaja sin cifrar (ya advertido en el README). |
| T5 | Denial of service | Un equipo impide emparejar o conectar (intentos de PIN, conexiones abiertas). | **Abierta (baja).** El freno del PIN es global y el tope de 4 conexiones cuenta las no autenticadas. |
| T6 | Tampering | Mensajes malformados tumban el programa o escriben de más. | Cubierta: topes de tamaño, lista cerrada de teclas, nombres limpiados, tipos desconocidos ignorados. |
| T7 | Information disclosure | Secretos en disco o en registros. | Cubierta: DPAPI en el PC, Android Keystore en el celular, registros sin claves ni texto. |
| T8 | Elevation | Abrir los puertos a redes públicas. | Cubierta: firewall solo en perfil Privado. |

## Plan de arreglo (una sola causa: falta un canal autenticado en ambos sentidos y cifrado)
1. **Emparejar sin mandar la llave por la red** (PAKE con el PIN o código QR con la huella del PC) y cambiar el PIN después de cada emparejamiento.
2. **Canal autenticado y cifrado** con autenticación mutua (TLS con certificado del PC fijado al emparejar, o llave de sesión derivada y cada mensaje firmado con número de secuencia).
3. **Emparejamiento solo cuando el usuario lo abre** en la ventana del PC (2 minutos), freno por IP y tope de conexiones sin autenticar por IP.

Mientras tanto: usar El Mago solo en la red de la casa con una clave de Wi-Fi que no tengan visitas, emparejar con nadie más conectado, y no escribir contraseñas con él.
