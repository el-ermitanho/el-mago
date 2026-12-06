// Pruebas de El Mago (Windows, protocolo 2) sin tocar el teclado real: mcs + mono.
//   mcs -langversion:5 -r:System.Web.Extensions.dll -r:System.Security.dll -r:System.Core.dll -out:p.exe ../src/Protocolo.cs ../src/Config.cs ../src/Qr.cs ../src/Servidor.cs ../src/Teclado.cs Pruebas.cs && mono p.exe
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using ElMago;

static class Pruebas
{
    const string VectorHmac = "f6ced6f4883ffc0981a6b9945819f680102b43097ad8ef7a0df9bde06fb3d2e4";
    const string VectorPar1 = "3a4c33df0fee8038d06883b93d4872987a35209d8f2288f92740df977071ef44";
    const string VectorLlave = "17539013a53ca921621122d4a01572afe7342c8397be5b99f70e54ffcd072dd3";
    static int ok, mal;
    static void Si(bool c, string nombre) { if (c) ok++; else { mal++; Console.WriteLine("FALLA: " + nombre); } }

    static int Main()
    {
        // Firma: vector fijo, el mismo que prueba la app Android (MagoProtocoloTest.kt)
        Si(Protocolo.Firma("123456", "abc") == VectorHmac, "firma igual a la de Android");
        Console.WriteLine("Vector HMAC(\"123456\",\"abc\") = " + Protocolo.Firma("123456", "abc"));
        Si(Codigo.Nuevo().Length == 16 && Codigo.Normalizar(Codigo.Nuevo()).Length == 16, "código de 16");
        Si(Protocolo.IgualesSeguro("ab", "ab") && !Protocolo.IgualesSeguro("ab", "ac") && !Protocolo.IgualesSeguro("ab", null), "comparación");
        Si(Protocolo.NombreSeguro("Moto\u0007rola\n", "x") == "Motorola", "nombre limpio");

        // Traductor
        var a = Traductor.Acciones(Protocolo.Leer("{\"t\":\"texto\",\"s\":\"Hola ñ 😀\"}"));
        Si(a.Count == 1 && a[0].Texto == "Hola ñ 😀", "texto con ñ y emoji");
        a = Traductor.Acciones(Protocolo.Leer("{\"t\":\"tecla\",\"k\":\"backspace\",\"n\":3}"));
        Si(a[0].Vk == Traductor.VK_BACK && a[0].Repetir == 3, "tecla repetida");
        a = Traductor.Acciones(Protocolo.Leer("{\"t\":\"tecla\",\"k\":\"left\",\"n\":99999}"));
        Si(a[0].Repetir == Protocolo.MaxRepetir, "tope de repeticiones");
        a = Traductor.Acciones(Protocolo.Leer("{\"t\":\"combo\",\"k\":\"ctrl+shift+z\"}"));
        Si(a[0].Mods.Count == 2 && a[0].Vk == 'Z', "combo");
        bool lanzo = false;
        try { Traductor.Acciones(Protocolo.Leer("{\"t\":\"combo\",\"k\":\"hack+z\"}")); } catch (ArgumentException) { lanzo = true; }
        Si(lanzo, "combo inválido");
        a = Traductor.Acciones(Protocolo.Leer("{\"t\":\"edicion\",\"izq\":2,\"borrar\":1,\"s\":\"é\"}"));
        Si(a.Count == 4 && a[0].Vk == Traductor.VK_LEFT && a[1].Vk == Traductor.VK_BACK && a[2].Texto == "é" && a[3].Vk == Traductor.VK_RIGHT, "edición en medio");
        Si(Traductor.Acciones(Protocolo.Leer("{\"t\":\"otra\"}")) == null, "tipo desconocido");
        Si(Protocolo.Leer("no es json") == null && Protocolo.Leer("[1,2]") == null, "json malo");

        // Mouse
        a = Traductor.Acciones(Protocolo.Leer("{\"t\":\"mover\",\"x\":-3,\"y\":99999}"));
        Si(a.Count == 1 && a[0].ToString() == "Mover(-3,2000)", "mover con signo y tope");
        Si(Traductor.Acciones(Protocolo.Leer("{\"t\":\"mover\"}")).Count == 0, "mover cero no hace nada");
        a = Traductor.Acciones(Protocolo.Leer("{\"t\":\"boton\",\"b\":\"der\",\"a\":\"clic\"}"));
        Si(a[0].ToString() == "Boton(Derecho,Clic)", "clic derecho");
        a = Traductor.Acciones(Protocolo.Leer("{\"t\":\"rueda\",\"y\":-120}"));
        Si(a[0].ToString() == "Rueda(-120)", "rueda");
        Si(Lanza(() => Traductor.Acciones(Protocolo.Leer("{\"t\":\"boton\",\"b\":\"x\",\"a\":\"clic\"}"))), "botón inválido");
        Si(Lanza(() => Traductor.Acciones(Protocolo.Leer("{\"t\":\"boton\",\"b\":\"izq\"}"))), "gesto inválido");
        // Atajos
        a = Traductor.Acciones(Protocolo.Leer("{\"t\":\"combo\",\"k\":\"ctrl+d\"}"));
        Si(a[0].Mods.Count == 1 && a[0].Mods[0] == Traductor.VK_CONTROL && a[0].Vk == 'D', "ctrl+d");
        a = Traductor.Acciones(Protocolo.Leer("{\"t\":\"combo\",\"k\":\"ctrl+alt+shift+win+plus\"}"));
        Si(a[0].Mods.Count == 4 && a[0].Vk == Traductor.VK_OEM_PLUS, "los cuatro modificadores");
        // QR: igual al ejemplo que InvitacionTest.kt lee con ZXing
        string inv = Invitacion.Texto(new[] { "192.168.1.142", "10.0.0.7" }, 47800, "ABCDEFGHJKMNPQRS");
        Si(inv == "elmago://par?v=2&ip=192.168.1.142,10.0.0.7&p=47800&c=ABCDEFGHJKMNPQRS", "texto de la invitación");
        Si(Invitacion.Texto(new[] { "255.255.255.255", "255.255.255.254", "255.255.255.253", "1.1.1.1" }, 65535, "ABCDEFGHJKMNPQRS").Length <= Qr.MaxBytes, "la invitación más larga cabe");
        Si(Lanza(() => Qr.Crear(new string('a', Qr.MaxBytes + 1))), "QR muy largo se rechaza");
        var dibujo = new StringBuilder(); var qr = Qr.Crear(inv);
        for (int y = 0; y < Qr.Lado; y++) { for (int x = 0; x < Qr.Lado; x++) dibujo.Append(qr[y, x] ? '1' : '0'); dibujo.Append('\n'); }
        string ejemplo = Environment.GetEnvironmentVariable("MAGO_QR") ?? "qr-ejemplo.txt";
        if (Environment.GetEnvironmentVariable("MAGO_QR_CREAR") != null) File.WriteAllText(ejemplo, dibujo.ToString());
        Si(File.Exists(ejemplo) && File.ReadAllText(ejemplo).Replace("\r", "") == dibujo.ToString(), "QR igual al ejemplo (correr desde windows/tests)");

        // Código para emparejar
        Si(Codigo.Normalizar("abcd-efgh oil 0123") == "ABCDEFGH011" + "0123", "código normalizado (O→0, I/L→1)");
        Si(Codigo.Mostrar("ABCDEFGHJKMNPQRS") == "ABCD-EFGH-JKMN-PQRS", "código en grupos");
        var vistos = new HashSet<char>(); for (int i = 0; i < 50; i++) foreach (var ch in Codigo.Nuevo()) vistos.Add(ch);
        Si(vistos.Count > 25 && vistos.IsSubsetOf(Codigo.Alfabeto), "código usa el alfabeto");

        // Vectores fijos (los mismos que prueba la app Android en CifraTest.kt)
        Si(Cifra.Firmar("ABCDEFGHJKMNPQRS", "par1", "00112233445566778899aabbccddeeff", "ffeeddccbbaa99887766554433221100", "pc000001", "celular01") == VectorPar1, "vector par1");
        Si(Cifra.LlaveDesdeCodigo("ABCDEFGHJKMNPQRS", "00112233445566778899aabbccddeeff", "ffeeddccbbaa99887766554433221100", "pc000001", "celular01") == VectorLlave, "vector llave");
        Console.WriteLine("Vector par1 = " + Cifra.Firmar("ABCDEFGHJKMNPQRS", "par1", "00112233445566778899aabbccddeeff", "ffeeddccbbaa99887766554433221100", "pc000001", "celular01"));
        Console.WriteLine("Vector llave = " + Cifra.LlaveDesdeCodigo("ABCDEFGHJKMNPQRS", "00112233445566778899aabbccddeeff", "ffeeddccbbaa99887766554433221100", "pc000001", "celular01"));

        // Canal: ida y vuelta, firma, orden y dirección
        var cpc = new Canal("llave", "r", "n", true); var ccel = new Canal("llave", "r", "n", false);
        string m1 = ccel.Cerrar("{\"t\":\"texto\",\"s\":\"Hola ñ 😀\"}");
        Si(!m1.Contains("Hola"), "el texto no va en claro");
        Si(cpc.Abrir(Protocolo.Leer(m1)) == "{\"t\":\"texto\",\"s\":\"Hola ñ 😀\"}", "canal ida");
        Si(Lanza(() => cpc.Abrir(Protocolo.Leer(m1))), "repetido se rechaza");
        string m2 = ccel.Cerrar("x"), m3 = ccel.Cerrar("y");
        Si(Lanza(() => cpc.Abrir(Protocolo.Leer(m3))), "fuera de orden se rechaza");
        var cpc2 = new Canal("llave", "r", "n", true); var ccel2 = new Canal("llave", "r", "n", false);
        string mc = ccel2.Cerrar("abc"); var dm = Protocolo.Leer(mc); dm["c"] = Convert.ToBase64String(new byte[16]);
        Si(Lanza(() => cpc2.Abrir(dm)), "cambiado se rechaza");
        Si(Lanza(() => ccel2.Abrir(Protocolo.Leer(ccel2.Cerrar("eco")))), "reflejado se rechaza");
        Si(Lanza(() => new Canal("otra", "r", "n", true).Abrir(Protocolo.Leer(new Canal("llave", "r", "n", false).Cerrar("z")))), "otra llave se rechaza");
        Si(Lanza(() => new Canal("llave", "r2", "n", true).Abrir(Protocolo.Leer(new Canal("llave", "r", "n", false).Cerrar("z")))), "otra conexión se rechaza");
        Si(Lanza(() => cpc.Abrir(Protocolo.Leer("{\"t\":\"texto\",\"s\":\"x\"}"))), "mensaje en claro se rechaza");

        // Freno por IP
        var f = new FrenoPorIp(); var t0 = new DateTime(2026, 1, 1);
        for (int i = 0; i < 5; i++) f.Fallo("10.0.0.9", t0);
        Si(f.Bloqueado("10.0.0.9", t0.AddSeconds(30)) && !f.Bloqueado("10.0.0.9", t0.AddSeconds(61)), "freno por IP");
        Si(!f.Bloqueado("10.0.0.5", t0.AddSeconds(30)), "otra IP no queda bloqueada");

        // Servidor real por TCP con teclado simulado
        Config.Proteger = s => "P:" + s; Config.Desproteger = s => s.Substring(2);
        string carpeta = Path.Combine(Path.GetTempPath(), "mago-prueba-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(carpeta);
        string ruta = Path.Combine(carpeta, "config.json");
        File.WriteAllText(ruta, "{\"Pin\":\"123456\",\"IdPc\":\"pcviejo1\",\"Pausado\":false,\"Dispositivos\":[{\"Id\":\"viejo-0001\",\"Nombre\":\"Viejo\",\"Llave\":\"P:abc\"}]}");
        var cfg = Config.Cargar(ruta);
        Si(cfg.IdPc == "pcviejo1" && cfg.Dispositivos.Count == 0 && cfg.Protocolo == Protocolo.Version, "config vieja: se conservan los ajustes y se olvidan las llaves v1");
        var srv = new Servidor(cfg);
        var escrito = new List<string>();
        srv.Escribir = acc => { lock (escrito) escrito.Add(acc.ToString() + (acc.Texto != null ? ":" + acc.Texto : "")); };
        srv.Ventana = () => "Bloc de notas";
        srv.Registro += s => Console.WriteLine("  [srv] " + s);
        var reloj = new DateTime(2026, 11, 27, 10, 0, 0);
        srv.Ahora = () => reloj;
        int puerto = 48800 + new Random().Next(500);
        srv.Iniciar(puerto, puerto + 1);

        // Emparejar cerrado
        var r = CelularPrueba.Conectar(puerto, "par", "telefono-1234", "ABCDEFGHJKMNPQRS", null);
        Si(r.Rechazo == "emparejar-cerrado", "emparejar cerrado por defecto");
        // Código malo
        string cod = srv.AbrirEmparejar();
        r = CelularPrueba.Conectar(puerto, "par", "telefono-1234", "0000000000000000", null);
        Si(r.Rechazo == "Código incorrecto", "código malo rechazado");
        // Emparejar bien (escrito con minúsculas y guiones)
        r = CelularPrueba.Conectar(puerto, "par", "telefono-1234", Codigo.Mostrar(cod).ToLowerInvariant(), c =>
        {
            c.Enviar("{\"t\":\"texto\",\"s\":\"Hola\"}");
            c.Enviar("{\"t\":\"ping\"}");
        });
        Si(r.Ok && r.PcVerificado, "emparejado y el PC demostró tener el código");
        string llave = r.Llave;
        Si(llave != null && llave.Length == 64, "llave de 64 hex derivada");
        Si(r.Respuestas.Count > 0 && r.Respuestas[0] == "pong:Bloc de notas", "pong cifrado con ventana");
        Thread.Sleep(100);
        lock (escrito) Si(escrito.Count == 1 && escrito[0] == "Texto(4):Hola", "texto escrito");
        Si(srv.CodigoVigente() == null, "el código sirve una sola vez");
        // Reconectar con la llave
        r = CelularPrueba.Conectar(puerto, "auth", "telefono-1234", llave, c =>
        {
            c.Enviar("{\"t\":\"tecla\",\"k\":\"enter\"}");
            c.Enviar("{\"t\":\"ping\"}");
        });
        Si(r.Ok && r.PcVerificado, "auth con llave y PC verificado");
        Thread.Sleep(100);
        lock (escrito) Si(escrito.Count == 2, "tecla escrita");
        // Mensaje en claro dentro de la sesión: se corta y no se escribe
        r = CelularPrueba.Conectar(puerto, "auth", "telefono-1234", llave, c => { c.EnviarEnClaro("{\"t\":\"texto\",\"s\":\"intruso\"}"); });
        Thread.Sleep(100);
        lock (escrito) Si(escrito.Count == 2, "mensaje sin cifrar no se escribe");
        // Botón del mouse presionado: al irse el celular, el PC lo suelta
        r = CelularPrueba.Conectar(puerto, "auth", "telefono-1234", llave, c => { c.Enviar("{\"t\":\"boton\",\"b\":\"izq\",\"a\":\"bajar\"}"); c.Enviar("{\"t\":\"ping\"}"); });
        Thread.Sleep(200);
        lock (escrito)
        {
            Si(escrito.Count == 4 && escrito[2] == "Boton(Izquierdo,Bajar)" && escrito[3] == "Boton(Izquierdo,Subir)", "botón se suelta al desconectar");
        }
        // Llave mala
        r = CelularPrueba.Conectar(puerto, "auth", "telefono-1234", new string('0', 64), null);
        Si(r.Rechazo == "llave-invalida", "llave mala rechazada");
        // Versión vieja
        r = CelularPrueba.Conectar(puerto, "auth", "telefono-1234", llave, null, 1);
        Si(r.Rechazo == "version", "app vieja: pide actualizar");
        // Pausa
        cfg.Pausado = true;
        r = CelularPrueba.Conectar(puerto, "auth", "telefono-1234", llave, c => { c.Enviar("{\"t\":\"texto\",\"s\":\"x\"}"); });
        Si(r.Respuestas.Count > 0 && r.Respuestas[0] == "error", "pausa avisa");
        r = CelularPrueba.Conectar(puerto, "auth", "telefono-1234", llave, c => { c.Enviar("{\"t\":\"mover\",\"x\":5,\"y\":5}"); c.Enviar("{\"t\":\"ping\"}"); });
        Si(r.Respuestas.Count > 0 && r.Respuestas[0].StartsWith("pong"), "pausa: mover no avisa");
        lock (escrito) Si(escrito.Count == 4, "pausa: mover no mueve");
        cfg.Pausado = false;
        // El código vence a los 2 minutos
        srv.AbrirEmparejar();
        reloj = reloj.AddMinutes(2).AddSeconds(1);
        Si(srv.CodigoVigente() == null, "el código vence a los 2 minutos");
        // Olvidado
        cfg.Olvidar("telefono-1234");
        r = CelularPrueba.Conectar(puerto, "auth", "telefono-1234", llave, null);
        Si(r.Rechazo == "no-emparejado", "olvidado ya no entra");
        // Descubrimiento UDP
        using (var u = new UdpClient())
        {
            u.Client.ReceiveTimeout = 2000;
            var b = Encoding.UTF8.GetBytes(Protocolo.Pregunta);
            u.Send(b, b.Length, "127.0.0.1", puerto + 1);
            var ep = new System.Net.IPEndPoint(System.Net.IPAddress.Any, 0);
            var resp = Protocolo.Leer(Encoding.UTF8.GetString(u.Receive(ref ep)));
            Si(Protocolo.Texto(resp, "t") == "pc" && Protocolo.Entero(resp, "puerto", 0, 0, 70000) == puerto, "descubrimiento UDP");
        }
        // Tope por IP: 3 conexiones abiertas sin autenticar ocupan solo el cupo de esa IP
        var ocupadas = new List<TcpClient>();
        for (int i = 0; i < Servidor.MaxPorIp; i++) { var oc = new TcpClient(); oc.Connect(System.Net.IPAddress.Loopback, puerto); ocupadas.Add(oc); }
        Thread.Sleep(200);
        bool cuartaCerrada = false;
        try
        {
            var cuarta = new TcpClient(); cuarta.Connect(System.Net.IPAddress.Loopback, puerto);
            cuarta.ReceiveTimeout = 2000;
            cuartaCerrada = new StreamReader(cuarta.GetStream()).ReadLine() == null;
            cuarta.Close();
        }
        catch (IOException) { cuartaCerrada = true; }
        catch (SocketException) { cuartaCerrada = true; }
        Si(cuartaCerrada, "más de 3 conexiones desde una IP se cierran");
        foreach (var oc in ocupadas) oc.Close();
        Thread.Sleep(300);
        // Goteo desde varias IP (un byte cada tanto para retener lugares): el dueño igual conecta
        cod = srv.AbrirEmparejar();
        var duenio = CelularPrueba.Conectar(puerto, "par", "telefono-9999", cod, null);
        string llaveDuenio = duenio.Llave;
        var goteo = new List<TcpClient>();
        foreach (var ipx in new[] { "127.0.0.2", "127.0.0.3", "127.0.0.4" })
            for (int i = 0; i < 3; i++)
            {
                try { var g = new TcpClient(new System.Net.IPEndPoint(System.Net.IPAddress.Parse(ipx), 0)); g.Connect(System.Net.IPAddress.Loopback, puerto); goteo.Add(g); }
                catch (SocketException) { }
            }
        Thread.Sleep(300);
        foreach (var g in goteo) try { g.GetStream().WriteByte((byte)' '); } catch { }
        r = CelularPrueba.Conectar(puerto, "auth", "telefono-9999", llaveDuenio, null);
        Si(r.Ok, "con 9 conexiones goteando desde 3 IP, el dueño conecta");
        // Plazo total para autenticarse: a los 5 s se cierra aunque siga goteando
        TcpClient lenta = new TcpClient(new System.Net.IPEndPoint(System.Net.IPAddress.Parse("127.0.0.5"), 0));
        lenta.Connect(System.Net.IPAddress.Loopback, puerto);
        var ls = lenta.GetStream(); lenta.ReceiveTimeout = 9000;
        new StreamReader(ls).ReadLine(); // reto
        bool cerrada = false; var t0g = DateTime.Now;
        try { for (int i = 0; i < 8 && !cerrada; i++) { ls.WriteByte((byte)' '); Thread.Sleep(1000); } }
        catch (IOException) { cerrada = true; }
        if (!cerrada) { try { cerrada = ls.Read(new byte[1], 0, 1) == 0; } catch (IOException) { cerrada = true; } }
        Si(cerrada && (DateTime.Now - t0g).TotalSeconds < 9, "sin autenticarse en 5 s se cierra aunque gotee");
        lenta.Close();
        foreach (var g in goteo) g.Close();
        // Un celular olvidado ya no recibe ni el pong (con el nombre de la ventana activa)
        var olvidado = CelularPrueba.Conectar(puerto, "auth", "telefono-9999", llaveDuenio, c => { cfg.Olvidar("telefono-9999"); c.Enviar("{\"t\":\"ping\"}"); });
        Si(olvidado.Respuestas.Count > 0 && olvidado.Respuestas[0] == "rechazo", "olvidado no recibe la ventana activa");
        Thread.Sleep(300);

        // Línea gigante: el servidor corta sin caerse
        try
        {
            using (var c = new TcpClient())
            {
                c.Connect(System.Net.IPAddress.Loopback, puerto);
                var s = c.GetStream();
                var big = Encoding.UTF8.GetBytes(new string('a', Protocolo.MaxLinea + 10));
                s.Write(big, 0, big.Length);
            }
        }
        catch { }
        Thread.Sleep(200);
        cod = srv.AbrirEmparejar();
        r = CelularPrueba.Conectar(puerto, "par", "telefono-5678", cod, null);
        Si(r.Ok, "sigue vivo tras abuso");

        srv.Detener();
        Console.WriteLine(ok + " OK, " + mal + " fallas");
        return mal == 0 ? 0 : 1;
    }

    static bool Lanza(Action a) { try { a(); return false; } catch (CanalRoto) { return true; } catch (Exception) { return true; } }
}

/// <summary>Hace de celular con el protocolo 2 (como Red.kt), para probar el servidor por TCP.</summary>
class CelularPrueba
{
    public bool Ok, PcVerificado;
    public string Rechazo, Llave;
    public readonly List<string> Respuestas = new List<string>();
    StreamWriter w; Canal canal;

    public void Enviar(string claro) { w.WriteLine(canal.Cerrar(claro)); }
    public void EnviarEnClaro(string linea) { w.WriteLine(linea); }

    public static CelularPrueba Conectar(int puerto, string tipo, string id, string clave, Action<CelularPrueba> cuerpo, int version = Protocolo.Version)
    {
        var res = new CelularPrueba();
        using (var c = new TcpClient())
        {
            c.Connect(System.Net.IPAddress.Loopback, puerto);
            c.ReceiveTimeout = 2000;
            var s = c.GetStream();
            var lr = new StreamReader(s, new UTF8Encoding(false));
            res.w = new StreamWriter(s, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };
            var reto = Protocolo.Leer(lr.ReadLine());
            string n = Protocolo.Texto(reto, "n"), idPc = Protocolo.Texto(reto, "id");
            string nc = Protocolo.Aleatorio(16);
            if (tipo == "par") clave = Codigo.Normalizar(clave);
            var m = Protocolo.Msg(tipo);
            m["id"] = id; m["nombre"] = "Motorola"; m["nc"] = nc; m["v"] = version;
            m["h"] = Cifra.Firmar(clave, tipo == "par" ? "par1" : "cel", n, nc, idPc, id);
            res.w.WriteLine(Protocolo.ACadena(m));
            var resp = Protocolo.Leer(lr.ReadLine());
            if (Protocolo.Texto(resp, "t") != "ok") { res.Rechazo = Protocolo.Texto(resp, "m"); return res; }
            res.Ok = true;
            string esperada = Cifra.Firmar(clave, tipo == "par" ? "par2" : "pc", n, nc, idPc, id);
            res.PcVerificado = Protocolo.IgualesSeguro(esperada, Protocolo.Texto(resp, "h"));
            res.Llave = tipo == "par" ? Cifra.LlaveDesdeCodigo(clave, n, nc, idPc, id) : clave;
            res.canal = new Canal(res.Llave, n, nc, false);
            if (cuerpo == null) return res;
            cuerpo(res);
            try
            {
                string l;
                while ((l = lr.ReadLine()) != null)
                {
                    var mm = Protocolo.Leer(res.canal.Abrir(Protocolo.Leer(l)));
                    res.Respuestas.Add(Protocolo.Texto(mm, "t") == "pong" ? "pong:" + Protocolo.Texto(mm, "ventana") : Protocolo.Texto(mm, "t"));
                    if (res.Respuestas.Count >= 1) break;
                }
            }
            catch (IOException) { }
        }
        return res;
    }
}
