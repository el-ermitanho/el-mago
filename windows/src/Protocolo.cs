// I · El Mago — protocolo y reglas puras (sin Windows Forms ni red), para poder probarlas.
// C# 5 (.NET Framework 4): sin interpolación de cadenas ni operador ?.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace ElMago
{
    /// <summary>Constantes compartidas con la app Android (MagoProtocolo.kt).</summary>
    public static class Protocolo
    {
        public const int Version = 2;
        public const int PuertoTcp = 47800;
        public const int PuertoDescubrir = 47801;
        public const string Pregunta = "MAGO?v2";
        public const int MaxLinea = 96 * 1024;     // un mensaje no puede pasar de 96 KB (cifrado y en base64)
        public const int MaxTexto = 8000;           // caracteres por mensaje de texto
        public const int MaxRepetir = 200;          // teclas repetidas por mensaje
        public const int MaxMover = 2000;           // píxeles de mouse por mensaje
        public const int MaxRueda = 1200;           // 120 = un paso de la rueda

        static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = MaxLinea };

        public static string ACadena(Dictionary<string, object> m) { return Json.Serialize(m); }

        /// <summary>Lee una línea JSON; devuelve null si no es un objeto válido.</summary>
        public static Dictionary<string, object> Leer(string linea)
        {
            if (string.IsNullOrEmpty(linea) || linea.Length > MaxLinea) return null;
            try { return Json.DeserializeObject(linea) as Dictionary<string, object>; }
            catch { return null; }
        }

        public static string Texto(Dictionary<string, object> m, string clave)
        {
            object v;
            if (m == null || !m.TryGetValue(clave, out v) || v == null) return null;
            return Convert.ToString(v, CultureInfo.InvariantCulture);
        }

        public static int Entero(Dictionary<string, object> m, string clave, int def, int min, int max)
        {
            object v;
            if (m == null || !m.TryGetValue(clave, out v) || v == null) return def;
            int n;
            try { n = Convert.ToInt32(v, CultureInfo.InvariantCulture); } catch { return def; }
            if (n < min) n = min;
            if (n > max) n = max;
            return n;
        }

        public static Dictionary<string, object> Msg(string tipo)
        {
            var d = new Dictionary<string, object>();
            d["t"] = tipo;
            return d;
        }

        // ---------- Seguridad ----------

        public static string Aleatorio(int bytes)
        {
            var b = new byte[bytes];
            using (var r = RandomNumberGenerator.Create()) r.GetBytes(b);
            return Hex(b);
        }

        /// <summary>HMAC-SHA256(clave, reto) en hexadecimal minúsculo. Igual en Android.</summary>
        public static string Firma(string clave, string reto)
        {
            using (var h = new HMACSHA256(Encoding.UTF8.GetBytes(clave)))
                return Hex(h.ComputeHash(Encoding.UTF8.GetBytes(reto)));
        }

        public static bool IgualesSeguro(string a, string b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            int dif = 0;
            for (int i = 0; i < a.Length; i++) dif |= a[i] ^ b[i];
            return dif == 0;
        }

        public static string Hex(byte[] b)
        {
            var sb = new StringBuilder(b.Length * 2);
            foreach (var x in b) sb.Append(x.ToString("x2", CultureInfo.InvariantCulture));
            return sb.ToString();
        }

        /// <summary>Limpia nombres que vienen del celular (para mostrarlos sin sorpresas).</summary>
        public static string NombreSeguro(string s, string def)
        {
            if (string.IsNullOrEmpty(s)) return def;
            var sb = new StringBuilder();
            foreach (char c in s)
            {
                if (sb.Length >= 40) break;
                if (!char.IsControl(c)) sb.Append(c);
            }
            var r = sb.ToString().Trim();
            return r.Length == 0 ? def : r;
        }
    }

    /// <summary>
    /// Freno a los intentos fallidos de emparejar, por dirección IP: 5 errores seguidos de una misma IP
    /// la bloquean 60 s. Un equipo que se equivoca no bloquea a los demás.
    /// </summary>
    public class FrenoPorIp
    {
        class Cuenta { public int Fallos; public DateTime Hasta = DateTime.MinValue; }
        readonly Dictionary<string, Cuenta> cuentas = new Dictionary<string, Cuenta>();
        public int MaxFallos = 5;
        public TimeSpan Bloqueo = TimeSpan.FromSeconds(60);

        public bool Bloqueado(string ip, DateTime ahora)
        {
            lock (cuentas) { Cuenta c; return cuentas.TryGetValue(ip, out c) && ahora < c.Hasta; }
        }

        public void Fallo(string ip, DateTime ahora)
        {
            lock (cuentas)
            {
                if (cuentas.Count > 1000) cuentas.Clear(); // que nadie llene la memoria con IPs inventadas
                Cuenta c;
                if (!cuentas.TryGetValue(ip, out c)) { c = new Cuenta(); cuentas[ip] = c; }
                c.Fallos++;
                if (c.Fallos >= MaxFallos) { c.Hasta = ahora + Bloqueo; c.Fallos = 0; }
            }
        }

        public void Exito(string ip) { lock (cuentas) cuentas.Remove(ip); }
    }

    /// <summary>
    /// Código para emparejar: 16 caracteres al azar (80 bits) de un alfabeto sin letras que se confundan.
    /// Se muestra como XXXX-XXXX-XXXX-XXXX, sirve una sola vez y solo mientras el usuario abre el emparejamiento.
    /// Con 80 bits nadie lo adivina ni probando sin conexión con lo que vio pasar por la red.
    /// </summary>
    public static class Codigo
    {
        public const string Alfabeto = "0123456789ABCDEFGHJKMNPQRSTVWXYZ"; // 32 símbolos, sin I L O U
        public const int Largo = 16;

        public static string Nuevo()
        {
            var b = new byte[Largo];
            using (var r = RandomNumberGenerator.Create()) r.GetBytes(b);
            var sb = new StringBuilder(Largo);
            foreach (var x in b) sb.Append(Alfabeto[x & 31]); // 256 es múltiplo de 32: sin sesgo
            return sb.ToString();
        }

        /// <summary>Lo que escribió la persona → código canónico (mayúsculas, sin guiones; O→0, I/L→1).</summary>
        public static string Normalizar(string s)
        {
            var sb = new StringBuilder();
            foreach (char c0 in (s ?? "").ToUpperInvariant())
            {
                char c = c0 == 'O' ? '0' : (c0 == 'I' || c0 == 'L') ? '1' : c0;
                if (Alfabeto.IndexOf(c) >= 0) sb.Append(c);
            }
            return sb.ToString();
        }

        public static string Mostrar(string c)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < c.Length; i++) { if (i > 0 && i % 4 == 0) sb.Append('-'); sb.Append(c[i]); }
            return sb.ToString();
        }
    }

    /// <summary>
    /// Pruebas de identidad del protocolo v2. Ambas partes firman la misma «transcripción»
    /// (etiqueta|reto del PC|nonce del celular|id del PC|id del celular), así una firma no sirve en otra conexión.
    /// La llave del celular nunca viaja: los dos la derivan del código de emparejamiento.
    /// </summary>
    public static class Cifra
    {
        public static byte[] Hmac(byte[] clave, string mensaje)
        {
            using (var h = new HMACSHA256(clave)) return h.ComputeHash(Encoding.UTF8.GetBytes(mensaje));
        }

        public static string Transcripcion(string etiqueta, string retoPc, string nonceCel, string idPc, string idCel)
        {
            return etiqueta + "|" + retoPc + "|" + nonceCel + "|" + idPc + "|" + idCel;
        }

        /// <summary>Firma en hexadecimal con una clave de texto (código o llave).</summary>
        public static string Firmar(string clave, string etiqueta, string retoPc, string nonceCel, string idPc, string idCel)
        {
            return Protocolo.Firma(clave, Transcripcion(etiqueta, retoPc, nonceCel, idPc, idCel));
        }

        /// <summary>Llave del celular, derivada del código al emparejar (64 hex).</summary>
        public static string LlaveDesdeCodigo(string codigo, string retoPc, string nonceCel, string idPc, string idCel)
        {
            return Firmar(codigo, "llave", retoPc, nonceCel, idPc, idCel);
        }
    }

    /// <summary>
    /// Canal cifrado y firmado de una sesión (protocolo v2). Cada mensaje va como
    /// {"t":"s","q":n,"iv":hex,"c":base64,"m":hex}: AES-256-CBC y luego HMAC-SHA256 sobre dirección, número,
    /// iv y cifrado. El número sube de uno en uno: un mensaje repetido, cambiado o de otra conexión se rechaza.
    /// </summary>
    public class Canal
    {
        readonly byte[] cifrar, firmar;
        readonly string dirSalida, dirEntrada;
        long qSalida, qEntrada;

        public Canal(string llave, string retoPc, string nonceCel, bool soyPc)
        {
            byte[] sesion = Cifra.Hmac(Encoding.UTF8.GetBytes(llave), "sesion|" + retoPc + "|" + nonceCel);
            cifrar = Cifra.Hmac(sesion, "cifrar");
            firmar = Cifra.Hmac(sesion, "firmar");
            dirSalida = soyPc ? "pc>cel" : "cel>pc";
            dirEntrada = soyPc ? "cel>pc" : "pc>cel";
        }

        string Mac(string dir, long q, string iv, string c)
        {
            return Protocolo.Hex(Cifra.Hmac(firmar, dir + "|" + q.ToString(CultureInfo.InvariantCulture) + "|" + iv + "|" + c));
        }

        public string Cerrar(string plano)
        {
            var iv = new byte[16];
            using (var r = RandomNumberGenerator.Create()) r.GetBytes(iv);
            byte[] datos = Encoding.UTF8.GetBytes(plano);
            byte[] cifrado;
            using (var aes = new AesManaged { Key = cifrar, IV = iv, Mode = CipherMode.CBC, Padding = PaddingMode.PKCS7 })
            using (var t = aes.CreateEncryptor()) cifrado = t.TransformFinalBlock(datos, 0, datos.Length);
            long q;
            lock (this) q = ++qSalida;
            string ivHex = Protocolo.Hex(iv), c = Convert.ToBase64String(cifrado);
            var m = Protocolo.Msg("s");
            m["q"] = q; m["iv"] = ivHex; m["c"] = c; m["m"] = Mac(dirSalida, q, ivHex, c);
            return Protocolo.ACadena(m);
        }

        /// <summary>Devuelve el mensaje en claro, o lanza CanalRoto si el marco no es auténtico o llega fuera de orden.</summary>
        public string Abrir(Dictionary<string, object> marco)
        {
            if (Protocolo.Texto(marco, "t") != "s") throw new CanalRoto("Mensaje sin cifrar en una sesión cifrada");
            string ivHex = Protocolo.Texto(marco, "iv") ?? "", c = Protocolo.Texto(marco, "c") ?? "", mac = Protocolo.Texto(marco, "m") ?? "";
            long q;
            try { q = Convert.ToInt64(marco["q"], CultureInfo.InvariantCulture); } catch { throw new CanalRoto("Número inválido"); }
            if (!Protocolo.IgualesSeguro(Mac(dirEntrada, q, ivHex, c), mac)) throw new CanalRoto("Firma inválida");
            lock (this)
            {
                if (q != qEntrada + 1) throw new CanalRoto("Mensaje fuera de orden");
                qEntrada = q;
            }
            byte[] iv = DeHex(ivHex);
            byte[] datos = Convert.FromBase64String(c);
            using (var aes = new AesManaged { Key = cifrar, IV = iv, Mode = CipherMode.CBC, Padding = PaddingMode.PKCS7 })
            using (var t = aes.CreateDecryptor())
            {
                byte[] plano = t.TransformFinalBlock(datos, 0, datos.Length);
                return new UTF8Encoding(false, true).GetString(plano);
            }
        }

        static byte[] DeHex(string h)
        {
            if (h.Length != 32) throw new CanalRoto("IV inválido");
            var b = new byte[16];
            for (int i = 0; i < 16; i++) b[i] = byte.Parse(h.Substring(2 * i, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            return b;
        }
    }

    public class CanalRoto : Exception { public CanalRoto(string m) : base(m) { } }

    public enum BotonMouse { Izquierdo, Derecho, Medio }
    public enum GestoBoton { Clic, Bajar, Subir }

    /// <summary>Una acción de teclado o mouse ya validada, lista para el simulador.</summary>
    public class Accion
    {
        public enum Tipo { Texto, Tecla, Combo, Mover, Boton, Rueda }
        public Tipo Clase;
        public string Texto;          // para Texto
        public ushort Vk;             // para Tecla
        public int Repetir = 1;
        public List<ushort> Mods = new List<ushort>(); // para Combo
        public int Dx, Dy;            // para Mover; Rueda usa Dy (positivo = hacia arriba)
        public BotonMouse Boton;      // para Boton
        public GestoBoton Gesto;
        public override string ToString()
        {
            if (Clase == Tipo.Mover) return "Mover(" + Dx + "," + Dy + ")";
            if (Clase == Tipo.Boton) return "Boton(" + Boton + "," + Gesto + ")";
            if (Clase == Tipo.Rueda) return "Rueda(" + Dy + ")";
            if (Clase == Tipo.Texto) return "Texto(" + Texto.Length + ")";
            if (Clase == Tipo.Tecla) return "Tecla(" + Vk + "x" + Repetir + ")";
            return "Combo(" + string.Join("+", Mods) + "+" + Vk + ")";
        }
    }

    /// <summary>Traduce los mensajes del celular a acciones de teclado.</summary>
    public static class Traductor
    {
        public const ushort VK_BACK = 0x08, VK_TAB = 0x09, VK_RETURN = 0x0D, VK_SHIFT = 0x10, VK_CONTROL = 0x11,
            VK_MENU = 0x12, VK_ESCAPE = 0x1B, VK_SPACE = 0x20, VK_PRIOR = 0x21, VK_NEXT = 0x22, VK_END = 0x23,
            VK_HOME = 0x24, VK_LEFT = 0x25, VK_UP = 0x26, VK_RIGHT = 0x27, VK_DOWN = 0x28, VK_DELETE = 0x2E,
            VK_LWIN = 0x5B, VK_F1 = 0x70, VK_SNAPSHOT = 0x2C, VK_INSERT = 0x2D, VK_VOLUME_MUTE = 0xAD, VK_VOLUME_DOWN = 0xAE,
            VK_VOLUME_UP = 0xAF, VK_MEDIA_PLAY_PAUSE = 0xB3, VK_OEM_PLUS = 0xBB, VK_OEM_MINUS = 0xBD;

        static readonly Dictionary<string, ushort> Teclas = Crear();

        static Dictionary<string, ushort> Crear()
        {
            var d = new Dictionary<string, ushort>(StringComparer.OrdinalIgnoreCase);
            d["enter"] = VK_RETURN; d["backspace"] = VK_BACK; d["tab"] = VK_TAB; d["esc"] = VK_ESCAPE;
            d["delete"] = VK_DELETE; d["space"] = VK_SPACE; d["up"] = VK_UP; d["down"] = VK_DOWN;
            d["left"] = VK_LEFT; d["right"] = VK_RIGHT; d["home"] = VK_HOME; d["end"] = VK_END;
            d["pgup"] = VK_PRIOR; d["pgdn"] = VK_NEXT; d["win"] = VK_LWIN;
            d["insert"] = VK_INSERT; d["printscreen"] = VK_SNAPSHOT; d["plus"] = VK_OEM_PLUS; d["minus"] = VK_OEM_MINUS;
            d["mute"] = VK_VOLUME_MUTE; d["voldown"] = VK_VOLUME_DOWN; d["volup"] = VK_VOLUME_UP; d["playpause"] = VK_MEDIA_PLAY_PAUSE;
            for (int i = 1; i <= 12; i++) d["f" + i] = (ushort)(VK_F1 + i - 1);
            for (char c = 'a'; c <= 'z'; c++) d[c.ToString()] = (ushort)char.ToUpperInvariant(c);
            for (char c = '0'; c <= '9'; c++) d[c.ToString()] = (ushort)c;
            return d;
        }

        public static ushort? Tecla(string nombre)
        {
            ushort vk;
            if (nombre != null && Teclas.TryGetValue(nombre.Trim(), out vk)) return vk;
            return null;
        }

        static ushort? Modificador(string m)
        {
            switch ((m ?? "").Trim().ToLowerInvariant())
            {
                case "ctrl": return VK_CONTROL;
                case "alt": return VK_MENU;
                case "shift": return VK_SHIFT;
                case "win": return VK_LWIN;
                default: return null;
            }
        }

        static BotonMouse Boton(string b)
        {
            switch (b)
            {
                case "izq": return BotonMouse.Izquierdo;
                case "der": return BotonMouse.Derecho;
                case "medio": return BotonMouse.Medio;
                default: throw new ArgumentException("Botón desconocido");
            }
        }

        static GestoBoton Gesto(string a)
        {
            switch (a)
            {
                case "clic": return GestoBoton.Clic;
                case "bajar": return GestoBoton.Bajar;
                case "subir": return GestoBoton.Subir;
                default: throw new ArgumentException("Gesto desconocido");
            }
        }

        /// <summary>
        /// Convierte un mensaje en acciones. Devuelve null si el tipo no es de teclado ni de mouse.
        /// Lanza ArgumentException si los datos son inválidos.
        /// </summary>
        public static List<Accion> Acciones(Dictionary<string, object> m)
        {
            string t = Protocolo.Texto(m, "t");
            var lista = new List<Accion>();
            switch (t)
            {
                case "texto":
                {
                    string s = Protocolo.Texto(m, "s") ?? "";
                    if (s.Length > Protocolo.MaxTexto) throw new ArgumentException("Texto muy largo");
                    if (s.Length > 0) lista.Add(new Accion { Clase = Accion.Tipo.Texto, Texto = s });
                    return lista;
                }
                case "tecla":
                {
                    var vk = Tecla(Protocolo.Texto(m, "k"));
                    if (vk == null) throw new ArgumentException("Tecla desconocida");
                    lista.Add(new Accion { Clase = Accion.Tipo.Tecla, Vk = vk.Value, Repetir = Protocolo.Entero(m, "n", 1, 1, Protocolo.MaxRepetir) });
                    return lista;
                }
                case "combo":
                {
                    string k = Protocolo.Texto(m, "k") ?? "";
                    var partes = k.Split('+');
                    if (partes.Length < 2 || partes.Length > 5) throw new ArgumentException("Combinación inválida");
                    var a = new Accion { Clase = Accion.Tipo.Combo };
                    for (int i = 0; i < partes.Length - 1; i++)
                    {
                        var mod = Modificador(partes[i]);
                        if (mod == null) throw new ArgumentException("Modificador inválido");
                        if (!a.Mods.Contains(mod.Value)) a.Mods.Add(mod.Value);
                    }
                    var tecla = Tecla(partes[partes.Length - 1]);
                    if (tecla == null) throw new ArgumentException("Tecla desconocida");
                    a.Vk = tecla.Value;
                    lista.Add(a);
                    return lista;
                }
                case "edicion":
                {
                    // Cambio dentro de lo escrito: el celular calcula la diferencia y aquí se aplica
                    // como ← izq, ⌫ borrar, texto nuevo y → der (el cursor vuelve al final).
                    int izq = Protocolo.Entero(m, "izq", 0, 0, Protocolo.MaxTexto);
                    int borrar = Protocolo.Entero(m, "borrar", 0, 0, Protocolo.MaxTexto);
                    string s = Protocolo.Texto(m, "s") ?? "";
                    if (s.Length > Protocolo.MaxTexto) throw new ArgumentException("Texto muy largo");
                    if (izq > 0) lista.Add(new Accion { Clase = Accion.Tipo.Tecla, Vk = VK_LEFT, Repetir = izq });
                    if (borrar > 0) lista.Add(new Accion { Clase = Accion.Tipo.Tecla, Vk = VK_BACK, Repetir = borrar });
                    if (s.Length > 0) lista.Add(new Accion { Clase = Accion.Tipo.Texto, Texto = s });
                    if (izq > 0) lista.Add(new Accion { Clase = Accion.Tipo.Tecla, Vk = VK_RIGHT, Repetir = izq });
                    return lista;
                }
                case "mover":
                {
                    int x = Protocolo.Entero(m, "x", 0, -Protocolo.MaxMover, Protocolo.MaxMover);
                    int y = Protocolo.Entero(m, "y", 0, -Protocolo.MaxMover, Protocolo.MaxMover);
                    if (x != 0 || y != 0) lista.Add(new Accion { Clase = Accion.Tipo.Mover, Dx = x, Dy = y });
                    return lista;
                }
                case "boton":
                    lista.Add(new Accion { Clase = Accion.Tipo.Boton, Boton = Boton(Protocolo.Texto(m, "b")), Gesto = Gesto(Protocolo.Texto(m, "a")) });
                    return lista;
                case "rueda":
                {
                    int y = Protocolo.Entero(m, "y", 0, -Protocolo.MaxRueda, Protocolo.MaxRueda);
                    if (y != 0) lista.Add(new Accion { Clase = Accion.Tipo.Rueda, Dy = y });
                    return lista;
                }
                default:
                    return null;
            }
        }
    }
}
