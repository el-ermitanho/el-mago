# 4c. Glosario

| Término | Significado |
|---|---|
| **Burbuja** | Botón ⌨ flotante del celular (servicio en primer plano) que abre el teclado. |
| **Teclado** | Ventanita del celular con el campo de texto y atajos (Enter, ⌫, Ctrl+S…). |
| **En vivo** | Cada cambio del campo se manda al instante; si no, se manda al pulsar Enviar. |
| **Edición** | Mensaje con la diferencia del texto: ← n, ⌫ m, texto, → n. |
| **Emparejar** | Primer enlace celular–PC con el código; los dos calculan la misma llave sin enviarla. |
| **Código** | 16 letras y números (XXXX-XXXX-XXXX-XXXX) que muestra el PC al pulsar «Emparejar celular»; dura 2 minutos y sirve una vez. |
| **Llave** | Secreto de 256 bits de cada celular emparejado (DPAPI en el PC, Keystore en el celular). |
| **Reto / nonce** | Valores al azar del PC y del celular en cada conexión; los dos firman ambos con HMAC. |
| **Canal** | La sesión cifrada (AES-256) y firmada (HMAC) con número de orden que sigue a la autenticación. |
| **Pausa** | Interruptor del PC: no escribe nada de lo que llegue. |
| **Olvidar** | Quitar un celular emparejado desde la ventana del PC. |
| **Buscar PC** | Pregunta por difusión UDP `MAGO?v2` en la red. |
| **Ventana activa** | La ventana del PC que tiene el foco; recibe lo escrito. |
