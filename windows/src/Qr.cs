// I · El Mago — código QR para emparejar sin escribir la IP ni el código. Sin librerías ni WinForms.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ElMago
{
    /// <summary>Lo que va dentro del QR: dónde está el PC y el código de un solo uso. Lo lee Invitacion.kt.</summary>
    public static class Invitacion
    {
        public const int MaxIps = 3;

        public static string Texto(IEnumerable<string> ips, int puerto, string codigo)
        {
            return "elmago://par?v=" + Protocolo.Version + "&ip=" + string.Join(",", ips.Take(MaxIps)) + "&p=" + puerto + "&c=" + codigo;
        }
    }

    /// <summary>
    /// QR versión 5 nivel L (37×37, hasta 106 bytes), con la máscara 0 fija: alcanza para una
    /// invitación (94 bytes como mucho) y evita las tablas de las otras versiones.
    /// </summary>
    public static class Qr
    {
        public const int Lado = 37, MaxBytes = 106;
        const int Datos = 108, Correccion = 26;

        /// <summary>Cuadros del QR como [fila, columna]; true = oscuro.</summary>
        public static bool[,] Crear(string texto)
        {
            byte[] b = Encoding.UTF8.GetBytes(texto);
            if (b.Length > MaxBytes) throw new ArgumentException("Texto muy largo para el QR");
            var cuadros = new bool[Lado, Lado];
            var fijo = new bool[Lado, Lado];
            PonerFijos(cuadros, fijo);
            byte[] datos = Empacar(b);
            PonerDatos(cuadros, fijo, datos.Concat(ReedSolomon(datos)).ToArray());
            return cuadros;
        }

        /// <summary>Modo byte + largo + datos + relleno hasta completar los 108 bytes.</summary>
        static byte[] Empacar(byte[] b)
        {
            var r = new byte[Datos];
            r[0] = (byte)(0x40 | (b.Length >> 4));
            r[1] = (byte)(b.Length << 4);
            for (int i = 0; i < b.Length; i++) { r[i + 1] |= (byte)(b[i] >> 4); r[i + 2] = (byte)(b[i] << 4); }
            for (int i = b.Length + 2, k = 0; i < Datos; i++, k++) r[i] = (byte)(k % 2 == 0 ? 0xEC : 0x11);
            return r;
        }

        static byte Por(int x, int y) // producto en GF(256)
        {
            int z = 0;
            for (int i = 7; i >= 0; i--) { z = (z << 1) ^ ((z >> 7) * 0x11D); z ^= ((y >> i) & 1) * x; }
            return (byte)z;
        }

        static byte[] ReedSolomon(byte[] datos)
        {
            var divisor = new byte[Correccion];
            divisor[Correccion - 1] = 1;
            byte raiz = 1;
            for (int i = 0; i < Correccion; i++)
            {
                for (int j = 0; j < Correccion; j++)
                {
                    divisor[j] = Por(divisor[j], raiz);
                    if (j + 1 < Correccion) divisor[j] ^= divisor[j + 1];
                }
                raiz = Por(raiz, 2);
            }
            var resto = new byte[Correccion];
            foreach (byte d in datos)
            {
                byte f = (byte)(d ^ resto[0]);
                Array.Copy(resto, 1, resto, 0, Correccion - 1);
                resto[Correccion - 1] = 0;
                for (int i = 0; i < Correccion; i++) resto[i] ^= Por(divisor[i], f);
            }
            return resto;
        }

        static void PonerFijos(bool[,] q, bool[,] fijo)
        {
            Action<int, int, bool> poner = (x, y, v) => { q[y, x] = v; fijo[y, x] = true; };
            for (int i = 0; i < Lado; i++) { poner(6, i, i % 2 == 0); poner(i, 6, i % 2 == 0); }
            foreach (var e in new[] { new[] { 3, 3 }, new[] { Lado - 4, 3 }, new[] { 3, Lado - 4 } }) // las tres esquinas
                for (int dy = -4; dy <= 4; dy++)
                    for (int dx = -4; dx <= 4; dx++)
                    {
                        int d = Math.Max(Math.Abs(dx), Math.Abs(dy)), x = e[0] + dx, y = e[1] + dy;
                        if (x >= 0 && x < Lado && y >= 0 && y < Lado) poner(x, y, d != 2 && d != 4);
                    }
            for (int dy = -2; dy <= 2; dy++)
                for (int dx = -2; dx <= 2; dx++)
                    poner(30 + dx, 30 + dy, Math.Max(Math.Abs(dx), Math.Abs(dy)) != 1);

            // Formato: nivel L (01), máscara 0 (000).
            int resto = 8;
            for (int i = 0; i < 10; i++) resto = (resto << 1) ^ ((resto >> 9) * 0x537);
            int formato = ((8 << 10) | resto) ^ 0x5412;
            Func<int, bool> bit = i => ((formato >> i) & 1) != 0;
            for (int i = 0; i <= 5; i++) poner(8, i, bit(i));
            poner(8, 7, bit(6)); poner(8, 8, bit(7)); poner(7, 8, bit(8));
            for (int i = 9; i < 15; i++) poner(14 - i, 8, bit(i));
            for (int i = 0; i < 8; i++) poner(Lado - 1 - i, 8, bit(i));
            for (int i = 8; i < 15; i++) poner(8, Lado - 15 + i, bit(i));
            poner(8, Lado - 8, true);
        }

        /// <summary>Los datos suben y bajan en zigzag, de a dos columnas, saltando lo fijo.</summary>
        static void PonerDatos(bool[,] q, bool[,] fijo, byte[] todo)
        {
            int n = 0;
            for (int der = Lado - 1; der >= 1; der -= 2)
            {
                if (der == 6) der = 5;
                bool sube = ((der + 1) & 2) == 0;
                for (int v = 0; v < Lado; v++)
                    for (int j = 0; j < 2; j++)
                    {
                        int x = der - j, y = sube ? Lado - 1 - v : v;
                        if (fijo[y, x]) continue;
                        bool b = n < todo.Length * 8 && ((todo[n >> 3] >> (7 - (n & 7))) & 1) != 0;
                        n++;
                        q[y, x] = b ^ ((x + y) % 2 == 0);
                    }
            }
        }
    }
}
