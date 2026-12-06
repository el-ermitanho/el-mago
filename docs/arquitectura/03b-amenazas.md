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
| T1 | Spoofing / Elevation | Un equipo de la red se hace pasar por el celular, o reenvía su conexión, y escribe en el PC. | **Arreglada (27 nov, protocolo 2).** Firmas atadas a cada conexión (reto + nonce) y canal cifrado y firmado con número de orden: un intermediario solo puede pasar mensajes auténticos; si mete o cambia algo, el PC corta. |
| T2 | Information disclosure | Quien observa el emparejamiento obtiene la llave del celular o el código. | **Arreglada.** La llave no viaja (se deriva del código); el código tiene 80 bits (no se adivina con lo que se ve en la red), sirve una vez y solo durante 2 minutos que abre el usuario. |
| T3 | Spoofing / Disclosure | Un equipo se hace pasar por el PC y recibe lo que el usuario escribe. | **Arreglada.** El PC debe demostrar que tiene la llave (o el código al emparejar) y el celular exige el mismo id de PC; si no, corta sin enviar nada. |
| T4 | Information disclosure | Alguien en la red lee lo que se escribe. | **Arreglada.** Todo lo que sigue a la autenticación va cifrado (AES-256). |
| T5 | Denial of service | Un equipo impide emparejar o conectar (intentos de código, conexiones abiertas goteando datos, rechazos falsos que borran el emparejamiento). | **Mitigada.** Freno y tope por equipo, plazo total de 5 s para autenticarse, se suelta la conexión sin autenticar más vieja, y el celular no borra su llave por un rechazo sin prueba. Sigue siendo posible cortar la red (eso no lo evita ningún programa). |
| T6 | Tampering | Mensajes malformados tumban el programa o escriben de más. | Cubierta: topes de tamaño, lista cerrada de teclas, nombres limpiados, tipos desconocidos ignorados. |
| T10 | Spoofing | Una llave del protocolo 1 (que pudo verse en la red) sirve para hacerse pasar por el PC ante el celular. | **Arreglada.** El PC borra las llaves viejas al actualizarse y el celular también (guarda la nueva con otro nombre). |
| T7 | Information disclosure | Secretos en disco o en registros. | Cubierta: DPAPI en el PC, Android Keystore en el celular, registros sin claves ni texto; el código solo vive en memoria. |
| T8 | Elevation | Abrir los puertos a redes públicas. | Cubierta: firewall solo en perfil Privado. |
| T9 | Spoofing | Alguien mira el código (o el QR, que lo contiene) en la pantalla del PC y empareja su equipo en esos 2 minutos. | Aceptada: el código se ve solo al pulsar el botón; el celular emparejado aparece en la lista y se puede **Olvidar**. |
| T11 | Spoofing | Un QR ajeno empareja el celular con otro PC. | Aceptada: la persona tiene que apuntarle; solo se aceptan invitaciones de El Mago con IP válida, y al terminar se muestra el nombre del PC. No da acceso al PC del usuario. |

## Comprobación
Los ataques de la auditoría del 26 nov se repitieron contra el protocolo 2 (servidor real, sin red externa): el observador del emparejamiento no ve la llave, el código ni el texto y no puede entrar; el intermediario no logra escribir (el PC corta) ni reutilizar mensajes de otra conexión; el celular rechaza al PC falso (con id distinto o copiado); el intruso que prueba códigos se bloquea solo a sí mismo y no impide conectar al dueño. Una verificación independiente del protocolo 2 encontró cuatro puntos más (conexiones que gotean datos para ocupar lugares, llave vieja en el celular, rechazo falso que borraba el emparejamiento y nombre de la ventana visible para un celular olvidado); se arreglaron y se comprobó que el dueño conecta aunque haya 9 conexiones goteando desde 3 equipos. Pruebas en `windows/tests/Pruebas.cs` (50) y `CifraTest.kt` (6), con vectores iguales en C# y Kotlin. Decisión: [ADR 0005](adr/0005-protocolo-2-canal-seguro.md).
