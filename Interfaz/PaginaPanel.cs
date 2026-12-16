using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using WindowsAC.Nucleo;

namespace WindowsAC.Interfaz
{
    /// <summary>Panel principal: resumen del equipo, análisis y accesos rápidos.</summary>
    public class PaginaPanel : Pagina
    {
        private InfoEquipo equipo;
        private Dictionary<string, int[]> ajustes;
        private ResultadoAnalisis analisis;

        // Tarjetas de cifras
        private Label vDisco, sDisco, vBasura, sBasura, vRam, sRam, vAjustes, sAjustes;
        private BarraProgreso bDisco, bRam, bAjustes;

        // Estado del sistema
        private Pildora pEstado;
        private BarraProgreso bSalud;
        private Label lPuntos, lUltimo;
        private FlowLayoutPanel comprobaciones;

        // Tu equipo
        private TableLayoutPanel datosEquipo;

        // Resumen de ajustes
        private readonly Dictionary<string, Label[]> resumenCat = new Dictionary<string, Label[]>();
        private readonly Dictionary<string, BarraProgreso> barrasCat = new Dictionary<string, BarraProgreso>();

        private BotonAC btnAnalizar;

        private static string SinAnalizar { get { return L.T("Sin analizar", "Not scanned"); } }

        public PaginaPanel()
        {
            int h = DateTime.Now.Hour;
            Titulo = L.Ingles ? (h < 5 ? "Good evening." : h < 12 ? "Good morning." : h < 18 ? "Good afternoon." : "Good evening.")
                           : (h < 6 ? "Buenas noches." : h < 13 ? "Buenos días." : h < 21 ? "Buenas tardes." : "Buenas noches.");
            Subtitulo = L.T("Así está tu equipo. Analiza, revisa y aplica: todo lo que cambie WindowsAC se puede deshacer.", "Here is how your PC is doing. Scan, review and apply: everything WindowsAC changes can be undone.");

            Panel desplazable = new Panel();
            desplazable.Dock = DockStyle.Fill;
            desplazable.AutoScroll = true;
            desplazable.BackColor = Tema.Fondo;
            desplazable.HandleCreated += delegate { Tema.ModoOscuro(desplazable.Handle); };

            // Las filas se añaden en orden inverso porque se apilan con Dock=Top.
            List<Control> filas = new List<Control>();
            filas.Add(FilaCifras());
            filas.Add(Hueco(14));
            filas.Add(FilaAnalizar());
            filas.Add(Hueco(14));
            filas.Add(FilaEstado());
            filas.Add(Titular(L.T("Tus ajustes", "Your tweaks")));
            filas.Add(FilaAjustes());
            filas.Add(Titular(L.T("Acciones rápidas", "Quick actions")));
            filas.Add(FilaAcciones());
            filas.Add(Hueco(10));
            for (int i = filas.Count - 1; i >= 0; i--) desplazable.Controls.Add(filas[i]);

            Controls.Add(desplazable);
        }

        protected override void AlMostrarPrimeraVez()
        {
            CargarRapido();
        }

        // =================================================================== Construcción

        private static Control Hueco(int alto)
        {
            Panel p = new Panel();
            p.Dock = DockStyle.Top;
            p.Height = alto;
            p.BackColor = Tema.Fondo;
            return p;
        }

        private static Control Titular(string texto)
        {
            Label l = Tema.Etiqueta(texto, Tema.Subtitulo, Tema.Texto);
            l.AutoSize = false;
            l.Dock = DockStyle.Top;
            l.Height = 44;
            l.TextAlign = ContentAlignment.BottomLeft;
            l.Padding = new Padding(0, 0, 0, 8);
            return l;
        }

        private static TableLayoutPanel Rejilla(int columnas, int alto)
        {
            TableLayoutPanel t = new TableLayoutPanel();
            t.Dock = DockStyle.Top;
            t.Height = alto;
            t.ColumnCount = columnas;
            t.RowCount = 1;
            t.BackColor = Tema.Fondo;
            for (int i = 0; i < columnas; i++) t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / columnas));
            t.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            t.Margin = Padding.Empty;
            return t;
        }

        private static Tarjeta NuevaTarjeta(bool ultima)
        {
            Tarjeta t = new Tarjeta();
            t.Dock = DockStyle.Fill;
            t.Margin = new Padding(0, 0, ultima ? 0 : 12, 0);
            t.Padding = new Padding(18, 16, 18, 14);
            return t;
        }

        private static TableLayoutPanel Pila(Control padre)
        {
            TableLayoutPanel p = new TableLayoutPanel();
            p.Dock = DockStyle.Fill;
            p.ColumnCount = 1;
            p.BackColor = Color.Transparent;
            p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            padre.Controls.Add(p);
            return p;
        }

        private static Label Fila(TableLayoutPanel pila, string texto, Font f, Color c)
        {
            Label l = Tema.Etiqueta(texto, f, c);
            l.Margin = new Padding(0, 0, 0, 2);
            l.AutoEllipsis = true;
            l.AutoSize = true;
            pila.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            pila.Controls.Add(l);
            return l;
        }

        private static BarraProgreso Barra(TableLayoutPanel pila)
        {
            BarraProgreso b = new BarraProgreso();
            b.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            b.Height = 6;
            b.Margin = new Padding(0, 8, 0, 0);
            pila.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            pila.Controls.Add(b);
            return b;
        }

        private Control FilaCifras()
        {
            TableLayoutPanel r = Rejilla(4, 138);
            Tarjeta t;
            TableLayoutPanel p;

            t = NuevaTarjeta(false); p = Pila(t);
            Fila(p, Tema.IcoDisco, Tema.IconosGrandes, Tema.Acento);
            vDisco = Fila(p, "—", Tema.Cifra, Tema.Texto);
            sDisco = Fila(p, L.T("Espacio libre", "Free space"), Tema.Pequena, Tema.TextoSuave);
            bDisco = Barra(p);
            r.Controls.Add(t, 0, 0);

            t = NuevaTarjeta(false); p = Pila(t);
            Fila(p, Tema.IcoBorrar, Tema.IconosGrandes, Tema.Exito);
            vBasura = Fila(p, "—", Tema.Cifra, Tema.Texto);
            sBasura = Fila(p, L.T("Limpieza posible · analiza para calcular", "Junk to clean · scan to calculate"), Tema.Pequena, Tema.TextoSuave);
            Clicable(t, "limpieza");
            r.Controls.Add(t, 1, 0);

            t = NuevaTarjeta(false); p = Pila(t);
            Fila(p, Tema.IcoMemoria, Tema.IconosGrandes, Tema.Hex("#60A5FA"));
            vRam = Fila(p, "—", Tema.Cifra, Tema.Texto);
            sRam = Fila(p, L.T("Memoria", "Memory"), Tema.Pequena, Tema.TextoSuave);
            bRam = Barra(p);
            r.Controls.Add(t, 2, 0);

            t = NuevaTarjeta(true); p = Pila(t);
            Fila(p, Tema.IcoEscudo, Tema.IconosGrandes, Tema.Aviso);
            vAjustes = Fila(p, "—", Tema.Cifra, Tema.Texto);
            sAjustes = Fila(p, L.T("Ajustes aplicados", "Tweaks applied"), Tema.Pequena, Tema.TextoSuave);
            bAjustes = Barra(p);
            r.Controls.Add(t, 3, 0);
            return r;
        }

        private Control FilaAnalizar()
        {
            Panel p = new Panel();
            p.Dock = DockStyle.Top;
            p.Height = 58;
            p.BackColor = Tema.Fondo;
            btnAnalizar = new BotonAC(L.T("Iniciar análisis del sistema", "Start system scan"), EstiloBoton.Grande);
            btnAnalizar.Icono = Tema.IcoBuscar;
            btnAnalizar.AutoSize = false;
            btnAnalizar.Dock = DockStyle.Fill;
            btnAnalizar.Margin = Padding.Empty;
            btnAnalizar.Click += delegate { Analizar(); };
            p.Controls.Add(btnAnalizar);
            return p;
        }

        private Control FilaEstado()
        {
            TableLayoutPanel r = Rejilla(2, 300);
            r.ColumnStyles[0].Width = 56;
            r.ColumnStyles[1].Width = 44;

            // ---- Estado del sistema ----
            Tarjeta t = NuevaTarjeta(false);
            TableLayoutPanel p = Pila(t);
            TableLayoutPanel cab = new TableLayoutPanel();
            cab.ColumnCount = 2;
            cab.AutoSize = true;
            cab.Dock = DockStyle.Top;
            cab.BackColor = Color.Transparent;
            cab.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            cab.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            Label tit = Tema.Etiqueta(L.T("Estado del sistema", "System status"), Tema.Subtitulo, Tema.Texto);
            pEstado = new Pildora();
            pEstado.Text = SinAnalizar;
            pEstado.Color = Tema.TextoSuave;
            pEstado.Anchor = AnchorStyles.Right;
            cab.Controls.Add(tit, 0, 0);
            cab.Controls.Add(pEstado, 1, 0);
            p.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            p.Controls.Add(cab);

            TableLayoutPanel punt = new TableLayoutPanel();
            punt.ColumnCount = 2;
            punt.AutoSize = true;
            punt.Dock = DockStyle.Top;
            punt.BackColor = Color.Transparent;
            punt.Margin = new Padding(0, 12, 0, 0);
            punt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            punt.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bSalud = new BarraProgreso();
            bSalud.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            bSalud.Height = 8;
            bSalud.Margin = new Padding(0, 6, 12, 0);
            lPuntos = Tema.Etiqueta("—", Tema.Negrita, Tema.Texto);
            punt.Controls.Add(bSalud, 0, 0);
            punt.Controls.Add(lPuntos, 1, 0);
            p.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            p.Controls.Add(punt);

            lUltimo = Fila(p, L.T("Último análisis: nunca", "Last scan: never"), Tema.Pequena, Tema.TextoTenue);
            lUltimo.Margin = new Padding(0, 6, 0, 8);

            comprobaciones = new FlowLayoutPanel();
            comprobaciones.FlowDirection = FlowDirection.TopDown;
            comprobaciones.WrapContents = false;
            comprobaciones.Dock = DockStyle.Fill;
            comprobaciones.AutoScroll = true;
            comprobaciones.BackColor = Tema.Superficie;
            comprobaciones.HandleCreated += delegate { Tema.ModoOscuro(comprobaciones.Handle); };
            comprobaciones.Resize += delegate
            {
                foreach (Control c in comprobaciones.Controls) c.Width = Math.Max(200, comprobaciones.ClientSize.Width - 6);
            };
            p.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            p.Controls.Add(comprobaciones);
            r.Controls.Add(t, 0, 0);

            // ---- Tu equipo ----
            Tarjeta te = NuevaTarjeta(true);
            TableLayoutPanel pe = Pila(te);
            Fila(pe, L.T("Tu equipo", "Your PC"), Tema.Subtitulo, Tema.Texto).Margin = new Padding(0, 0, 0, 10);
            datosEquipo = new TableLayoutPanel();
            datosEquipo.ColumnCount = 2;
            datosEquipo.Dock = DockStyle.Fill;
            datosEquipo.BackColor = Color.Transparent;
            datosEquipo.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            datosEquipo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            pe.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            pe.Controls.Add(datosEquipo);
            r.Controls.Add(te, 1, 0);
            return r;
        }

        private Control FilaAjustes()
        {
            TableLayoutPanel r = Rejilla(4, 122);
            for (int i = 0; i < Catalogo.Categorias.Length; i++)
            {
                string cat = Catalogo.Categorias[i];
                Tarjeta t = NuevaTarjeta(i == Catalogo.Categorias.Length - 1);
                TableLayoutPanel p = Pila(t);
                Label nombre = Fila(p, Catalogo.NombreCategoria(cat), Tema.Negrita, Tema.Texto);
                Label cifra = Fila(p, "—", Tema.Pequena, Tema.TextoSuave);
                barrasCat[cat] = Barra(p);
                Label pend = Fila(p, "", Tema.Pequena, Tema.TextoTenue);
                pend.Margin = new Padding(0, 8, 0, 0);
                resumenCat[cat] = new[] { nombre, cifra, pend };
                Clicable(t, cat);
                r.Controls.Add(t, i, 0);
            }
            return r;
        }

        private Control FilaAcciones()
        {
            TableLayoutPanel r = Rejilla(4, 112);
            Accion(r, 0, Tema.IcoCandado, L.T("Privacidad total", "Full privacy"), L.T("Marca todos los ajustes de privacidad para revisarlos y aplicarlos.", "Selects every privacy tweak so you can review and apply them."), delegate
            {
                PaginaAjustes p = VentanaPrincipal.Navegar("privacidad") as PaginaAjustes;
                if (p != null) p.Preseleccionar(true);
            });
            Accion(r, 1, Tema.IcoVelocidad, L.T("Optimizar rendimiento", "Boost performance"), L.T("Marca los ajustes de rendimiento recomendados.", "Selects the recommended performance tweaks."), delegate
            {
                PaginaAjustes p = VentanaPrincipal.Navegar("rendimiento") as PaginaAjustes;
                if (p != null) p.Preseleccionar(false);
            });
            Accion(r, 2, Tema.IcoBorrar, L.T("Liberar espacio", "Free up space"), L.T("Temporales, cachés de navegadores y de sombreadores.", "Temporary files, browser caches and shader caches."), delegate { VentanaPrincipal.Navegar("limpieza"); });
            Accion(r, 3, Tema.IcoReparar, L.T("Reparar Windows", "Repair Windows"), L.T("DISM y SFC con la salida en directo.", "DISM and SFC with live output."), delegate { VentanaPrincipal.Navegar("reparar"); });
            return r;
        }

        private void Accion(TableLayoutPanel r, int col, string icono, string titulo, string desc, EventHandler alPulsar)
        {
            Tarjeta t = NuevaTarjeta(col == 3);
            TableLayoutPanel p = Pila(t);
            Label ico = Fila(p, icono, Tema.IconosGrandes, Tema.Acento);
            ico.Margin = new Padding(0, 0, 0, 6);
            Fila(p, titulo, Tema.Negrita, Tema.Texto);
            Label d = Fila(p, desc, Tema.Pequena, Tema.TextoSuave);
            d.AutoSize = false;
            d.Dock = DockStyle.Fill;
            p.RowStyles[p.RowStyles.Count - 1] = new RowStyle(SizeType.Percent, 100);
            Clicable(t, alPulsar);
            r.Controls.Add(t, col, 0);
        }

        private void Clicable(Tarjeta t, string clave)
        {
            Clicable(t, delegate { VentanaPrincipal.Navegar(clave); });
        }

        private static void Clicable(Tarjeta t, EventHandler alPulsar)
        {
            t.Cursor = Cursors.Hand;
            Action<Control> enganchar = null;
            enganchar = delegate(Control c)
            {
                c.Click += alPulsar;
                c.MouseEnter += delegate { t.Resaltada = true; };
                c.MouseLeave += delegate
                {
                    if (!t.ClientRectangle.Contains(t.PointToClient(Cursor.Position))) t.Resaltada = false;
                };
                c.Cursor = Cursors.Hand;
                foreach (Control h in c.Controls) enganchar(h);
            };
            enganchar(t);
        }

        // =================================================================== Datos

        private async void CargarRapido()
        {
            InfoEquipo eq = null;
            Dictionary<string, int[]> aj = null;
            await Trabajar(L.T("Leyendo el estado del equipo…", "Reading your PC status…"), delegate
            {
                eq = InfoEquipo.Leer();
                aj = ResultadoAnalisis.EstadoAjustes();
            });
            if (eq == null) return;
            equipo = eq;
            ajustes = aj;
            Pintar();
        }

        private async void Analizar()
        {
            ResultadoAnalisis r = null;
            InfoEquipo eq = null;
            btnAnalizar.Text = L.T("Analizando…", "Scanning…");
            bool ok = await Trabajar(L.T("Analizando el sistema…", "Scanning the system…"), delegate
            {
                eq = InfoEquipo.Leer();
                int paso = 0;
                r = ResultadoAnalisis.Ejecutar(delegate(string s) { Progreso(paso++, 5); Estado(s); });
            });
            btnAnalizar.Text = L.T("Volver a analizar", "Scan again");
            if (!ok) return;
            equipo = eq;
            analisis = r;
            ajustes = r.Ajustes;
            Pintar();
        }

        /// <summary>Lo llaman otras páginas tras aplicar cambios para refrescar las cifras.</summary>
        public void Refrescar()
        {
            if (equipo != null) CargarRapido();
        }

        private void Pintar()
        {
            InfoEquipo eq = equipo;

            // ---- cifras ----
            if (eq.DiscoTotal > 0)
            {
                double usado = 1 - (double)eq.DiscoLibre / eq.DiscoTotal;
                vDisco.Text = Sistema.FormatearTamano(eq.DiscoLibre);
                sDisco.Text = L.T("Libres en " + eq.Unidad + " de " + Sistema.FormatearTamano(eq.DiscoTotal), "Free on " + eq.Unidad + " of " + Sistema.FormatearTamano(eq.DiscoTotal));
                bDisco.Valor = (float)usado;
                bDisco.Color = usado > 0.9 ? Tema.Peligro : usado > 0.8 ? Tema.Aviso : Tema.Acento;
            }
            if (eq.RamTotal > 0)
            {
                double uso = 1 - (double)eq.RamLibre / eq.RamTotal;
                vRam.Text = Sistema.FormatearTamano(eq.RamTotal);
                sRam.Text = L.T("Memoria · " + (int)(uso * 100) + " % en uso", "Memory · " + (int)(uso * 100) + "% in use");
                bRam.Valor = (float)uso;
            }
            if (analisis != null)
            {
                vBasura.Text = Sistema.FormatearTamano(analisis.Basura);
                sBasura.Text = L.T("Limpieza posible · ir a Limpieza →", "Junk to clean · go to Cleanup →");
            }
            int aplicados = 0, total = 0;
            if (ajustes != null)
            {
                foreach (int[] v in ajustes.Values)
                {
                    aplicados += v[0];
                    total += v[1];
                }
                vAjustes.Text = aplicados + " / " + total;
                bAjustes.Valor = total == 0 ? 0 : (float)aplicados / total;

                foreach (string cat in Catalogo.Categorias)
                {
                    int[] v;
                    if (!ajustes.TryGetValue(cat, out v)) continue;
                    Label[] ls = resumenCat[cat];
                    ls[1].Text = v[0] + L.T(" de ", " of ") + v[1] + L.T(" aplicados", " applied");
                    barrasCat[cat].Valor = v[1] == 0 ? 0 : (float)v[0] / v[1];
                    ls[2].Text = v[2] == 0 ? L.T("✓ Todo lo recomendado está aplicado", "✓ All recommended tweaks applied") : v[2] + (v[2] == 1 ? L.T(" recomendado pendiente →", " recommended pending →") : L.T(" recomendados pendientes →", " recommended pending →"));
                    ls[2].ForeColor = v[2] == 0 ? Tema.Exito : Tema.Aviso;
                }
            }

            // ---- estado ----
            comprobaciones.SuspendLayout();
            comprobaciones.Controls.Clear();
            if (analisis == null)
            {
                pEstado.Text = SinAnalizar;
                pEstado.Color = Tema.TextoSuave;
                lPuntos.Text = "—";
                bSalud.Valor = 0;
                Comprobacion(false, L.T("Pulsa «Iniciar análisis del sistema» para calcular la puntuación.", "Click \"Start system scan\" to calculate the score."), null);
            }
            else
            {
                int puntos = analisis.Puntuacion(eq);
                lPuntos.Text = puntos + " / 100";
                bSalud.Valor = puntos / 100f;
                pEstado.Text = puntos >= 85 ? L.T("Excelente", "Excellent") : puntos >= 65 ? L.T("Bueno", "Good") : L.T("Mejorable", "Needs work");
                pEstado.Color = puntos >= 85 ? Tema.Exito : puntos >= 65 ? Tema.Acento : Tema.Aviso;
                bSalud.Color = pEstado.Color;
                lUltimo.Text = L.T("Último análisis: hoy a las ", "Last scan: today at ") + analisis.Fecha.ToString("HH:mm");

                Comprobacion(analisis.Basura < 500L * 1024 * 1024,
                    analisis.Basura < 500L * 1024 * 1024 ? L.T("Pocos archivos temporales (", "Few temporary files (") + Sistema.FormatearTamano(analisis.Basura) + ")"
                                                         : Sistema.FormatearTamano(analisis.Basura) + L.T(" de temporales y cachés que se pueden borrar", " of temporary files and caches can be deleted"), "limpieza");
                Comprobacion(analisis.ProgramasInicio <= 6, analisis.ProgramasInicio + L.T(" programas se abren al iniciar Windows", " apps open when Windows starts"), "inicio");
                Comprobacion(analisis.EntradasRegistro == 0, analisis.EntradasRegistro == 0 ? L.T("Registro sin entradas huérfanas", "No orphaned registry entries")
                    : analisis.EntradasRegistro + L.T(" entradas huérfanas en el registro", " orphaned registry entries"), "registro");
                Comprobacion(analisis.CarpetasSobrantes == 0, analisis.CarpetasSobrantes == 0 ? L.T("Sin carpetas sobrantes", "No leftover folders")
                    : analisis.CarpetasSobrantes + L.T(" carpetas vacías o de programas desinstalados", " empty folders or folders of uninstalled programs"), "restos");
            }
            if (ajustes != null)
            {
                int[] priv = ajustes[Catalogo.Privacidad];
                Comprobacion(priv[2] == 0, priv[2] == 0 ? L.T("Privacidad: todo lo recomendado aplicado", "Privacy: all recommended tweaks applied")
                    : L.T("Privacidad: ", "Privacy: ") + priv[2] + L.T(" ajustes recomendados sin aplicar", " recommended tweaks not applied"), "privacidad");
                int[] rend = ajustes[Catalogo.Rendimiento];
                Comprobacion(rend[2] == 0, rend[2] == 0 ? L.T("Rendimiento: todo lo recomendado aplicado", "Performance: all recommended tweaks applied")
                    : L.T("Rendimiento: ", "Performance: ") + rend[2] + L.T(" ajustes recomendados sin aplicar", " recommended tweaks not applied"), "rendimiento");
            }
            if (eq.DiscoTotal > 0)
            {
                double libre = (double)eq.DiscoLibre / eq.DiscoTotal;
                Comprobacion(libre >= 0.2, (int)(libre * 100) + L.T(" % libre en ", "% free on ") + eq.Unidad, libre >= 0.2 ? null : "limpieza");
            }
            Comprobacion(PuntoRestauracion.Activado, PuntoRestauracion.Activado ? L.T("Punto de restauración automático activado", "Automatic restore point is on")
                : L.T("Punto de restauración automático desactivado", "Automatic restore point is off"), null);
            comprobaciones.ResumeLayout(true);

            // ---- equipo ----
            datosEquipo.SuspendLayout();
            datosEquipo.Controls.Clear();
            datosEquipo.RowStyles.Clear();
            Dato(L.T("Equipo", "Device"), eq.Equipo);
            Dato("Windows", eq.Windows);
            Dato(L.T("Procesador", "Processor"), eq.Procesador);
            Dato(L.T("Gráfica", "Graphics"), eq.Grafica);
            Dato(L.T("Memoria", "Memory"), Sistema.FormatearTamano(eq.RamTotal) + " (" + Sistema.FormatearTamano(eq.RamLibre) + L.T(" libres)", " free)"));
            Dato(L.T("Encendido", "Uptime"), (eq.Encendido.Days > 0 ? eq.Encendido.Days + " d " : "") + eq.Encendido.Hours + " h " + eq.Encendido.Minutes + " min");
            Dato(L.T("Modo", "Mode"), Sistema.Simulacion ? L.T("Simulación (no se cambia nada)", "Simulation (nothing is changed)") : Sistema.EsAdministrador() ? L.T("Administrador", "Administrator") : L.T("Solo lectura", "Read-only"));
            datosEquipo.ResumeLayout(true);
        }

        private void Comprobacion(bool bien, string texto, string destino)
        {
            TableLayoutPanel f = new TableLayoutPanel();
            f.ColumnCount = 3;
            f.AutoSize = true;
            f.BackColor = Tema.Superficie;
            f.Margin = new Padding(0, 0, 0, 2);
            f.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            f.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            f.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            Label ico = Tema.Etiqueta(bien ? Tema.IcoCheck : Tema.IcoAviso, Tema.Iconos, bien ? Tema.Exito : Tema.Aviso);
            ico.Margin = new Padding(0, 4, 8, 0);
            Label t = Tema.Etiqueta(texto, Tema.Normal, bien ? Tema.TextoSuave : Tema.Texto);
            t.Margin = new Padding(0, 4, 8, 4);
            f.Controls.Add(ico, 0, 0);
            f.Controls.Add(t, 1, 0);
            if (destino != null && !bien)
            {
                LinkLabel ir = new LinkLabel();
                ir.Text = L.T("Revisar →", "Review →");
                ir.AutoSize = true;
                ir.LinkColor = Tema.Acento;
                ir.ActiveLinkColor = Tema.Texto;
                ir.LinkBehavior = LinkBehavior.HoverUnderline;
                ir.BackColor = Color.Transparent;
                ir.Margin = new Padding(0, 4, 0, 0);
                ir.Click += delegate { VentanaPrincipal.Navegar(destino); };
                f.Controls.Add(ir, 2, 0);
            }
            f.Width = Math.Max(200, comprobaciones.ClientSize.Width - 6);
            comprobaciones.Controls.Add(f);
        }

        private void Dato(string clave, string valor)
        {
            Label k = Tema.Etiqueta(clave, Tema.Pequena, Tema.TextoTenue);
            k.Margin = new Padding(0, 3, 14, 5);
            Label v = Tema.Etiqueta(string.IsNullOrEmpty(valor) ? "—" : valor, Tema.Normal, Tema.Texto);
            v.AutoSize = true;
            v.MaximumSize = new Size(Math.Max(160, datosEquipo.ClientSize.Width - 110), 0);
            v.Margin = new Padding(0, 1, 0, 5);
            datosEquipo.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            datosEquipo.Controls.Add(k);
            datosEquipo.Controls.Add(v);
        }
    }
}
