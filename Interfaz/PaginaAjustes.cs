using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using WindowsAC.Nucleo;

namespace WindowsAC.Interfaz
{
    /// <summary>
    /// Interruptores reversibles de una categoría, agrupados en tarjetas a varias columnas,
    /// con buscador y selección rápida.
    /// </summary>
    public class PaginaAjustes : Pagina
    {
        private class Fila
        {
            public Ajuste Ajuste;
            public Interruptor Interruptor;
            public TableLayoutPanel Panel;
            public Label Nombre;
            public Label Descripcion;
            public Label Etiquetas;
            public bool Aplicado;
            public bool Coincide = true;
        }

        private class Grupo
        {
            public string Nombre;
            public Tarjeta Tarjeta;
            public FlowLayoutPanel Cuerpo;
            public Label Contador;
            public List<Fila> Filas = new List<Fila>();
        }

        private readonly List<Fila> filas = new List<Fila>();
        private readonly List<Grupo> grupos = new List<Grupo>();
        private readonly Panel desplazable = new Panel();
        private readonly TableLayoutPanel rejilla = new TableLayoutPanel();
        private readonly CajaTexto buscador;
        private readonly BotonAC btnAplicar;
        private readonly BotonAC btnDescartar;
        private readonly Label lblPendientes;
        private readonly bool presetEsTodo;
        private bool cargando;
        private bool cargado;
        private int presetPendiente; // 0 nada, 1 recomendados, 2 todo
        private int columnasActuales = -1;
        private int anchoActual = -1;

        public PaginaAjustes(string categoria, string titulo, string subtitulo, bool presetEsTodo)
        {
            Titulo = titulo;
            Subtitulo = subtitulo;
            this.presetEsTodo = presetEsTodo;

            // ---- barra superior ----
            TableLayoutPanel arriba = new TableLayoutPanel();
            arriba.Dock = DockStyle.Top;
            arriba.AutoSize = true;
            arriba.ColumnCount = 2;
            arriba.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            arriba.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            arriba.Padding = new Padding(0, 0, 0, 12);

            FlowLayoutPanel izquierda = new FlowLayoutPanel();
            izquierda.AutoSize = true;
            izquierda.WrapContents = false;
            izquierda.Margin = Padding.Empty;
            BotonAC rapida = new BotonAC(L.T("Selección rápida  ▾", "Quick select  ▾"), EstiloBoton.Secundario);
            rapida.Icono = Tema.IcoEstrella;
            ContextMenuStrip menu = Tema.Menu();
            menu.Items.Add(presetEsTodo ? L.T("Privacidad total (marcar todo)", "Full privacy (select all)") : L.T("Marcar los recomendados", "Select recommended"), null, delegate { Preseleccionar(presetEsTodo); });
            if (presetEsTodo) menu.Items.Add(L.T("Marcar solo los recomendados", "Select only recommended"), null, delegate { Preseleccionar(false); });
            else menu.Items.Add(L.T("Marcar todo", "Select all"), null, delegate { Preseleccionar(true); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(L.T("Desmarcar todo (deshacer todo)", "Unselect all (undo everything)"), null, delegate { Marcar(f => false); });
            rapida.Click += delegate { menu.Show(rapida, new Point(0, rapida.Height + 4)); };
            izquierda.Controls.Add(rapida);
            izquierda.Controls.Add(new BotonAC(L.T("Limpiar selección", "Clear selection"), EstiloBoton.Secundario) { Icono = "" });
            izquierda.Controls[izquierda.Controls.Count - 1].Click += delegate { Descartar(); };
            BotonAC detectar = new BotonAC(L.T("Volver a detectar", "Detect again"), EstiloBoton.Fantasma);
            detectar.Icono = "";
            detectar.Click += delegate { Recargar(); };
            izquierda.Controls.Add(detectar);

            buscador = Tema.Buscador(L.T("Buscar ajustes…", "Search tweaks…"), 220);
            buscador.TextoCambiado += delegate { Filtrar(); };

            arriba.Controls.Add(izquierda, 0, 0);
            arriba.Controls.Add(buscador, 1, 0);

            // ---- barra inferior de acciones ----
            Tarjeta abajo = new Tarjeta();
            abajo.Dock = DockStyle.Bottom;
            abajo.Height = 58;
            abajo.Padding = new Padding(16, 10, 10, 10);
            abajo.Margin = Padding.Empty;
            lblPendientes = Tema.Etiqueta("", Tema.Normal, Tema.TextoSuave);
            lblPendientes.Dock = DockStyle.Fill;
            lblPendientes.AutoSize = false;
            lblPendientes.TextAlign = ContentAlignment.MiddleLeft;
            FlowLayoutPanel botones = new FlowLayoutPanel();
            botones.Dock = DockStyle.Right;
            botones.AutoSize = true;
            botones.WrapContents = false;
            botones.BackColor = Tema.Superficie;
            btnDescartar = new BotonAC(L.T("Descartar", "Discard"), EstiloBoton.Fantasma);
            btnDescartar.Click += delegate { Descartar(); };
            btnAplicar = new BotonAC(L.T("Aplicar cambios", "Apply changes"), EstiloBoton.Primario);
            btnAplicar.Icono = Tema.IcoCheck;
            btnAplicar.Margin = Padding.Empty;
            btnAplicar.Click += delegate { Aplicar(); };
            botones.Controls.Add(btnDescartar);
            botones.Controls.Add(btnAplicar);
            abajo.Controls.Add(lblPendientes);
            abajo.Controls.Add(botones);

            Panel separador = new Panel();
            separador.Dock = DockStyle.Bottom;
            separador.Height = 12;

            // ---- tarjetas ----
            desplazable.Dock = DockStyle.Fill;
            desplazable.AutoScroll = true;
            desplazable.BackColor = Tema.Fondo;
            rejilla.AutoSize = true;
            rejilla.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            rejilla.Dock = DockStyle.Top; // ocupa el ancho visible, así nunca hay barra horizontal
            rejilla.BackColor = Tema.Fondo;
            desplazable.Controls.Add(rejilla);
            desplazable.Resize += delegate { Reorganizar(false); };
            desplazable.HandleCreated += delegate { Tema.ModoOscuro(desplazable.Handle); };

            foreach (Ajuste a in Catalogo.Todos.Where(x => x.Categoria == categoria))
            {
                Grupo g = grupos.FirstOrDefault(x => x.Nombre == a.Grupo);
                if (g == null)
                {
                    g = CrearGrupo(a.Grupo ?? L.T("Otros", "Other"));
                    grupos.Add(g);
                }
                Fila f = CrearFila(a);
                g.Filas.Add(f);
                g.Cuerpo.Controls.Add(f.Panel);
                filas.Add(f);
            }

            Controls.Add(desplazable);
            Controls.Add(separador);
            Controls.Add(abajo);
            Controls.Add(arriba);
            ActualizarPendientes();
        }

        // =================================================================== Construcción

        private Grupo CrearGrupo(string nombre)
        {
            Grupo g = new Grupo();
            g.Nombre = nombre;
            g.Tarjeta = new Tarjeta();
            g.Tarjeta.AutoSize = true;
            g.Tarjeta.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            g.Tarjeta.Padding = new Padding(18, 14, 18, 10);
            g.Tarjeta.Margin = new Padding(0, 0, 14, 14);

            g.Cuerpo = new FlowLayoutPanel();
            g.Cuerpo.FlowDirection = FlowDirection.TopDown;
            g.Cuerpo.WrapContents = false;
            g.Cuerpo.AutoSize = true;
            g.Cuerpo.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            g.Cuerpo.BackColor = Tema.Superficie;
            g.Cuerpo.Location = new Point(g.Tarjeta.Padding.Left, g.Tarjeta.Padding.Top);
            g.Cuerpo.Margin = Padding.Empty;

            FlowLayoutPanel cab = new FlowLayoutPanel();
            cab.AutoSize = true;
            cab.WrapContents = false;
            cab.BackColor = Tema.Superficie;
            cab.Margin = new Padding(0, 0, 0, 8);
            Label t = Tema.Etiqueta(nombre, Tema.Subtitulo, Tema.Texto);
            t.Margin = new Padding(0, 0, 8, 0);
            g.Contador = Tema.Etiqueta("", Tema.Pequena, Tema.TextoTenue);
            g.Contador.Margin = new Padding(0, 6, 0, 0);
            cab.Controls.Add(t);
            cab.Controls.Add(g.Contador);
            g.Cuerpo.Controls.Add(cab);

            g.Tarjeta.Controls.Add(g.Cuerpo);
            return g;
        }

        private Fila CrearFila(Ajuste a)
        {
            Fila f = new Fila();
            f.Ajuste = a;

            TableLayoutPanel p = new TableLayoutPanel();
            p.ColumnCount = 2;
            p.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            p.AutoSize = true;
            p.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            p.BackColor = Tema.Superficie;
            p.Margin = new Padding(0, 6, 0, 6);

            Interruptor sw = new Interruptor();
            sw.Size = new Size(40, 22);
            sw.Margin = new Padding(0, 1, 12, 0);
            sw.Enabled = false;
            sw.CambioEstado += delegate { if (!cargando) ActualizarPendientes(); };
            p.Controls.Add(sw, 0, 0);

            FlowLayoutPanel textos = new FlowLayoutPanel();
            textos.FlowDirection = FlowDirection.TopDown;
            textos.WrapContents = false;
            textos.AutoSize = true;
            textos.BackColor = Tema.Superficie;
            textos.Margin = Padding.Empty;

            f.Nombre = Tema.Etiqueta(a.Nombre, Tema.Normal, Tema.Texto);
            f.Nombre.Margin = new Padding(0, 2, 0, 1);
            f.Nombre.Cursor = Cursors.Hand;
            f.Nombre.Click += delegate { if (sw.Enabled) sw.Marcado = !sw.Marcado; };
            textos.Controls.Add(f.Nombre);

            f.Descripcion = Tema.Etiqueta(a.Descripcion, Tema.Pequena, Tema.TextoSuave);
            f.Descripcion.Margin = new Padding(0, 0, 0, 1);
            f.Descripcion.Visible = !string.IsNullOrEmpty(a.Descripcion);
            textos.Controls.Add(f.Descripcion);

            f.Etiquetas = Tema.Etiqueta("", Tema.Pequena, Tema.TextoTenue);
            f.Etiquetas.Margin = new Padding(0, 1, 0, 0);
            textos.Controls.Add(f.Etiquetas);

            p.Controls.Add(textos, 1, 0);
            f.Interruptor = sw;
            f.Panel = p;
            return f;
        }

        // =================================================================== Disposición

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (Visible) Reorganizar(true);
        }

        /// <summary>Reparte las tarjetas visibles en 1-3 columnas equilibrando la altura.</summary>
        private void Reorganizar(bool forzar)
        {
            // Se reserva siempre el hueco de la barra vertical para que nunca aparezca una barra horizontal.
            int ancho = desplazable.ClientSize.Width - (desplazable.VerticalScroll.Visible ? 2 : SystemInformation.VerticalScrollBarWidth + 2);
            if (ancho <= 0) return;
            int n = ancho >= LogicalToDeviceUnits(1180) ? 3 : ancho >= LogicalToDeviceUnits(620) ? 2 : 1;
            if (!forzar && n == columnasActuales && Math.Abs(ancho - anchoActual) < 4) return;
            columnasActuales = n;
            anchoActual = ancho;

            int margen = LogicalToDeviceUnits(14);
            int anchoTarjeta = (ancho - margen * n) / n;
            int anchoFila = anchoTarjeta - LogicalToDeviceUnits(36);
            int anchoTexto = anchoFila - LogicalToDeviceUnits(56);

            desplazable.SuspendLayout();
            rejilla.SuspendLayout();
            rejilla.Controls.Clear();
            rejilla.ColumnStyles.Clear();
            rejilla.RowStyles.Clear();
            rejilla.ColumnCount = n;
            rejilla.RowCount = 1;
            FlowLayoutPanel[] cols = new FlowLayoutPanel[n];
            int[] alturas = new int[n];
            for (int i = 0; i < n; i++)
            {
                rejilla.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, anchoTarjeta + margen));
                cols[i] = new FlowLayoutPanel();
                cols[i].FlowDirection = FlowDirection.TopDown;
                cols[i].WrapContents = false;
                cols[i].AutoSize = true;
                cols[i].AutoSizeMode = AutoSizeMode.GrowAndShrink;
                cols[i].Margin = Padding.Empty;
                cols[i].BackColor = Tema.Fondo;
                rejilla.Controls.Add(cols[i], i, 0);
            }

            foreach (Grupo g in grupos)
            {
                foreach (Fila f in g.Filas)
                {
                    f.Panel.MinimumSize = new Size(anchoFila, 0);
                    f.Panel.MaximumSize = new Size(anchoFila, 0);
                    f.Nombre.MaximumSize = new Size(anchoTexto, 0);
                    f.Descripcion.MaximumSize = new Size(anchoTexto, 0);
                    f.Etiquetas.MaximumSize = new Size(anchoTexto, 0);
                }
                g.Tarjeta.MinimumSize = new Size(anchoTarjeta, 0);
                g.Tarjeta.MaximumSize = new Size(anchoTarjeta, 0);
                bool alguna = g.Filas.Any(f => f.Coincide);
                g.Tarjeta.Visible = alguna;
                if (!alguna) continue;
                int alto = g.Tarjeta.GetPreferredSize(new Size(anchoTarjeta, 0)).Height;
                int destino = 0;
                for (int i = 1; i < n; i++) if (alturas[i] < alturas[destino]) destino = i;
                cols[destino].Controls.Add(g.Tarjeta);
                alturas[destino] += alto + margen;
            }
            rejilla.ResumeLayout(true);
            desplazable.ResumeLayout(true);
        }

        private void Filtrar()
        {
            string q = buscador.Text.Trim();
            foreach (Grupo g in grupos)
            {
                bool grupoCoincide = q.Length > 0 && Coincide(g.Nombre, q);
                foreach (Fila f in g.Filas)
                {
                    f.Coincide = q.Length == 0 || grupoCoincide || Coincide(f.Ajuste.Nombre, q) || Coincide(f.Ajuste.Descripcion ?? "", q);
                    f.Panel.Visible = f.Coincide;
                }
            }
            Reorganizar(true);
        }

        /// <summary>
        /// Búsqueda sin distinguir mayúsculas ni tildes. Con 3 letras o menos solo cuenta el principio de una palabra
        /// (así «IA» encuentra «IA de Edge» pero no «desactivar»).
        /// </summary>
        private static bool Coincide(string texto, string q)
        {
            System.Globalization.CompareInfo ci = System.Globalization.CultureInfo.CurrentCulture.CompareInfo;
            System.Globalization.CompareOptions op = System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace;
            if (q.Length > 3) return ci.IndexOf(texto, q, op) >= 0;
            foreach (string palabra in texto.Split(new[] { ' ', '(', ')', '«', '»', ',', '.', ':', ';', '/', '-', '+' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (ci.IsPrefix(palabra, q, op)) return true;
            }
            return false;
        }

        // =================================================================== Estado

        protected override void AlMostrarPrimeraVez()
        {
            Recargar();
        }

        private async void Recargar()
        {
            Dictionary<Ajuste, bool> estados = new Dictionary<Ajuste, bool>();
            List<Ajuste> ajustes = filas.Select(f => f.Ajuste).ToList();
            await Trabajar(L.T("Detectando qué ajustes ya están aplicados…", "Detecting which tweaks are already applied…"), delegate
            {
                Tareas.Listar(true);
                foreach (Ajuste a in ajustes)
                {
                    Progreso(ajustes.IndexOf(a), ajustes.Count);
                    bool aplicado;
                    try { aplicado = GestorAjustes.EstaAplicado(a); }
                    catch { aplicado = false; }
                    estados[a] = aplicado;
                }
            });
            cargando = true;
            foreach (Fila f in filas)
            {
                bool v;
                f.Aplicado = estados.TryGetValue(f.Ajuste, out v) && v;
                f.Interruptor.Fijar(f.Aplicado);
                f.Interruptor.Enabled = true;
            }
            cargando = false;
            cargado = true;
            ActualizarPendientes();
            if (presetPendiente != 0)
            {
                Preseleccionar(presetPendiente == 2);
                presetPendiente = 0;
            }
        }

        private void ActualizarPendientes()
        {
            int n = 0, ap = 0, des = 0;
            foreach (Fila f in filas)
            {
                bool pendiente = f.Interruptor.Enabled && f.Interruptor.Marcado != f.Aplicado;
                f.Interruptor.Pendiente = pendiente;
                if (pendiente)
                {
                    n++;
                    if (f.Interruptor.Marcado) ap++;
                    else des++;
                }

                List<string> etiquetas = new List<string>();
                if (pendiente) etiquetas.Add(f.Interruptor.Marcado ? L.T("● Se aplicará", "● Will be applied") : L.T("● Se deshará", "● Will be undone"));
                else if (f.Aplicado) etiquetas.Add(L.T("✓ Aplicado", "✓ Applied"));
                if (f.Ajuste.Recomendado) etiquetas.Add(L.T("Recomendado", "Recommended"));
                if (!string.IsNullOrEmpty(f.Ajuste.Aviso)) etiquetas.Add(f.Ajuste.Aviso);
                f.Etiquetas.Text = string.Join("  ·  ", etiquetas.ToArray());
                f.Etiquetas.Visible = etiquetas.Count > 0;
                f.Etiquetas.ForeColor = pendiente ? Tema.Pendiente : f.Aplicado ? Tema.Acento : Tema.TextoTenue;
            }
            foreach (Grupo g in grupos)
            {
                int a = g.Filas.Count(f => f.Aplicado);
                g.Contador.Text = cargado ? a + L.T(" de ", " of ") + g.Filas.Count : g.Filas.Count + L.T(" ajustes", " tweaks");
            }
            btnAplicar.Enabled = n > 0;
            btnDescartar.Enabled = n > 0;
            if (!cargado) lblPendientes.Text = L.T("Detectando el estado actual…", "Detecting current state…");
            else if (n == 0) lblPendientes.Text = filas.Count(f => f.Aplicado) + L.T(" de ", " of ") + filas.Count + L.T(" ajustes aplicados · sin cambios pendientes", " tweaks applied · no pending changes");
            else lblPendientes.Text = n + (n == 1 ? L.T(" cambio pendiente", " pending change") : L.T(" cambios pendientes", " pending changes")) +
                                      " (" + ap + L.T(" por aplicar, ", " to apply, ") + des + L.T(" por deshacer)", " to undo)");
            lblPendientes.ForeColor = n > 0 ? Tema.Pendiente : Tema.TextoSuave;
        }

        /// <summary>Marca los recomendados (o todo). Si aún se está detectando el estado, se hace al terminar.</summary>
        public void Preseleccionar(bool todo)
        {
            if (!cargado)
            {
                presetPendiente = todo ? 2 : 1;
                return;
            }
            Marcar(f => todo || f.Ajuste.Recomendado ? true : f.Interruptor.Marcado);
        }

        private void Marcar(Func<Fila, bool> valor)
        {
            if (!cargado) return;
            cargando = true;
            foreach (Fila f in filas)
            {
                if (f.Interruptor.Enabled) f.Interruptor.Fijar(valor(f));
            }
            cargando = false;
            ActualizarPendientes();
        }

        private void Descartar()
        {
            Marcar(f => f.Aplicado);
        }

        // =================================================================== Aplicar

        private async void Aplicar()
        {
            List<Fila> cambios = filas.Where(f => f.Interruptor.Enabled && f.Interruptor.Marcado != f.Aplicado).ToList();
            if (cambios.Count == 0) return;

            StringBuilder sb = new StringBuilder();
            List<Fila> aplicar = cambios.Where(f => f.Interruptor.Marcado).ToList();
            List<Fila> deshacer = cambios.Where(f => !f.Interruptor.Marcado).ToList();
            if (aplicar.Count > 0)
            {
                sb.AppendLine(L.T("Se aplicarán:", "Will be applied:"));
                foreach (Fila f in aplicar) sb.AppendLine("  • " + f.Ajuste.Nombre);
            }
            if (deshacer.Count > 0)
            {
                if (sb.Length > 0) sb.AppendLine();
                sb.AppendLine(L.T("Se desharán (vuelven a como estaban):", "Will be undone (back to how they were):"));
                foreach (Fila f in deshacer) sb.AppendLine("  • " + f.Ajuste.Nombre);
            }
            sb.AppendLine();
            sb.Append(L.T("¿Continuar?", "Continue?"));
            if (!Confirmar(sb.ToString())) return;
            if (!await AsegurarPuntoRestauracion()) return;

            List<KeyValuePair<Ajuste, bool>> trabajo = cambios.Select(f => new KeyValuePair<Ajuste, bool>(f.Ajuste, f.Interruptor.Marcado)).ToList();
            List<string> errores = new List<string>();
            List<string> avisos = new List<string>();
            await Trabajar(L.T("Aplicando cambios…", "Applying changes…"), delegate
            {
                foreach (KeyValuePair<Ajuste, bool> t in trabajo)
                {
                    Progreso(trabajo.IndexOf(t), trabajo.Count);
                    Estado((t.Value ? L.T("Aplicando: ", "Applying: ") : L.T("Deshaciendo: ", "Undoing: ")) + t.Key.Nombre + "…");
                    errores.AddRange(t.Value ? GestorAjustes.Aplicar(t.Key) : GestorAjustes.Deshacer(t.Key));
                    if (!string.IsNullOrEmpty(t.Key.Aviso) && !avisos.Contains(t.Key.Aviso)) avisos.Add(t.Key.Aviso);
                }
            });

            string msg = Sistema.Simulacion
                ? L.T("Simulación terminada: no se ha cambiado nada. En el Historial está lo que se habría hecho.", "Simulation finished: nothing was changed. History shows what would have been done.")
                : L.T("Cambios terminados.", "Changes finished.");
            List<string> otrosAvisos = avisos.Where(x => x != Catalogo.AvisoExplorador).ToList();
            if (otrosAvisos.Count > 0 && !Sistema.Simulacion)
                msg += L.T("\n\nPara que todo surta efecto: ", "\n\nFor everything to take effect: ") + string.Join(", ", otrosAvisos.ToArray()).ToLowerInvariant() + ".";
            if (errores.Count > 0)
            {
                msg += L.T("\n\nAlgunos pasos no se pudieron completar (detalles en el Historial):\n", "\n\nSome steps could not be completed (details in History):\n") + string.Join("\n", errores.Take(10).ToArray());
                Error(msg);
            }
            else
            {
                Info(msg);
            }

            if (avisos.Contains(Catalogo.AvisoExplorador) &&
                Confirmar(L.T("Algunos cambios se ven al reiniciar el Explorador de Windows (barra de tareas y carpetas).\n\n¿Reiniciarlo ahora? Las ventanas de carpetas abiertas se cerrarán.",
                            "Some changes show up after restarting Windows Explorer (taskbar and folders).\n\nRestart it now? Open folder windows will close.")))
            {
                await Trabajar(L.T("Reiniciando el Explorador…", "Restarting Explorer…"), delegate { Sistema.ReiniciarExplorador(); });
            }

            Recargar();
            PaginaPanel panel = VentanaPrincipal.Obtener("panel") as PaginaPanel;
            if (panel != null) panel.Refrescar();
        }
    }
}
