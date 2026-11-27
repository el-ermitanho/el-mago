# 4b. Riesgos y deuda técnica

Actualizado: 26 nov 2026.

## Riesgos
| Riesgo | Probabilidad | Impacto | Mitigación |
|---|---|---|---|
| Un equipo de la red escribe en el PC ([T1, T2](03b-amenazas.md)) | Media | Alto: ejecutar programas como el usuario | Plan de arreglo del canal; mientras tanto, Wi-Fi sin visitas y pausa en el PC |
| Se lee lo que se escribe ([T3, T4](03b-amenazas.md)) | Media | Medio | No escribir contraseñas con El Mago hasta cifrar el canal |
| Bloquean el emparejamiento ([T5](03b-amenazas.md)) | Baja | Bajo | Reiniciar El Mago; arreglo del freno |
| El usuario mueve el cursor mientras escribe en vivo | Media | Bajo: texto en otro lugar | Botón «Limpiar» |
| Windows cambia `SendInput` o UIPI | Baja | Alto | Pruebas de punta a punta (`PruebaCaja`) en cada versión de Windows |

## Deuda técnica
| Deuda | Dónde | Qué hacer |
|---|---|---|
| Canal sin cifrar ni autenticación mutua | `Servidor.cs`, `Red.kt` | Plan de [amenazas](03b-amenazas.md); nueva ADR que reemplace la 0003 |
| Emparejamiento siempre abierto, freno global | `Servidor.cs`, `Protocolo.cs` (`FrenoPin`) | Ventana de emparejamiento de 2 min y freno por IP |
| Tope de 4 conexiones cuenta las no autenticadas | `Servidor.cs` | Tope por IP para conexiones sin autenticar |
| PIN en claro en `config.json` | `Config.cs` | Cifrarlo con DPAPI como las llaves |
| Pruebas de seguridad solo en el arnés de la auditoría | — | Pasarlas a `windows/tests/Pruebas.cs` al hacer el arreglo |
