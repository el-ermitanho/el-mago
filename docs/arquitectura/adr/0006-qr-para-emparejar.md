# 0006. Emparejar leyendo un QR

- **Estado:** Aceptada
- **Fecha:** 2026-12-06

## Contexto
Escribir la IP y un código de 16 caracteres es incómodo. La [0005](0005-protocolo-2-canal-seguro.md) descartó el QR porque leerlo en Android sin librerías no es práctico; el usuario lo pidió.

## Decisión
1. El QR lleva las IP del PC, el puerto y **el mismo código de un uso** de 2 minutos. El protocolo no cambia: el celular empareja como si la persona hubiera escrito los datos.
2. **Windows** dibuja el QR con código propio (`Qr.cs`: solo versión 5-L, máscara fija), sin librerías.
3. **Android** lo lee con Camera2 y **ZXing core** (Java puro, sin dependencias, sin red).

## Alternativas consideradas
- **Lector de Google Play Services / ML Kit:** sin permiso de cámara, pero depende de Play Services y arrastra AndroidX.
- **Enlace abierto desde la cámara del sistema:** no todas las cámaras abren enlaces `elmago://`, y expondría una pantalla a otras apps.

## Consecuencias
- Positivas: emparejar sin escribir nada; el código a mano sigue sirviendo.
- Negativas: primera librería de la app y permiso de cámara (solo se usa en esa pantalla).
