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
        TEC["TecladoActivity<br/>campo de texto + atajos"]
        ENL["Enlace (hilo único)<br/>conexión, reintentos, ping"]
        ALM[("Almacen<br/>preferencias + llave cifrada<br/>con Android Keystore")]
    end
    subgraph PC["PC con Windows"]
        APP["App.cs<br/>ventana: PIN, celulares, pausa"]
        SRV["Servidor.cs<br/>TCP 47800 · UDP 47801"]
        TRA["Traductor (Protocolo.cs)<br/>mensaje → acciones"]
        TCL["Teclado.cs<br/>SendInput (Unicode)"]
        CFG[("config.json en %APPDATA%\\ElMago<br/>PIN, celulares, llaves con DPAPI")]
    end
    TEC --> ENL
    BUR --> ENL
    ENL --- ALM
    ENL -- "una línea JSON por mensaje" --> SRV
    SRV --> TRA --> TCL
    SRV --- CFG
    APP --- SRV
```

## 3.3 Protocolo (versión 1)

```mermaid
sequenceDiagram
    participant C as Celular
    participant P as PC (El Mago)
    C->>P: UDP difusión "MAGO?v1"
    P-->>C: {"t":"pc","nombre","id","puerto"}
    C->>P: TCP conectar a IP:47800
    P->>C: {"t":"reto","n":<16 bytes>,"pc","id"}
    alt Emparejar (primera vez)
        C->>P: {"t":"par","id","nombre","h":HMAC(PIN, reto)}
        P->>C: {"t":"ok","llave":<256 bits>}
    else Volver a conectar
        C->>P: {"t":"auth","id","nombre","h":HMAC(llave, reto)}
        P->>C: {"t":"ok"}
    end
    loop Sesión
        C->>P: texto / tecla / combo / edicion
        C->>P: ping (cada 4 s con el teclado, 20 s solo burbuja)
        P-->>C: pong {"ventana","pausado"}
    end
```

- **Mensajes:** `texto` (hasta 8000 caracteres), `tecla` (lista cerrada, hasta 200 repeticiones), `combo` (ctrl/alt/shift/win + tecla), `edicion` (← izq, ⌫ borrar, texto, → izq), `ping`/`pong`, `adios`.
- **En vivo:** el celular compara el texto antes y después (`Protocolo.cambios`) y manda solo la diferencia.
- **Límites del PC:** 4 conexiones, 64 KB por línea, 15 s para autenticarse, 45 s sin mensajes cierra.
- **Seguridad del canal:** la autenticación es solo al inicio; después los mensajes viajan **sin cifrar ni firmar**. Ver [amenazas](03b-amenazas.md).

## 3.4 Datos
| Dónde | Qué | Protección |
|---|---|---|
| PC `config.json` | PIN (6 cifras), id del PC, pausa, celulares (id, nombre, llave, última vez) | Llaves con DPAPI (usuario de Windows); PIN en claro |
| Celular (preferencias) | PC elegido (nombre, IP, puerto, id), id y nombre del celular, modo en vivo, burbuja | Sin cifrar (no son secretos) |
| Celular (llave) | Llave del PC | AES-GCM con llave del Android Keystore |
| Celular (registros) | Eventos de conexión | Sin claves ni textos (`Registro.kt`) |

## 3.5 Despliegue
| Dónde | Cómo |
|---|---|
| PC | `Instalar.bat` → `ElMago.ps1` compila con `csc.exe` a `%LOCALAPPDATA%\ElMago\ElMago.exe`; acceso directo en Inicio; `Firewall.ps1` (administrador) abre TCP 47800 y UDP 47801 solo en perfil **Privado** para ese programa |
| Celular | APK desde Android Studio o `compilar-todo.bat` (`com.davidsant7e.mago`) |
