using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using WindowsAC.Nucleo;

namespace WindowsAC.Interfaz
{
    public class VentanaPrincipal : Form
    {
        private static VentanaPrincipal instancia;

        private readonly Panel barra = new Panel();
        private readonly Panel menu = new Panel();
        private readonly Panel zonaPaginas = new Panel();
        private readonly Label titulo = new Label();
        private readonly Label subtitulo = new Label();
        private readonly Label lblEstado = new Label();
        private readonly Label lblPorcentaje = new Label();
        private readonly BarraProgreso barraProgreso = new BarraProgreso();
        private int bloqueos;
        private readonly Pildora pildora = new Pildora();
        private readonly Dictionary<string, KeyValuePair<ElementoMenu, Pagina>> secciones =
            new Dictionary<string, KeyValuePair<ElementoMenu, Pagina>>(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> orden = new List<string>();
        private int y;

        public VentanaPrincipal(string paginaInicial)
        {
            instancia = this;
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;

            Text = "WindowsAC" + (Sistema.Simulacion ? L.T("  ·  modo simulación", "  ·  simulation mode") : "");
            Size = new Size(1260, 820);
            MinimumSize = new Size(1100, 700);
            StartPosition = FormStartPosition.CenterScreen;
            Font = Tema.Normal;
            BackColor = Tema.Fondo;
            ForeColor = Tema.Texto;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { }

            // ---------------- contenido ----------------
            Panel contenido = new Panel();
            contenido.Dock = DockStyle.Fill;
            contenido.Padding = new Padding(30, 22, 30, 8);
            contenido.BackColor = Tema.Fondo;

            TableLayoutPanel cabecera = new TableLayoutPanel();
            cabecera.Dock = DockStyle.Top;
            cabecera.Height = 84;
            cabecera.ColumnCount = 2;
            cabecera.RowCount = 2;
            cabecera.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            cabecera.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            cabecera.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            cabecera.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            titulo.Font = Tema.Titulo;
            titulo.ForeColor = Tema.Texto;
            titulo.AutoSize = true;
            titulo.Margin = new Padding(0, 0, 0, 2);
            subtitulo.ForeColor = Tema.TextoSuave;
            subtitulo.AutoSize = false;
            subtitulo.AutoEllipsis = true;
            subtitulo.Dock = DockStyle.Fill;
            subtitulo.Margin = new Padding(2, 0, 0, 0);
            bool admin = Sistema.EsAdministrador();
            pildora.Text = Sistema.Simulacion ? L.T("Modo simulación", "Simulation mode") : admin ? L.T("Sistema listo", "System ready") : L.T("Sin permisos de administrador", "No administrator rights");
            pildora.Color = Sistema.Simulacion ? Tema.Acento : admin ? Tema.Exito : Tema.Aviso;
            pildora.Margin = new Padding(12, 2, 0, 0);
            // Idioma: inglés (principal) o español. Al cambiarlo la ventana se vuelve a abrir en la misma sección.
            Segmentado idioma = new Segmentado("English", "Español");
            idioma.Seleccion = L.Ingles ? 0 : 1;
            idioma.Size = new Size(168, 28);
            idioma.Margin = new Padding(0, 0, 0, 0);
            idioma.Cambio += delegate { CambiarIdioma(idioma.Seleccion == 0, idioma); };
            selectorIdioma = idioma;
            FlowLayoutPanel derecha = new FlowLayoutPanel();
            derecha.AutoSize = true;
            derecha.WrapContents = false;
            derecha.BackColor = Tema.Fondo;
            derecha.Margin = new Padding(12, 6, 0, 0);
            derecha.Controls.Add(idioma);
            derecha.Controls.Add(pildora);
            cabecera.Controls.Add(titulo, 0, 0);
            cabecera.Controls.Add(derecha, 1, 0);
            cabecera.Controls.Add(subtitulo, 0, 1);
            cabecera.SetColumnSpan(subtitulo, 2);

            zonaPaginas.Dock = DockStyle.Fill;
            zonaPaginas.BackColor = Tema.Fondo;

            // Pie: estado a la izquierda y barra de progreso a la derecha mientras se trabaja.
            Panel pieContenido = new Panel();
            pieContenido.Dock = DockStyle.Bottom;
            pieContenido.Height = 30;
            pieContenido.BackColor = Tema.Fondo;
            lblEstado.Dock = DockStyle.Fill;
            lblEstado.Font = Tema.Pequena;
            lblEstado.ForeColor = Tema.TextoTenue;
            lblEstado.TextAlign = ContentAlignment.MiddleLeft;
            lblEstado.AutoEllipsis = true;
            lblEstado.Text = L.T("Listo", "Ready");
            Panel huecoBarra = new Panel();
            huecoBarra.Dock = DockStyle.Right;
            huecoBarra.Width = 260;
            huecoBarra.Padding = new Padding(16, 12, 0, 12);
            huecoBarra.BackColor = Tema.Fondo;
            barraProgreso.Dock = DockStyle.Fill;
            barraProgreso.Visible = false;
            huecoBarra.Controls.Add(barraProgreso);
            lblPorcentaje.Dock = DockStyle.Right;
            lblPorcentaje.Width = 48;
            lblPorcentaje.Font = Tema.Pequena;
            lblPorcentaje.ForeColor = Tema.TextoSuave;
            lblPorcentaje.TextAlign = ContentAlignment.MiddleRight;
            pieContenido.Controls.Add(lblEstado);
            pieContenido.Controls.Add(huecoBarra);
            pieContenido.Controls.Add(lblPorcentaje);

            contenido.Controls.Add(zonaPaginas);
            contenido.Controls.Add(pieContenido);
            contenido.Controls.Add(cabecera);

            // ---------------- barra lateral ----------------
            barra.Dock = DockStyle.Left;
            barra.Width = 240;
            barra.BackColor = Tema.Barra;
            barra.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Tema.Borde)) e.Graphics.DrawLine(p, barra.Width - 1, 0, barra.Width - 1, barra.Height);
            };

            Panel marca = new Panel();
            marca.Dock = DockStyle.Top;
            marca.Height = 78;
            marca.BackColor = Tema.Barra;
            Logo logo = new Logo();
            logo.Location = new Point(22, 22);
            logo.Size = new Size(36, 36);
            Label nombre = Tema.Etiqueta("WindowsAC", Tema.Marca, Tema.Texto);
            nombre.Location = new Point(68, 18);
            Label lema = Tema.Etiqueta(L.T("Limpia · Optimiza · Deshace", "Clean · Optimize · Undo"), Tema.Pequena, Tema.TextoTenue);
            lema.Location = new Point(69, 42);
            marca.Controls.Add(logo);
            marca.Controls.Add(nombre);
            marca.Controls.Add(lema);

            menu.Dock = DockStyle.Fill;
            menu.AutoScroll = true;
            menu.BackColor = Tema.Barra;
            menu.HandleCreated += delegate { Tema.ModoOscuro(menu.Handle); };

            y = 6;
            Encabezado("GENERAL");
            Seccion("panel", L.T("Panel", "Dashboard"), Tema.IcoInicio, new PaginaPanel());
            Encabezado(L.T("LIMPIEZA", "CLEANUP"));
            Seccion("limpieza", L.T("Limpieza", "Cleanup"), Tema.IcoBorrar, new PaginaLimpieza());
            Seccion("restos", L.T("Restos de programas", "Leftover folders"), Tema.IcoCarpeta, new PaginaRestos());
            Seccion("registro", L.T("Registro de Windows", "Windows Registry"), Tema.IcoCodigo, new PaginaRegistroWin());
            Seccion("apps", L.T("Aplicaciones", "Apps"), Tema.IcoApps, new PaginaApps());
            Encabezado(L.T("OPTIMIZACIÓN", "OPTIMIZATION"));
            Seccion("privacidad", L.T("Privacidad", "Privacy"), Tema.IcoCandado, new PaginaAjustes(Catalogo.Privacidad, L.T("Privacidad", "Privacy"),
                L.T("Que Windows comparta lo mínimo: telemetría, anuncios, IA y permisos. Cada interruptor se puede deshacer.", "Make Windows share as little as possible: telemetry, ads, AI and permissions. Every switch can be undone."), true));
            Seccion("rendimiento", L.T("Rendimiento", "Performance"), Tema.IcoVelocidad, new PaginaAjustes(Catalogo.Rendimiento, L.T("Rendimiento", "Performance"),
                L.T("Ajustes para que Windows vaya más fluido y responda más rápido.", "Tweaks to make Windows smoother and more responsive."), false));
            Seccion("sistema", L.T("Sistema", "System"), Tema.IcoAjustes, new PaginaAjustes(Catalogo.SistemaCat, L.T("Sistema", "System"),
                L.T("Windows Update, almacenamiento, arranque, controladores, teclado y ratón.", "Windows Update, storage, startup, drivers, keyboard and mouse."), false));
            Seccion("personalizacion", L.T("Personalización", "Personalization"), Tema.IcoPincel, new PaginaAjustes(Catalogo.Personalizacion, L.T("Personalización", "Personalization"),
                L.T("Explorador de archivos, barra de tareas, menú Inicio y apariencia.", "File Explorer, taskbar, Start menu and appearance."), false));
            Encabezado(L.T("HERRAMIENTAS", "TOOLS"));
            Seccion("inicio", L.T("Programas de inicio", "Startup apps"), Tema.IcoEncendido, new PaginaInicio());
            Seccion("tareas", L.T("Tareas programadas", "Scheduled tasks"), Tema.IcoReloj, new PaginaTareas());
            Seccion("reparar", L.T("Reparar Windows", "Repair Windows"), Tema.IcoReparar, new PaginaReparar());
            Seccion("historial", L.T("Historial", "History"), Tema.IcoHistorial, new PaginaHistorial());

            // Pie de la barra: punto de restauración.
            Panel pie = new Panel();
            pie.Dock = DockStyle.Bottom;
            pie.Height = 70;
            pie.BackColor = Tema.Barra;
            pie.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Tema.Borde)) e.Graphics.DrawLine(p, 16, 0, pie.Width - 17, 0);
            };
            Interruptor swPunto = new Interruptor();
            swPunto.Location = new Point(22, 22);
            swPunto.Size = new Size(38, 20);
            swPunto.Fijar(PuntoRestauracion.Activado);
            swPunto.CambioEstado += delegate
            {
                PuntoRestauracion.Activado = swPunto.Marcado;
                Registro.Info(L.T("Punto de restauración automático: ", "Automatic restore point: ") + (swPunto.Marcado ? L.T("activado", "on") : L.T("desactivado", "off")));
            };
            Label lp1 = Tema.Etiqueta(L.T("Punto de restauración", "Restore point"), Tema.Normal, Tema.Texto);
            lp1.Location = new Point(70, 14);
            Label lp2 = Tema.Etiqueta(L.T("antes del primer cambio", "before the first change"), Tema.Pequena, Tema.TextoTenue);
            lp2.Location = new Point(70, 34);
            pie.Controls.Add(swPunto);
            pie.Controls.Add(lp1);
            pie.Controls.Add(lp2);

            barra.Controls.Add(menu);
            barra.Controls.Add(pie);
            barra.Controls.Add(marca);

            Controls.Add(contenido);
            Controls.Add(barra);

            ResumeLayout(false);
            PerformLayout();

            string inicial = paginaInicial != null && secciones.ContainsKey(paginaInicial) ? paginaInicial : "panel";
            Load += delegate
            {
                Navegar(inicial);
                if (!admin && !Sistema.Simulacion)
                {
                    MessageBox.Show(this, L.T("WindowsAC no se está ejecutando como administrador, así que no podrá aplicar cambios.\n" +
                                          "Ciérrala y ábrela con «Ejecutar como administrador».",
                                          "WindowsAC is not running as administrator, so it cannot apply changes.\n" +
                                          "Close it and open it with \"Run as administrator\"."),
                        "WindowsAC", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };
        }

        /// <summary>Si no es null, al cerrarse la ventana se vuelve a abrir en esta sección (cambio de idioma).</summary>
        public string ReabrirEn;
        public Rectangle LimitesAlCerrar;
        public FormWindowState EstadoAlCerrar;
        private Segmentado selectorIdioma;
        private string seccionActual = "panel";

        private void CambiarIdioma(bool ingles, Segmentado selector)
        {
            if (ingles == L.Ingles) return;
            if (bloqueos > 0)
            {
                selector.Seleccion = L.Ingles ? 0 : 1;
                return;
            }
            L.Guardar(ingles);
            Catalogo.Reiniciar();
            Registro.Info(L.T("Idioma cambiado a español.", "Language changed to English."));
            ReabrirEn = seccionActual;
            EstadoAlCerrar = WindowState == FormWindowState.Minimized ? FormWindowState.Normal : WindowState;
            LimitesAlCerrar = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            Close();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Tema.TituloOscuro(this);
        }

        private void Encabezado(string texto)
        {
            Label l = Tema.Etiqueta(texto, Tema.Mini, Tema.Hex("#8B7FB8"));
            l.Location = new Point(26, y + 12);
            menu.Controls.Add(l);
            y += 34;
        }

        private void Seccion(string clave, string texto, string icono, Pagina pagina)
        {
            ElementoMenu b = new ElementoMenu(texto, icono);
            b.Location = new Point(0, y);
            b.Size = new Size(240, 36);
            b.Click += delegate { Navegar(clave); };
            menu.Controls.Add(b);
            y += 37;

            pagina.Visible = false;
            zonaPaginas.Controls.Add(pagina);
            secciones[clave] = new KeyValuePair<ElementoMenu, Pagina>(b, pagina);
            orden.Add(clave);
        }

        /// <summary>Muestra una sección y devuelve su página.</summary>
        public static Pagina Navegar(string clave)
        {
            VentanaPrincipal v = instancia;
            KeyValuePair<ElementoMenu, Pagina> destino;
            if (v == null || !v.secciones.TryGetValue(clave, out destino)) return null;
            v.SuspendLayout();
            foreach (KeyValuePair<ElementoMenu, Pagina> s in v.secciones.Values)
            {
                bool esta = s.Key == destino.Key;
                s.Key.Activo = esta;
                s.Value.Visible = esta;
            }
            v.seccionActual = clave;
            v.titulo.Text = destino.Value.Titulo;
            v.subtitulo.Text = destino.Value.Subtitulo;
            v.ResumeLayout(true);
            destino.Value.Mostrar();
            return destino.Value;
        }

        /// <summary>Devuelve la página de una sección sin mostrarla.</summary>
        public static Pagina Obtener(string clave)
        {
            VentanaPrincipal v = instancia;
            KeyValuePair<ElementoMenu, Pagina> s;
            return v != null && v.secciones.TryGetValue(clave, out s) ? s.Value : null;
        }

        /// <summary>
        /// Hay un trabajo en marcha: se bloquea el menú lateral (para no lanzar otra acción desde otra sección)
        /// y se muestra la barra de progreso. Cada Bloquear necesita su Desbloquear.
        /// </summary>
        public static void Bloquear()
        {
            VentanaPrincipal v = instancia;
            if (v == null || v.IsDisposed) return;
            v.bloqueos++;
            if (v.bloqueos > 1) return;
            v.menu.Enabled = false;
            if (v.selectorIdioma != null) v.selectorIdioma.Enabled = false;
            v.UseWaitCursor = true;
            v.barraProgreso.Valor = 0;
            v.barraProgreso.Indeterminada = true;
            v.barraProgreso.Visible = true;
            v.lblPorcentaje.Text = "";
        }

        public static void Desbloquear()
        {
            VentanaPrincipal v = instancia;
            if (v == null || v.IsDisposed || v.bloqueos == 0) return;
            v.bloqueos--;
            if (v.bloqueos > 0) return;
            v.menu.Enabled = true;
            if (v.selectorIdioma != null) v.selectorIdioma.Enabled = true;
            v.UseWaitCursor = false;
            v.barraProgreso.Indeterminada = false;
            v.barraProgreso.Visible = false;
            v.lblPorcentaje.Text = "";
        }

        /// <summary>True mientras hay algún trabajo en marcha.</summary>
        public static bool Bloqueada
        {
            get { return instancia != null && instancia.bloqueos > 0; }
        }

        /// <summary>Progreso conocido: hechos de total. Se puede llamar desde cualquier hilo.</summary>
        public static void Progreso(int hechos, int total)
        {
            VentanaPrincipal v = instancia;
            if (v == null || v.IsDisposed) return;
            if (v.InvokeRequired)
            {
                v.BeginInvoke(new Action<int, int>(Progreso), hechos, total);
                return;
            }
            if (v.bloqueos == 0 || total <= 0) return;
            float f = Math.Max(0f, Math.Min(1f, (float)hechos / total));
            v.barraProgreso.Indeterminada = false;
            v.barraProgreso.Valor = f;
            v.lblPorcentaje.Text = (int)Math.Round(f * 100) + " %";
        }

        public static void Estado(string texto)
        {
            VentanaPrincipal v = instancia;
            if (v == null || v.IsDisposed) return;
            if (v.InvokeRequired)
            {
                v.BeginInvoke(new Action<string>(Estado), texto);
                return;
            }
            v.lblEstado.Text = string.IsNullOrEmpty(texto) ? L.T("Listo", "Ready") : texto;
        }
    }
}
