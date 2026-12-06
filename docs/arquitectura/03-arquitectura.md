# 3. Arquitectura

## 3.1 Contexto

```mermaid
flowchart LR
    U(["👤 Usuario"])
    subgraph M["I · El Mago"]
        A["App Android<br/>burbuja + teclado"]
        W["Programa de Windows<br/>ícono en la bandeja"]
    end
    V["Ventana activa del PC<br/>(cualquier programa)"]
    R["Router Wi-Fi de la casa"]
    O["Otros equipos de la red<br/>(no confiables)"]

    U -- "escribe o dicta" --> A
    A -- "TCP 47800 / UDP 47801" --> R --> W
    W -- "SendInput" --> V
    O -. "misma red" .- R
```

## 3.2 Contenedores

```mermaid
flowchart TB
    subgraph CEL["Celular Android"]
        BUR["MagoService<br/>burbuja flotante (servicio en primer plano)"]
        TEC["TecladoActivity<br/>teclado + mouse + atajos"]
        ENL["Enlace (hilo único)<br/>conexión, reintentos, ping"]
        ALM[("Almacen<br/>preferencias + llave cifrada<br/>con Android Keystore")]
    end
    subgraph PC["PC con Windows"]
        APP["App.cs<br/>ventana: emparejar, celulares, pausa"]
        SRV["Servidor.cs<br/>TCP 47800 · UDP 47801"]
        TRA["Traductor (Protocolo.cs)<br/>mensaje → acciones"]
        TCL["Teclado.cs<br/>SendInput (teclado y mouse)"]
        CFG[("config.json en %APPDATA%\\ElMago<br/>celulares, llaves con DPAPI")]
    end
    TEC --> ENL
    BUR --> ENL
    ENL --- ALM
    ENL -- "JSON por línea, cifrado y firmado" --> SRV
    SRV --> TRA --> TCL
    SRV --- CFG
    APP --- SRV
```

## 3.3 Protocolo (versión 2)

```mermaid
sequenceDiagram
    participant C as Celular
    participant P as PC (El Mago)
    C->>P: UDP difusión "MAGO?v2"
    P-->>C: {"t":"pc","nombre","id","puerto"}
    C->>P: TCP conectar a IP:47800
    P->>C: {"t":"reto","v":2,"n":reto,"pc","id"}
    Note over C: Si ya conoce el PC, exige el mismo id
    alt Emparejar (el usuario pulsó «Emparejar celular»: 2 min, código de un uso)
        C->>P: {"t":"par","v":2,"id","nombre","nc":nonce,"h":HMAC(código, "par1|reto|nonce|idPc|idCel")}
        P->>C: {"t":"ok","h":HMAC(código, "par2|…")}
        Note over C,P: Los dos calculan llave = HMAC(código, "llave|…"): no viaja
    else Volver a conectar
        C->>P: {"t":"auth","v":2,"id","nombre","nc":nonce,"h":HMAC(llave, "cel|…")}
        P->>C: {"t":"ok","h":HMAC(llave, "pc|…")}
    end
    Note over C: Comprueba la firma del PC. Si falla, corta sin enviar nada
    loop Sesión cifrada (llaves de sesión = HMAC(llave, "sesion|reto|nonce"))
        C->>P: {"t":"s","q":n,"iv","c":AES-256-CBC(mensaje),"m":HMAC("cel>pc|n|iv|c")}
        P-->>C: {"t":"s",…} con pong, error o rechazo
    end
```

- **Mensajes dentro del canal:** `texto` (hasta 8000 caracteres), `tecla` (lista cerrada, hasta 200 repeticiones), `combo` (ctrl/alt/shift/win + tecla), `mover` (x, y: hasta 2000 píxeles), `boton` (izq/der/medio + clic/bajar/subir), `rueda` (hasta 10 pasos), `edicion` (← izq, ⌫ borrar, texto, → izq), `ping`/`pong`, `adios`.
- **Botón presionado:** si el celular se desconecta o el PC se pausa con un botón del mouse abajo, el PC lo suelta.
- **QR:** `elmago://par?v=2&ip=IP[,IP…]&p=puerto&c=código` (hasta 3 IP). El celular prueba cada IP y empareja con el mismo mensaje `par`.
- **Canal:** cifrar y luego firmar; la firma se revisa antes de descifrar; el número `q` sube de uno en uno por dirección (un mensaje repetido, cambiado, reflejado o de otra conexión corta la sesión). Las llaves de sesión cambian en cada conexión.
- **En vivo:** el celular compara el texto antes y después (`Protocolo.cambios`) y manda solo la diferencia.
- **Límites del PC:** 16 conexiones en total y 3 por equipo; como mucho 6 sin autenticar (al llegar otra se cierra la más vieja); **5 s en total** para autenticarse y 2 KB por línea antes de hacerlo (96 KB después); 45 s sin mensajes cierra; 5 códigos fallidos desde un equipo lo bloquean 60 s (solo a ese equipo).
- **Celular:** guarda la llave del protocolo 2 aparte y borra la del 1; un rechazo que llega antes de que el PC demuestre quién es no borra el emparejamiento, y su texto nunca se muestra tal cual.
- **Versión 1:** el PC la rechaza con `version` y borra las llaves viejas al actualizarse.
- Implementado igual en `windows/src/Protocolo.cs` (`Codigo`, `Cifra`, `Canal`) y `red/Seguridad.kt`, con los mismos vectores de prueba.

## 3.4 Datos
| Dónde | Qué | Protección |
|---|---|---|
| PC `config.json` | Id del PC, versión del protocolo, pausa, celulares (id, nombre, llave, última vez) | Llaves con DPAPI (usuario de Windows). El código para emparejar solo vive en memoria 2 minutos |
| Celular (preferencias) | PC elegido (nombre, IP, puerto, id), id y nombre del celular, modo en vivo, burbuja | Sin cifrar (no son secretos) |
| Celular (llave) | Llave del PC | AES-GCM con llave del Android Keystore |
| Celular (registros) | Eventos de conexión | Sin claves ni textos (`Registro.kt`) |

## 3.5 Despliegue
| Dónde | Cómo |
|---|---|
| PC | `Instalar.bat` → `ElMago.ps1` compila con `csc.exe` a `%LOCALAPPDATA%\ElMago\ElMago.exe`; acceso directo en Inicio; `Firewall.ps1` (administrador) abre TCP 47800 y UDP 47801 solo en perfil **Privado** para ese programa |
| Celular | APK desde Android Studio o `compilar-todo.bat` (`com.davidsant7e.mago`) |
