# 2. Lineamientos

Basados en la skill **modo-ub** de los Arcanos.

## Principios
1. **Reglas puras separadas de Windows y Android.** `Protocolo.cs` (sin WinForms ni red) y `red/Protocolo.kt` contienen el protocolo, el traductor de mensajes a teclas y el cálculo de cambios; se prueban sin teclado real.
2. **Un protocolo, dos implementaciones con las mismas pruebas.** Constantes, firma y formato iguales en C# y Kotlin, con vectores compartidos (HMAC fijo) y pruebas cruzadas (2003 ediciones de Kotlin aplicadas por C#).
3. **Todo lo que llega por la red es no confiable.** Topes de tamaño, lista cerrada de teclas y modificadores, nombres limpiados (`NombreSeguro`), tipos desconocidos ignorados.
4. **Seguridad por defecto, no por configuración.** Nada escribe en el PC sin un celular emparejado; los secretos se guardan cifrados (DPAPI en Windows, Android Keystore en el celular).
5. **Sin dependencias.** Solo lo que trae el sistema (csc de .NET Framework, Android SDK). Excepción: ZXing en Android ([ADR 0006](adr/0006-qr-para-emparejar.md)).

## Estándares
| Tema | Windows | Android |
|---|---|---|
| Lenguaje | C# 5 (.NET Framework 4): sin interpolación ni `?.` | Kotlin, minSdk 26, compileSdk 37 |
| Interfaz | WinForms, ícono en la bandeja | Vistas de Android sin Compose (`Vistas.kt`) |
| Archivos | UTF-8 con BOM y CRLF en `.ps1`/`.cs` (PowerShell 5.1) | — |
| Registro | Historial de 80 líneas en la ventana | `Registro.kt` (archivo por día, sin claves ni textos largos) |
| Ajustes | `%APPDATA%\ElMago\config.json` | Preferencias + Keystore |

## Seguridad
- Toda función que cambie el protocolo de emparejamiento o de sesión necesita revisión con el [modelo de amenazas](03b-amenazas.md) y pruebas de los casos de ataque (reenvío, PC falso, observador).
- No registrar nunca códigos, llaves ni el texto escrito.
- No abrir los puertos en redes públicas.

## Pruebas
| Nivel | Qué | Herramienta |
|---|---|---|
| Unitarias Windows | Protocolo, traductor, freno, configuración, servidor TCP real con teclado simulado | `mcs` + `mono` (`windows/tests`) |
| Unitarias Android | Protocolo, cambios (3000 ediciones al azar), registro | JUnit |
| Cruce | Ediciones generadas por Kotlin y aplicadas por el traductor de C# | Ver «Pruebas» del README |
| Punta a punta | Empareja por 127.0.0.1 y escribe en una caja de texto propia | `windows/tests/PruebaCaja.ps1` (en el PC) |
| Seguridad | Casos de ataque en red local (loopback, sin red externa) | Arnés de la auditoría ([amenazas](03b-amenazas.md)) |
| Manual | Motorola + PC reales | Lista del README |

## Entrega
- Rama `main`; commits con por qué / qué / cómo se comprobó; autor `el-ermitanho`.
- Windows: `git pull` y `Instalar.bat` (recompila si cambió algún `.cs`).
- Android: `compilar-todo.bat` desde el PC.
