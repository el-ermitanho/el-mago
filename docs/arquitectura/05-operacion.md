# 5. Operación

## Monitoreo
| Qué mirar | Dónde | Señal de problema |
|---|---|---|
| Quién está conectado | Ventana de El Mago (ícono de la bandeja) y su historial | Un celular desconocido, o «PIN incorrecto desde …» sin que tú lo hayas intentado |
| Estado en el celular | Burbuja, notificación y teclado | «El PC no responde», «No se llega al PC por este Wi-Fi» |
| Registro del celular | Mantener presionado el ícono → «Enviar registro» | Rechazos o errores repetidos |

**Si ves un celular que no reconoces o intentos de PIN que no hiciste:** pulsa **Pausar**, usa **Olvidar** en ese celular, pulsa **Nuevo PIN** y cambia la clave del Wi-Fi.

## Runbooks
### El celular no encuentra el PC
1. Mismo Wi-Fi en los dos; no la red de invitados.
2. En el PC el Wi-Fi debe estar como red **privada** (vuelve a correr `Instalar.bat` si hace falta).
3. Usa **Escribir IP** con la IP que muestra la ventana del PC.

### «Ya no está emparejado» o «llave inválida»
El PC lo olvidó o se reinstaló: empareja de nuevo con el PIN.

### «Demasiados intentos. Espera un minuto.»
Espera un minuto. Si se repite sin que estés intentando, alguien en la red está probando PIN: ver arriba.

### No escribe en una ventana
- Ventanas abiertas como administrador o la pantalla de bloqueo: Windows no lo deja.
- ¿Está en **Pausa**?
- Si el texto sale en otro lugar, pulsa **Limpiar** en el celular.

## Respaldo y recuperación
| Qué | Dónde | Si se pierde |
|---|---|---|
| Ajustes y celulares del PC | `%APPDATA%\ElMago\config.json` | Las llaves están cifradas para tu usuario de Windows: en otro PC o usuario no sirven. Basta emparejar de nuevo. |
| Llave del celular | Preferencias de la app (Keystore) | Se borra al desinstalar: emparejar de nuevo. |

No hace falta respaldo: todo se recupera emparejando otra vez.
