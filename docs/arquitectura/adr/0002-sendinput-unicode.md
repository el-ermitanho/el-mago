# 0002. Escribir con SendInput Unicode desde un programa de bandeja en C# 5

- **Estado:** Aceptada
- **Fecha:** 2026-11-06

## Contexto
Lo escrito debe aparecer en cualquier ventana, con tildes, ñ y emojis, sin depender del idioma del teclado. El usuario no quiere instalar nada en el PC.

## Decisión
Un programa WinForms en C# 5 se compila con el `csc.exe` de .NET Framework 4 que trae Windows y escribe con `SendInput` usando `KEYEVENTF_UNICODE` en la ventana activa.

## Alternativas consideradas
- **Pegar con el portapapeles (Ctrl+V):** pisa lo que el usuario tenía copiado y no sirve en todas las ventanas.
- **Códigos de tecla virtuales:** dependen del idioma del teclado y no escriben emojis.
- **.NET moderno o Python:** hay que instalarlos.

## Consecuencias
- Positivas: funciona en casi cualquier programa; nada que instalar.
- Negativas: Windows no deja escribir en ventanas de administrador (UIPI) ni en la pantalla de bloqueo; quien controle la conexión controla el teclado del usuario.
