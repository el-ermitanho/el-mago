# 4b. Riesgos y deuda técnica

Actualizado: 27 nov 2026.

## Riesgos
| Riesgo | Probabilidad | Impacto | Mitigación |
|---|---|---|---|
| Un equipo de la red escribe en el PC ([T1, T2](03b-amenazas.md)) | Baja | Alto: ejecutar programas como el usuario | Protocolo 2 ([ADR 0005](adr/0005-protocolo-2-canal-seguro.md)); revisar la lista de celulares emparejados |
| Se lee lo que se escribe ([T3, T4](03b-amenazas.md)) | Baja | Medio | Canal cifrado (protocolo 2) |
| Bloquean el emparejamiento ([T5](03b-amenazas.md)) | Baja | Bajo | Freno y tope por equipo |
| El usuario mueve el cursor mientras escribe en vivo | Media | Bajo: texto en otro lugar | Botón «Limpiar» |
| Windows cambia `SendInput` o UIPI | Baja | Alto | Pruebas de punta a punta (`PruebaCaja`) en cada versión de Windows |

## Deuda técnica
| Deuda | Dónde | Qué hacer |
|---|---|---|
| Canal propio en vez de TLS | `Protocolo.cs` (`Canal`), `Seguridad.kt` | Si se agregan librerías, TLS 1.3 con certificado fijado ([ADR 0005](adr/0005-protocolo-2-canal-seguro.md)) |
| `PruebaCaja` solo corre en Windows | `windows/tests` | Correrla en el PC tras cada cambio del protocolo |
| Prueba de la app Android con el PC real | — | Manual: emparejar con el código y escribir |
