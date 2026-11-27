# 0003. Emparejar con PIN y autenticar con HMAC sobre un reto

- **Estado:** Aceptada — **a reemplazar** por una ADR nueva cuando se haga el canal seguro ([amenazas T1–T3](../03b-amenazas.md))
- **Fecha:** 2026-11-06

## Contexto
Solo el celular del usuario debe poder escribir en el PC. C# 5 y Android sin librerías limitan las opciones de criptografía.

## Decisión
El PC muestra un PIN de 6 cifras. Al emparejar, el celular responde al reto del PC con HMAC-SHA256(PIN, reto) y el PC le entrega una llave de 256 bits. En las conexiones siguientes, el celular responde HMAC(llave, reto). Las llaves se guardan con DPAPI (PC) y Android Keystore (celular). Cinco PIN fallidos bloquean un minuto.

## Alternativas consideradas
- **TLS con certificados:** más complejo de implementar sin librerías en C# 5 y Android.
- **Sin autenticación:** inaceptable.

## Consecuencias
- Positivas: secretos guardados de forma segura en cada equipo; sin dependencias.
- Negativas (encontradas en la auditoría del 26 nov 2026): la llave viaja sin cifrar al emparejar, el PIN se puede deducir del intercambio, la autenticación no protege los mensajes siguientes y el celular no verifica al PC. Por eso esta decisión debe reemplazarse.
