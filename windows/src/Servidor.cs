// I · El Mago — escucha al celular en la red Wi-Fi de la casa (protocolo 2).
//   TCP 47800: una línea JSON por mensaje (UTF-8). Después de autenticarse, todo va cifrado y firmado (Canal).
//   UDP 47801: el celular pregunta "MAGO?v2" por difusión y el PC responde con su nombre.
// Seguridad (auditoría del 26 nov 2026, docs/arquitectura/03b-amenazas.md):
//   - Emparejar solo mientras el usuario lo abre en la ventana (2 min), con un código de un solo uso de 80 bits.
//   - La llave no viaja: el PC y el celular la derivan del código.
//   - Autenticación en los dos sentidos atada a esta conexión (reto del PC + nonce del celular).
//   - Freno por IP y tope de conexiones por IP.
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace ElMago
{
    public class Servidor
    {
        public const int MaxConexiones = 16;
        public const int MaxPorIp = 3;
        /// <summary>Conexiones todavía sin autenticar; al llenarse se cierra la más vieja.</summary>
        public const int MaxSinAutenticar = 6;
        /// <summary>Tiempo total para autenticarse (no por byte: nadie puede retener un lugar goteando datos).</summary>
        public static readonly TimeSpan PlazoAutenticar = TimeSpan.FromSeconds(5);
        public const int MaxLineaSinAutenticar = 2048;
        public static readonly TimeSpan DuracionEmparejar = TimeSpan.FromMinutes(2);

        readonly Config cfg;
        readonly FrenoPorIp freno = new FrenoPorIp();
        readonly object teclado = new object();
        TcpListener tcp;
        UdpClient udp;
        volatile bool activo;
        readonly List<TcpClient> clientes = new List<TcpClient>();
        readonly Dictionary<string, int> porIp = new Dictionary<string, int>();
        readonly LinkedList<TcpClient> sinAutenticar = new LinkedList<TcpClient>(); // la más vieja primero

        // Emparejamiento: abierto solo cuando el usuario lo pide.
        readonly object par = new object();
        string codigo;
        DateTime codigoHasta = DateTime.MinValue;

        /// <summary>Quién está conectado ahora (para la ventana y el ícono).</summary>
        public event Action<string> Registro;
        public event Action CambioConexiones;
        /// <summary>Se abrió, se usó o venció el código para emparejar.</summary>
        public event Action CambioEmparejar;

        /// <summary>Ejecuta una acción de teclado. En pruebas se reemplaza para no tocar el teclado real.</summary>
        public Action<Accion> Escribir = Teclado.Ejecutar;
        public Func<string> Ventana = Teclado.VentanaActiva;
        /// <summary>Hora actual (en pruebas se adelanta para ver vencer el código).</summary>
        public Func<DateTime> Ahora = () => DateTime.Now;

        public readonly List<string> Conectados = new List<string>();

        public Servidor(Config c) { cfg = c; }

        /// <summary>Últimas líneas del registro (la ventana las muestra aunque se abra después).</summary>
        public readonly List<string> Historial = new List<string>();

        void Log(string s)
        {
            string linea = DateTime.Now.ToString("HH:mm:ss") + "  " + s;
            lock (Historial) { Historial.Add(linea); if (Historial.Count > 80) Historial.RemoveAt(0); }
            var r = Registro; if (r != null) r(linea);
        }

        // ---------- Emparejar ----------

        /// <summary>Abre el emparejamiento por 2 minutos con un código nuevo. Devuelve el código.</summary>
        public string AbrirEmparejar()
        {
            string c;
            lock (par) { codigo = c = Codigo.Nuevo(); codigoHasta = Ahora() + DuracionEmparejar; }
            Log("Emparejar abierto por 2 minutos.");
            AvisarPar();
            return c;
        }

        public void CerrarEmparejar()
        {
            bool estaba;
            lock (par) { estaba = codigo != null; codigo = null; codigoHasta = DateTime.MinValue; }
            if (estaba) AvisarPar();
        }

        /// <summary>Código vigente o null; también cierra el emparejamiento si ya venció.</summary>
        public string CodigoVigente()
        {
            bool vencio = false; string c;
            lock (par)
            {
                if (codigo != null && Ahora() >= codigoHasta) { codigo = null; vencio = true; }
                c = codigo;
            }
            if (vencio) { Log("Se cerró el emparejamiento (pasaron 2 minutos)."); AvisarPar(); }
            return c;
        }

        public TimeSpan TiempoParaEmparejar()
        {
            lock (par) { var t = codigoHasta - Ahora(); return codigo == null || t < TimeSpan.Zero ? TimeSpan.Zero : t; }
        }

        void AvisarPar() { var a = CambioEmparejar; if (a != null) a(); }

        // ---------- Red ----------

        public void Iniciar(int puertoTcp, int puertoUdp)
        {
            activo = true;
            tcp = new TcpListener(IPAddress.Any, puertoTcp);
            tcp.Start();
            new Thread(Aceptar) { IsBackground = true, Name = "Mago-TCP" }.Start();
            try
            {
                udp = new UdpClient();
                udp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                udp.Client.Bind(new IPEndPoint(IPAddress.Any, puertoUdp));
                new Thread(Descubrir) { IsBackground = true, Name = "Mago-UDP" }.Start();
            }
            catch (Exception e) { Log("Sin búsqueda automática (UDP " + puertoUdp + "): " + e.Message + ". En el celular escribe la IP a mano."); }
            Log("Escuchando en el puerto " + puertoTcp + ".");
        }

        public void Detener()
        {
            activo = false;
            try { tcp.Stop(); } catch { }
            try { if (udp != null) udp.Close(); } catch { }
            lock (clientes) { foreach (var c in clientes) try { c.Close(); } catch { } clientes.Clear(); porIp.Clear(); sinAutenticar.Clear(); }
        }

        void Descubrir()
        {
            while (activo)
            {
                try
                {
                    var origen = new IPEndPoint(IPAddress.Any, 0);
                    byte[] datos = udp.Receive(ref origen);
                    if (Encoding.UTF8.GetString(datos).Trim() != Protocolo.Pregunta) continue;
                    var m = Protocolo.Msg("pc");
                    m["nombre"] = Environment.MachineName;
                    m["id"] = cfg.IdPc;
                    m["puerto"] = ((IPEndPoint)tcp.LocalEndpoint).Port;
                    m["v"] = Protocolo.Version;
                    byte[] r = Encoding.UTF8.GetBytes(Protocolo.ACadena(m));
                    udp.Send(r, r.Length, origen);
                }
                catch (ObjectDisposedException) { return; }
                catch (SocketException) { if (!activo) return; }
                catch (Exception) { }
            }
        }

        static string IpDe(TcpClient c)
        {
            try { return ((IPEndPoint)c.Client.RemoteEndPoint).Address.ToString(); } catch { return "?"; }
        }

        void Aceptar()
        {
            while (activo)
            {
                TcpClient c;
                try { c = tcp.AcceptTcpClient(); }
                catch { if (!activo) return; continue; }
                string ip = IpDe(c);
                lock (clientes)
                {
                    int deEsta;
                    porIp.TryGetValue(ip, out deEsta);
                    // Tope total y por IP: un equipo no puede ocupar todos los lugares.
                    if (clientes.Count >= MaxConexiones || deEsta >= MaxPorIp) { try { c.Close(); } catch { } continue; }
                    // Muchas sin autenticar (aunque vengan de varias IP): se suelta la más vieja para dar lugar a la nueva.
                    if (sinAutenticar.Count >= MaxSinAutenticar)
                    {
                        var vieja = sinAutenticar.First.Value;
                        sinAutenticar.RemoveFirst();
                        try { vieja.Close(); } catch { }
                    }
                    clientes.Add(c);
                    sinAutenticar.AddLast(c);
                    porIp[ip] = deEsta + 1;
                }
                new Thread(() => Atender(c, ip)) { IsBackground = true, Name = "Mago-cliente" }.Start();
            }
        }

        /// <summary>Lee una línea con tope de tamaño (para que nadie llene la memoria).</summary>
        static string LeerLinea(Stream s, Decoder dec, StringBuilder buf, byte[] uno, char[] car, int max = Protocolo.MaxLinea)
        {
            buf.Length = 0;
            while (true)
            {
                int n = s.Read(uno, 0, 1);
                if (n <= 0) return buf.Length > 0 ? buf.ToString() : null;
                int k = dec.GetChars(uno, 0, 1, car, 0);
                for (int i = 0; i < k; i++)
                {
                    if (car[i] == '\n') return buf.ToString();
                    buf.Append(car[i]);
                }
                if (buf.Length > max) throw new IOException("Mensaje demasiado largo");
            }
        }

        void Atender(TcpClient c, string ip)
        {
            string quien = null;
            bool autenticado = false;
            var apretados = new HashSet<BotonMouse>(); // botones del mouse que este celular tiene presionados
            // Plazo total para autenticarse: pasado ese tiempo se cierra, aunque siga llegando un byte cada tanto.
            var plazo = new Timer(_ => { if (!autenticado) try { c.Close(); } catch { } }, null, (int)PlazoAutenticar.TotalMilliseconds, Timeout.Infinite);
            try
            {
                c.NoDelay = true;
                var red = c.GetStream();
                var lector = new BufferedStream(red, 4096);
                var dec = new UTF8Encoding(false).GetDecoder();
                var buf = new StringBuilder();
                byte[] uno = new byte[1];
                char[] car = new char[2];
                var esc = new StreamWriter(red, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };
                Action<Dictionary<string, object>> enClaro = m => { lock (esc) esc.WriteLine(Protocolo.ACadena(m)); };

                // 1) Reto del PC.
                c.ReceiveTimeout = 15000;
                string reto = Protocolo.Aleatorio(16);
                var hola = Protocolo.Msg("reto");
                hola["n"] = reto; hola["pc"] = Environment.MachineName; hola["id"] = cfg.IdPc; hola["v"] = Protocolo.Version;
                enClaro(hola);

                // 2) El celular responde con su nonce y su firma sobre la transcripción.
                var auth = Protocolo.Leer(LeerLinea(lector, dec, buf, uno, car, MaxLineaSinAutenticar));
                string tipo = Protocolo.Texto(auth, "t");
                string id = Protocolo.NombreSeguro(Protocolo.Texto(auth, "id"), "");
                string nombre = Protocolo.NombreSeguro(Protocolo.Texto(auth, "nombre"), "Celular");
                string nonce = Protocolo.Texto(auth, "nc") ?? "";
                string firma = Protocolo.Texto(auth, "h");
                if (Protocolo.Entero(auth, "v", 1, 0, 1000) < Protocolo.Version)
                { Rechazar(enClaro, "version"); Log(nombre + " (" + ip + ") tiene una versión vieja de la app: actualízala."); return; }
                if (id.Length < 8 || nonce.Length != 32) { Rechazar(enClaro, "Mensaje inválido"); return; }

                string llave;
                if (tipo == "auth")
                {
                    llave = cfg.LlaveDe(id);
                    if (llave == null) { Rechazar(enClaro, "no-emparejado"); Log(nombre + " (" + ip + ") ya no está emparejado."); return; }
                    if (!Protocolo.IgualesSeguro(Cifra.Firmar(llave, "cel", reto, nonce, cfg.IdPc, id), firma))
                    { Rechazar(enClaro, "llave-invalida"); Log(nombre + " (" + ip + "): llave inválida."); return; }
                    var ok = Protocolo.Msg("ok");
                    ok["h"] = Cifra.Firmar(llave, "pc", reto, nonce, cfg.IdPc, id); // el PC también demuestra quién es
                    enClaro(ok);
                    cfg.Visto(id, nombre);
                }
                else if (tipo == "par")
                {
                    var ahora = Ahora();
                    if (freno.Bloqueado(ip, ahora)) { Rechazar(enClaro, "Demasiados intentos desde este equipo. Espera un minuto."); return; }
                    string cod = CodigoVigente();
                    if (cod == null) { Rechazar(enClaro, "emparejar-cerrado"); Log(nombre + " (" + ip + ") quiso emparejarse, pero el emparejamiento está cerrado."); return; }
                    if (!Protocolo.IgualesSeguro(Cifra.Firmar(cod, "par1", reto, nonce, cfg.IdPc, id), firma))
                    {
                        freno.Fallo(ip, ahora);
                        Rechazar(enClaro, "Código incorrecto");
                        Log("Código incorrecto desde " + ip + " (" + nombre + ").");
                        return;
                    }
                    freno.Exito(ip);
                    CerrarEmparejar(); // un solo uso
                    llave = Cifra.LlaveDesdeCodigo(cod, reto, nonce, cfg.IdPc, id);
                    cfg.Emparejar(id, nombre, llave);
                    var ok = Protocolo.Msg("ok");
                    ok["h"] = Cifra.Firmar(cod, "par2", reto, nonce, cfg.IdPc, id); // prueba de que este PC tiene el código
                    enClaro(ok);
                    Log("Emparejado: " + nombre + " (" + ip + ").");
                }
                else { Rechazar(enClaro, "Mensaje inválido"); return; }

                // 3) Sesión cifrada y firmada.
                var canal = new Canal(llave, reto, nonce, true);
                // Número de orden y escritura bajo el mismo candado: los marcos salen en orden aunque escriban dos hilos.
                Action<Dictionary<string, object>> enviar = m => { lock (esc) esc.WriteLine(canal.Cerrar(Protocolo.ACadena(m))); };
                autenticado = true;
                plazo.Dispose();
                lock (clientes) sinAutenticar.Remove(c);

                quien = nombre;
                lock (Conectados) Conectados.Add(nombre);
                Avisar();
                Log("Conectado: " + nombre + " (" + ip + ").");

                // El celular hace ping cada pocos segundos; 45 s sin nada = se fue.
                c.ReceiveTimeout = 45000;
                while (activo)
                {
                    string linea = LeerLinea(lector, dec, buf, uno, car);
                    if (linea == null) break;
                    string claro;
                    try { claro = canal.Abrir(Protocolo.Leer(linea)); }
                    catch (CanalRoto e) { Log("Conexión cortada con " + nombre + " (" + ip + "): " + e.Message + "."); break; }
                    catch (Exception) { Log("Conexión cortada con " + nombre + " (" + ip + "): mensaje dañado."); break; }
                    var m = Protocolo.Leer(claro);
                    string t = Protocolo.Texto(m, "t");
                    if (t == null) continue;
                    if (t == "adios") break;
                    if (cfg.Buscar(id) == null) { Rechazar(enviar, "no-emparejado"); break; } // lo olvidaron desde el PC
                    if (t == "ping")
                    {
                        if (cfg.Pausado) Soltar(apretados);
                        var p = Protocolo.Msg("pong");
                        p["ventana"] = Ventana();
                        p["pausado"] = cfg.Pausado;
                        enviar(p);
                        continue;
                    }
                    List<Accion> acciones;
                    try { acciones = Traductor.Acciones(m); }
                    catch (ArgumentException e) { Error(enviar, e.Message); continue; }
                    if (acciones == null) continue; // tipo desconocido: se ignora (versiones futuras)
                    // Mover y la rueda llegan decenas de veces por segundo: sus fallas no se avisan una por una.
                    bool callado = t == "mover" || t == "rueda";
                    if (cfg.Pausado) { Soltar(apretados); if (!callado) Error(enviar, "El Mago está en pausa en el PC."); continue; }
                    try { lock (teclado) foreach (var a in acciones) { Escribir(a); Anotar(apretados, a); } }
                    catch (Exception e) { if (!callado) Error(enviar, e.Message); }
                }
            }
            catch (IOException) { }
            catch (ObjectDisposedException) { }
            catch (Exception e) { Log("Error con " + ip + ": " + e.Message); }
            finally
            {
                plazo.Dispose();
                Soltar(apretados);
                try { c.Close(); } catch { }
                lock (clientes)
                {
                    clientes.Remove(c);
                    sinAutenticar.Remove(c);
                    int n;
                    if (porIp.TryGetValue(ip, out n)) { if (n <= 1) porIp.Remove(ip); else porIp[ip] = n - 1; }
                }
                if (quien != null)
                {
                    lock (Conectados) Conectados.Remove(quien);
                    Avisar();
                    Log("Desconectado: " + quien + ".");
                }
            }
        }

        static void Anotar(HashSet<BotonMouse> apretados, Accion a)
        {
            if (a.Clase != Accion.Tipo.Boton) return;
            if (a.Gesto == GestoBoton.Bajar) apretados.Add(a.Boton); else apretados.Remove(a.Boton);
        }

        /// <summary>Si el celular se va (o se pausa) con un botón del mouse presionado, se suelta: el PC no queda arrastrando.</summary>
        void Soltar(HashSet<BotonMouse> apretados)
        {
            foreach (var b in apretados)
                try { lock (teclado) Escribir(new Accion { Clase = Accion.Tipo.Boton, Boton = b, Gesto = GestoBoton.Subir }); } catch { }
            apretados.Clear();
        }

        static void Rechazar(Action<Dictionary<string, object>> enviar, string motivo)
        {
            var e = Protocolo.Msg("rechazo"); e["m"] = motivo;
            try { enviar(e); } catch { }
        }

        static void Error(Action<Dictionary<string, object>> enviar, string motivo)
        {
            var e = Protocolo.Msg("error"); e["m"] = motivo;
            try { enviar(e); } catch { }
        }

        void Avisar() { var a = CambioConexiones; if (a != null) a(); }
    }
}
