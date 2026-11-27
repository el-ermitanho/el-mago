# 0001. Celular y PC hablan directo por la red local, sin servidor

- **Estado:** Aceptada
- **Fecha:** 2026-11-06

## Contexto
El celular y el PC están en la misma casa. Escribir necesita poca latencia. No hay presupuesto ni ganas de cuentas en la nube.

## Decisión
El PC escucha en TCP 47800 (una línea JSON por mensaje) y responde a una pregunta por difusión UDP en 47801 para que el celular lo encuentre. Si el router impide la difusión, se escribe la IP a mano.

## Alternativas consideradas
- **Servidor en la nube o retransmisión:** latencia, costo y el texto saldría de la casa.
- **Bluetooth como teclado (perfil HID, Android 9+):** no se evaluó al empezar. Queda como alternativa: no pasa por la red Wi-Fi y Windows lo trata como un teclado normal.
- **USB (adb):** obliga a tener el cable conectado.

## Consecuencias
- Positivas: latencia baja, nada que pagar, funciona sin internet.
- Negativas: la red Wi-Fi pasa a ser frontera de confianza; cualquier equipo conectado puede intentar hablar con El Mago ([amenazas](../03b-amenazas.md)).
- Vigilar: redes de invitados que aíslan equipos.
