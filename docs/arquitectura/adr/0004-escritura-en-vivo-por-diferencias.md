# 0004. Escritura en vivo enviando solo la diferencia del texto

- **Estado:** Aceptada
- **Fecha:** 2026-11-06

## Contexto
El teclado del celular cambia palabras ya escritas (autocorrector, dictado). Mandar todo el texto en cada cambio sería lento y borraría y reescribiría de más en el PC.

## Decisión
El celular compara el texto antes y después (`Protocolo.cambios`) y manda `edicion`: ← n, ⌫ m, el texto nuevo y → n para volver al final. Los emojis cuentan como una tecla. Un botón «Limpiar» vacía el campo sin borrar en el PC.

## Alternativas consideradas
- **Mandar solo al pulsar Enviar:** existe como modo, pero no se siente como un teclado.
- **Mandar el texto completo:** caro y con parpadeo.

## Consecuencias
- Positivas: se siente como escribir en local; probado con 3000 ediciones al azar y 2003 cruzadas Kotlin → C#.
- Negativas: supone que nadie mueve el cursor del PC mientras se escribe.
