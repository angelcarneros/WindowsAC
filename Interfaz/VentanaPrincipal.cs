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

            Text = "WindowsAC" + (Sistema.Simulacion ? "  ·  modo simulación" : "");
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
            pildora.Text = Sistema.Simulacion ? "Modo simulación" : admin ? "Sistema listo" : "Sin permisos de administrador";
            pildora.Color = Sistema.Simulacion ? Tema.Acento : admin ? Tema.Exito : Tema.Aviso;
            pildora.Margin = new Padding(12, 8, 0, 0);
            cabecera.Controls.Add(titulo, 0, 0);
            cabecera.Controls.Add(pildora, 1, 0);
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
            lblEstado.Text = "Listo";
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
            Label lema = Tema.Etiqueta("Limpia · Optimiza · Deshace", Tema.Pequena, Tema.TextoTenue);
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
            Seccion("panel", "Panel", Tema.IcoInicio, new PaginaPanel());
            Encabezado("LIMPIEZA");
            Seccion("limpieza", "Limpieza", Tema.IcoBorrar, new PaginaLimpieza());
            Seccion("restos", "Restos de programas", Tema.IcoCarpeta, new PaginaRestos());
            Seccion("registro", "Registro de Windows", Tema.IcoCodigo, new PaginaRegistroWin());
            Seccion("apps", "Aplicaciones", Tema.IcoApps, new PaginaApps());
            Encabezado("OPTIMIZACIÓN");
            Seccion("privacidad", "Privacidad", Tema.IcoCandado, new PaginaAjustes(Catalogo.Privacidad, "Privacidad",
                "Que Windows comparta lo mínimo: telemetría, anuncios, IA y permisos. Cada interruptor se puede deshacer.", true));
            Seccion("rendimiento", "Rendimiento", Tema.IcoVelocidad, new PaginaAjustes(Catalogo.Rendimiento, "Rendimiento",
                "Ajustes para que Windows vaya más fluido y responda más rápido.", false));
            Seccion("sistema", "Sistema", Tema.IcoAjustes, new PaginaAjustes(Catalogo.SistemaCat, "Sistema",
                "Windows Update, almacenamiento, arranque, controladores, teclado y ratón.", false));
            Seccion("personalizacion", "Personalización", Tema.IcoPincel, new PaginaAjustes(Catalogo.Personalizacion, "Personalización",
                "Explorador de archivos, barra de tareas, menú Inicio y apariencia.", false));
            Encabezado("HERRAMIENTAS");
            Seccion("inicio", "Programas de inicio", Tema.IcoEncendido, new PaginaInicio());
            Seccion("tareas", "Tareas programadas", Tema.IcoReloj, new PaginaTareas());
            Seccion("reparar", "Reparar Windows", Tema.IcoReparar, new PaginaReparar());
            Seccion("historial", "Historial", Tema.IcoHistorial, new PaginaHistorial());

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
            swPunto.Fijar(true);
            swPunto.CambioEstado += delegate
            {
                PuntoRestauracion.Activado = swPunto.Marcado;
                Registro.Info("Punto de restauración automático: " + (swPunto.Marcado ? "activado" : "desactivado"));
            };
            Label lp1 = Tema.Etiqueta("Punto de restauración", Tema.Normal, Tema.Texto);
            lp1.Location = new Point(70, 14);
            Label lp2 = Tema.Etiqueta("antes del primer cambio", Tema.Pequena, Tema.TextoTenue);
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
                    MessageBox.Show(this, "WindowsAC no se está ejecutando como administrador, así que no podrá aplicar cambios.\n" +
                                          "Ciérrala y ábrela con «Ejecutar como administrador».",
                        "WindowsAC", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };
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
            v.lblEstado.Text = string.IsNullOrEmpty(texto) ? "Listo" : texto;
        }
    }
}
