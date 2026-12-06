# 5. Operación

## Monitoreo
| Qué mirar | Dónde | Señal de problema |
|---|---|---|
| Quién está conectado | Ventana de El Mago (ícono de la bandeja) y su historial | Un celular desconocido, o «Código incorrecto desde …» sin que tú lo hayas intentado |
| Estado en el celular | Burbuja, notificación y teclado | «El PC no responde», «No se llega al PC por este Wi-Fi» |
| Registro del celular | Mantener presionado el ícono → «Enviar registro» | Rechazos o errores repetidos |

**Si ves un celular que no reconoces o intentos de código que no hiciste:** pulsa **Pausar**, usa **Olvidar** en ese celular y cambia la clave del Wi-Fi. El emparejamiento solo se abre cuando tú pulsas **Emparejar celular**.

## Runbooks
### El celular no encuentra el PC
1. Mismo Wi-Fi en los dos; no la red de invitados.
2. En el PC el Wi-Fi debe estar como red **privada** (vuelve a correr `Instalar.bat` si hace falta).
3. Usa **Leer QR del PC**, o **Escribir IP** con la IP que muestra la ventana del PC.

### «Ya no está emparejado» o «llave inválida»
El PC lo olvidó, se reinstaló o se actualizó al protocolo 2: en el PC pulsa **Emparejar celular** y escribe el código en el celular.

### «En el PC pulsa «Emparejar celular»…»
El emparejamiento está cerrado: ábrelo en la ventana del PC (dura 2 minutos) y escribe el código.

### «Ese no es tu PC»
Otro equipo contestó en la IP guardada (el router cambió las direcciones o alguien se hace pasar por el PC). Usa **Buscar PC**; si sigue, empareja de nuevo.

### «Demasiados intentos desde este equipo»
Ese equipo se equivocó de código 5 veces: espera un minuto. Si no fuiste tú, alguien en la red está probando códigos: ver arriba.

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
