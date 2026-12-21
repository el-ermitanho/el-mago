// I · El Mago — ventana, ícono junto al reloj y arranque.
using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading;
using System.Windows.Forms;
using Arcanos.UI;
using Microsoft.Win32;

namespace ElMago
{
    public class Ventana : Form
    {
        readonly Config cfg;
        readonly Servidor srv;
        readonly NotifyIcon bandeja = new NotifyIcon();
        readonly Label lblEstado = new Label(), lblCodigo = new Label(), lblQueda = new Label(), lblRed = new Label();
        Button btnEmparejar;
        const int AnchoNormal = 440, AnchoQr = 750, AltoVentana = 640;
        readonly PictureBox picQr = new PictureBox();
        readonly Label lblQr = new Label();
        string textoQr;
        readonly ListBox lstDisp = new ListBox();
        readonly TextBox txtLog = new TextBox();
        readonly CheckBox chkPausa = new CheckBox();
        readonly ToolStripMenuItem menuPausa = new ToolStripMenuItem("Pausar");
        bool salir, avisado;

        public Ventana(Config c, Servidor s, Icon icono)
        {
            cfg = c; srv = s;
            Text = "El Mago — teclado desde el celular";
            Icon = icono;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(AnchoNormal, AltoVentana);
            BackColor = Paleta.Fondo;
            ForeColor = Paleta.Tinta;
            Font = Paleta.Fuente(ArcanosTipos.Cuerpo);

            int y = 16;
            Agregar(Etiqueta("I · El Mago", ArcanosTipos.CartaNombre, Paleta.AcentoTexto), 20, ref y, 38);
            Agregar(Etiqueta("Escribe en este PC desde tu celular, por el Wi-Fi de la casa.", ArcanosTipos.Secundario, Paleta.TintaTenue), 20, ref y, 30);

            Agregar(Etiqueta("Este PC", ArcanosTipos.TituloSeccion, Paleta.Tinta), 20, ref y, 26);
            lblRed.ForeColor = Paleta.Tinta; lblRed.Font = Paleta.Fuente(ArcanosTipos.Secundario); lblRed.AutoSize = false;
            Agregar(lblRed, 20, ref y, 62);

            Agregar(Etiqueta("Emparejar un celular", ArcanosTipos.TituloSeccion, Paleta.Tinta), 20, ref y, 26);
            lblCodigo.Font = Paleta.Fuente(ArcanosTipos.Codigo, ArcanosTipos.TituloPantalla); lblCodigo.ForeColor = Paleta.AcentoTexto; lblCodigo.AutoSize = false;
            Agregar(lblCodigo, 20, ref y, 36);
            btnEmparejar = Boton("Emparejar celular (QR)", true);
            btnEmparejar.SetBounds(20, y, 190, 34);
            btnEmparejar.Click += (o, e) => { if (srv.CodigoVigente() == null) srv.AbrirEmparejar(); else srv.CerrarEmparejar(); };
            Controls.Add(btnEmparejar);
            lblQueda.ForeColor = Paleta.TintaTenue; lblQueda.AutoSize = false; lblQueda.Font = Paleta.Fuente(ArcanosTipos.Secundario);
            lblQueda.SetBounds(220, y, 200, 34); lblQueda.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(lblQueda);
            y += 46;

            Agregar(Etiqueta("Estado", ArcanosTipos.TituloSeccion, Paleta.Tinta), 20, ref y, 26);
            lblEstado.Font = Paleta.Fuente(ArcanosTipos.CuerpoFuerte); lblEstado.AutoSize = false;
            Agregar(lblEstado, 20, ref y, 28);

            chkPausa.Text = "Pausar: no escribir nada que llegue del celular";
            chkPausa.ForeColor = Paleta.Tinta; chkPausa.Font = Paleta.Fuente(ArcanosTipos.Secundario); chkPausa.AutoSize = false;
            chkPausa.CheckedChanged += (o, e) => CambiarPausa(chkPausa.Checked);
            Agregar(chkPausa, 20, ref y, 30);

            Agregar(Etiqueta("Celulares emparejados", ArcanosTipos.TituloSeccion, Paleta.Tinta), 20, ref y, 26);
            lstDisp.BackColor = Paleta.Superficie; lstDisp.ForeColor = Paleta.Tinta; lstDisp.BorderStyle = BorderStyle.None;
            lstDisp.SetBounds(20, y, 270, 70); Controls.Add(lstDisp);
            btnOlvidar = Boton("Olvidar", false);
            relojOlvidar.Tick += (o, e) => CancelarOlvidar();
            lstDisp.SelectedIndexChanged += (o, e) => { if (porOlvidar != null) CancelarOlvidar(); };
            btnOlvidar.SetBounds(300, y, 120, 34);
            btnOlvidar.Click += (o, e) => Olvidar();
            Controls.Add(btnOlvidar);
            y += 80;

            Agregar(Etiqueta("Registro", ArcanosTipos.TituloSeccion, Paleta.Tinta), 20, ref y, 26);
            txtLog.Multiline = true; txtLog.ReadOnly = true; txtLog.ScrollBars = ScrollBars.Vertical;
            txtLog.BackColor = Paleta.Superficie; txtLog.ForeColor = Paleta.TintaTenue; txtLog.BorderStyle = BorderStyle.None;
            txtLog.Font = Paleta.Fuente(ArcanosTipos.Codigo, ArcanosTipos.Nota);
            txtLog.SetBounds(20, y, 400, ClientSize.Height - y - 16); Controls.Add(txtLog);

            // QR: a la derecha, solo mientras se empareja (la ventana se ensancha)
            picQr.SetBounds(AnchoNormal + 15, 60, 270, 270); picQr.BackColor = Color.White;
            lblQr.SetBounds(AnchoNormal + 15, 340, 270, 80); lblQr.ForeColor = Paleta.Tinta;
            lblQr.Text = "En el celular abre El Mago, pulsa «Leer QR» y apunta aquí. No hay que escribir nada.";
            Controls.Add(picQr); Controls.Add(lblQr);

            // Ícono junto al reloj
            bandeja.Icon = icono;
            bandeja.Text = "El Mago";
            var menu = new ContextMenuStrip();
            menu.Items.Add("Abrir", null, (o, e) => Mostrar());
            menu.Items.Add("Emparejar celular (QR)", null, (o, e) => { Mostrar(); if (srv.CodigoVigente() == null) srv.AbrirEmparejar(); });
            menuPausa.Click += (o, e) => CambiarPausa(!cfg.Pausado);
            menu.Items.Add(menuPausa);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Salir", null, (o, e) => { salir = true; Close(); });
            bandeja.ContextMenuStrip = menu;
            bandeja.DoubleClick += (o, e) => Mostrar();
            bandeja.Visible = true;

            lock (srv.Historial) txtLog.Lines = srv.Historial.ToArray();
            srv.Registro += linea => EnUi(() => AgregarLog(linea));
            srv.CambioConexiones += () => EnUi(() => { Refrescar(); AvisarConexion(); });
            srv.CambioEmparejar += () => EnUi(RefrescarCodigo);
            var relojCodigo = new System.Windows.Forms.Timer { Interval = 1000 };
            relojCodigo.Tick += (o, e) => RefrescarCodigo();
            relojCodigo.Start();
            NetworkChange.NetworkAddressChanged += (o, e) => EnUi(Refrescar);

            var reloj = new System.Windows.Forms.Timer { Interval = 30000 };
            reloj.Tick += (o, e) => Refrescar();
            reloj.Start();
            Refrescar();
        }

        void EnUi(Action a)
        {
            try { if (IsHandleCreated && !IsDisposed) BeginInvoke(a); } catch { }
        }

        Label Etiqueta(string t, ArcanosEstilo estilo, Color color)
        {
            return new Label { Text = t, ForeColor = color, AutoSize = false, Font = Paleta.Fuente(estilo) };
        }

        Button Boton(string t, bool principal)
        {
            var b = new Button { Text = t, FlatStyle = FlatStyle.Flat, ForeColor = principal ? Paleta.SobrePrimario : Paleta.AcentoTexto, BackColor = principal ? Paleta.Primario : Paleta.Fondo, Cursor = Cursors.Hand, Font = Paleta.Fuente(ArcanosTipos.Etiqueta) };
            b.FlatAppearance.BorderColor = principal ? Paleta.Primario : Paleta.BordeControl;
            return b;
        }

        void Agregar(Control c, int x, ref int y, int alto)
        {
            c.SetBounds(x, y, ClientSize.Width - 2 * x, alto);
            Controls.Add(c);
            y += alto;
        }

        void AgregarLog(string s)
        {
            var lineas = txtLog.Lines.ToList();
            lineas.Add(s);
            if (lineas.Count > 80) lineas.RemoveRange(0, lineas.Count - 80);
            txtLog.Lines = lineas.ToArray();
            txtLog.SelectionStart = txtLog.TextLength;
            txtLog.ScrollToCaret();
        }

        public static string[] Direcciones()
        {
            try
            {
                return NetworkInterface.GetAllNetworkInterfaces()
                    .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                    .OrderBy(n => n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 ? 0 : 1)
                    .SelectMany(n => n.GetIPProperties().UnicastAddresses
                        .Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork && !a.Address.ToString().StartsWith("169.254"))
                        .Select(a => a.Address + (n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 ? "  (Wi-Fi)" : "  (" + n.Name + ")")))
                    .ToArray();
            }
            catch { return new string[0]; }
        }

        /// <summary>IPs para el QR: las de redes con puerta de enlace (no las virtuales), el Wi-Fi primero.</summary>
        static string[] IpsParaQr()
        {
            try
            {
                var redes = NetworkInterface.GetAllNetworkInterfaces()
                    .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                    .OrderBy(n => n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 ? 0 : 1)
                    .Select(n => n.GetIPProperties()).ToList();
                var conSalida = redes.Where(p => p.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork && g.Address.ToString() != "0.0.0.0")).ToList();
                return (conSalida.Count > 0 ? conSalida : redes)
                    .SelectMany(p => p.UnicastAddresses)
                    .Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork && !a.Address.ToString().StartsWith("169.254"))
                    .Select(a => a.Address.ToString()).Distinct().Take(Invitacion.MaxIps).ToArray();
            }
            catch { return new string[0]; }
        }

        /// <summary>Muestra el QR con ese texto, o lo esconde si es null.</summary>
        void MostrarQr(string texto)
        {
            if (texto == textoQr) return;
            textoQr = texto;
            var viejo = picQr.Image;
            picQr.Image = texto == null ? null : DibujarQr(Qr.Crear(texto));
            if (viejo != null) viejo.Dispose();
            ClientSize = new Size(texto == null ? AnchoNormal : AnchoQr, AltoVentana);
            var pantalla = Screen.FromControl(this).WorkingArea;
            if (texto != null && Right > pantalla.Right) Left = Math.Max(pantalla.Left, pantalla.Right - Width);
        }

        static Bitmap DibujarQr(bool[,] q)
        {
            const int cuadro = 6, borde = 4;
            int lado = (Qr.Lado + 2 * borde) * cuadro;
            var bmp = new Bitmap(lado, lado);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.White);
                for (int y = 0; y < Qr.Lado; y++)
                    for (int x = 0; x < Qr.Lado; x++)
                        if (q[y, x]) g.FillRectangle(Brushes.Black, (x + borde) * cuadro, (y + borde) * cuadro, cuadro, cuadro);
            }
            return bmp;
        }

        /// <summary>Código para emparejar: visible solo mientras está abierto (2 minutos, un solo uso).</summary>
        void RefrescarCodigo()
        {
            string c = srv.CodigoVigente();
            if (c == null)
            {
                lblCodigo.Text = "—";
                lblQueda.Text = "Pulsa el botón y lee el QR con el celular.";
                btnEmparejar.Text = "Emparejar celular (QR)";
                MostrarQr(null);
                return;
            }
            lblCodigo.Text = Codigo.Mostrar(c);
            var t = srv.TiempoParaEmparejar();
            lblQueda.Text = "Cierra en " + (int)t.TotalMinutes + ":" + t.Seconds.ToString("00") + ". Sirve una sola vez.";
            btnEmparejar.Text = "Cancelar";
            var ips = IpsParaQr();
            MostrarQr(ips.Length == 0 ? null : Invitacion.Texto(ips, Protocolo.PuertoTcp, c));
        }

        void Refrescar()
        {
            var ips = Direcciones();
            lblRed.Text = Environment.MachineName + "\n" + (ips.Length == 0 ? "Sin red: conecta el PC al Wi-Fi." : string.Join("\n", ips.Take(2)));
            RefrescarCodigo();
            string[] con;
            lock (srv.Conectados) con = srv.Conectados.ToArray();
            if (cfg.Pausado) { lblEstado.Text = "En pausa"; lblEstado.ForeColor = Paleta.AcentoTexto; }
            else if (con.Length > 0) { lblEstado.Text = "● Conectado: " + string.Join(", ", con); lblEstado.ForeColor = Paleta.Exito; }
            else { lblEstado.Text = "○ Esperando al celular"; lblEstado.ForeColor = Paleta.TintaTenue; }
            chkPausa.Checked = cfg.Pausado;
            menuPausa.Checked = cfg.Pausado;
            bandeja.Text = "El Mago — " + (cfg.Pausado ? "en pausa" : con.Length > 0 ? "conectado" : "esperando");
            var sel = lstDisp.SelectedIndex;
            lstDisp.Items.Clear();
            foreach (var d in cfg.Dispositivos.ToList().OrderByDescending(d => d.Ultima.ToUniversalTime()))
                lstDisp.Items.Add(new ItemDisp { D = d });
            if (sel >= 0 && sel < lstDisp.Items.Count) lstDisp.SelectedIndex = sel;
        }

        class ItemDisp
        {
            public Dispositivo D;
            public override string ToString() { return D.Nombre + "   · " + D.Ultima.ToLocalTime().ToString("dd/MM HH:mm"); }
        }

        void AvisarConexion()
        {
            int n;
            lock (srv.Conectados) n = srv.Conectados.Count;
            if (n > 0 && !avisado && !Visible)
            {
                avisado = true;
                bandeja.ShowBalloonTip(3000, "El Mago", "Celular conectado: lo que escribas allí aparece aquí.", ToolTipIcon.Info);
            }
            if (n == 0) avisado = false;
        }

        void CambiarPausa(bool p)
        {
            if (cfg.Pausado == p) return;
            cfg.Pausado = p;
            cfg.Guardar();
            Refrescar();
        }

        Button btnOlvidar;
        Dispositivo porOlvidar;
        readonly System.Windows.Forms.Timer relojOlvidar = new System.Windows.Forms.Timer { Interval = 4000 };

        /// <summary>Primer clic: pide confirmar en el mismo botón (4 s). Segundo clic: olvida.</summary>
        void Olvidar()
        {
            var it = lstDisp.SelectedItem as ItemDisp;
            if (it == null) { AgregarLog(DateTime.Now.ToString("HH:mm:ss") + "  Elige un celular de la lista para olvidarlo."); return; }
            if (porOlvidar == null || porOlvidar.Id != it.D.Id)
            {
                porOlvidar = it.D;
                btnOlvidar.Text = "¿Seguro?";
                btnOlvidar.BackColor = Paleta.ContenedorError; btnOlvidar.ForeColor = Paleta.SobreContenedorError; btnOlvidar.FlatAppearance.BorderColor = Paleta.Error;
                relojOlvidar.Stop(); relojOlvidar.Start();
                return;
            }
            cfg.Olvidar(porOlvidar.Id);
            AgregarLog(DateTime.Now.ToString("HH:mm:ss") + "  Olvidado: " + porOlvidar.Nombre + ". Tendrá que emparejarse otra vez con un código nuevo.");
            CancelarOlvidar();
            Refrescar();
        }

        void CancelarOlvidar()
        {
            relojOlvidar.Stop();
            porOlvidar = null;
            btnOlvidar.Text = "Olvidar";
            btnOlvidar.BackColor = Paleta.Fondo; btnOlvidar.ForeColor = Paleta.AcentoTexto; btnOlvidar.FlatAppearance.BorderColor = Paleta.BordeControl;
        }

        void Mostrar()
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!salir && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;   // la X la esconde; se sale desde el ícono del reloj
                Hide();
                return;
            }
            bandeja.Visible = false;
            srv.Detener();
            base.OnFormClosing(e);
        }
    }

    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            bool nuevo;
            using (var mutex = new Mutex(true, "Local\\ElMago-davidsant7e", out nuevo))
            {
                if (!nuevo) { MessageBox.Show("El Mago ya está abierto (ícono junto al reloj).", "El Mago"); return; }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                var cfg = Config.Cargar(Config.RutaPorDefecto());
                var srv = new Servidor(cfg);
                try { srv.Iniciar(Protocolo.PuertoTcp, Protocolo.PuertoDescubrir); }
                catch (SocketException e)
                {
                    MessageBox.Show("No se pudo abrir el puerto " + Protocolo.PuertoTcp + ": " + e.Message +
                        "\n\n¿Hay otro El Mago abierto con otro usuario?", "El Mago");
                    return;
                }

                Icon icono = SystemIcons.Application;
                try
                {
                    string ico = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "mago.ico");
                    if (File.Exists(ico)) icono = new Icon(ico);
                }
                catch { }

                var v = new Ventana(cfg, srv, icono);
                bool oculto = args.Any(a => a == "--oculto");
                if (oculto) { v.WindowState = FormWindowState.Minimized; v.ShowInTaskbar = false; v.Load += (o, e) => { v.Hide(); v.ShowInTaskbar = true; v.WindowState = FormWindowState.Normal; }; }
                Application.Run(v);
            }
        }
    }

    /// <summary>Colores de Arcanos UI según el tema de Windows (claro u oscuro) y letras con respaldo.</summary>
    static class Paleta
    {
        public static readonly bool Oscuro = WindowsOscuro();
        public static readonly Color Fondo = Oscuro ? ArcanosColores.Oscuro.Fondo : ArcanosColores.Claro.Fondo;
        public static readonly Color Superficie = Oscuro ? ArcanosColores.Oscuro.Superficie : ArcanosColores.Claro.Superficie;
        public static readonly Color SuperficieAlta = Oscuro ? ArcanosColores.Oscuro.SuperficieAlta : ArcanosColores.Claro.SuperficieAlta;
        public static readonly Color BordeControl = Oscuro ? ArcanosColores.Oscuro.BordeControl : ArcanosColores.Claro.BordeControl;
        public static readonly Color Tinta = Oscuro ? ArcanosColores.Oscuro.Tinta : ArcanosColores.Claro.Tinta;
        public static readonly Color TintaTenue = Oscuro ? ArcanosColores.Oscuro.TintaTenue : ArcanosColores.Claro.TintaTenue;
        public static readonly Color Primario = Oscuro ? ArcanosColores.Oscuro.Primario : ArcanosColores.Claro.Primario;
        public static readonly Color SobrePrimario = Oscuro ? ArcanosColores.Oscuro.SobrePrimario : ArcanosColores.Claro.SobrePrimario;
        public static readonly Color AcentoTexto = Oscuro ? ArcanosColores.Oscuro.AcentoTexto : ArcanosColores.Claro.AcentoTexto;
        public static readonly Color ContenedorAcento = Oscuro ? ArcanosColores.Oscuro.ContenedorAcento : ArcanosColores.Claro.ContenedorAcento;
        public static readonly Color SobreContenedorAcento = Oscuro ? ArcanosColores.Oscuro.SobreContenedorAcento : ArcanosColores.Claro.SobreContenedorAcento;
        public static readonly Color ContenedorError = Oscuro ? ArcanosColores.Oscuro.ContenedorError : ArcanosColores.Claro.ContenedorError;
        public static readonly Color SobreContenedorError = Oscuro ? ArcanosColores.Oscuro.SobreContenedorError : ArcanosColores.Claro.SobreContenedorError;
        public static readonly Color Error = Oscuro ? ArcanosColores.Oscuro.Error : ArcanosColores.Claro.Error;
        public static readonly Color Exito = Oscuro ? ArcanosColores.Oscuro.Exito : ArcanosColores.Claro.Exito;

        /// <summary>La letra del estilo; si su familia no está instalada (Windows 10 sin Segoe UI Variable ni Cascadia Mono), Segoe UI o Consolas.</summary>
        public static Font Fuente(ArcanosEstilo estilo)
        {
            return Fuente(estilo, estilo);
        }

        /// <summary>La familia de un estilo con el tamaño y peso de otro (p. ej. el código de emparejar, en mono y grande).</summary>
        public static Font Fuente(ArcanosEstilo familiaDe, ArcanosEstilo tamanoDe)
        {
            var respaldo = familiaDe.Familia.Contains("Mono") ? "Consolas" : "Segoe UI";
            var familia = Instalada(familiaDe.Familia) ? familiaDe.Familia : respaldo;
            return new Font(familia, tamanoDe.TamanoPt, tamanoDe.Negrita ? FontStyle.Bold : FontStyle.Regular);
        }

        static bool Instalada(string familia)
        {
            try { using (new FontFamily(familia)) return true; }
            catch (ArgumentException) { return false; }
        }

        static bool WindowsOscuro()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    var v = k == null ? null : k.GetValue("AppsUseLightTheme");
                    return v is int && (int)v == 0;
                }
            }
            catch (Exception) { return false; }
        }
    }
}
