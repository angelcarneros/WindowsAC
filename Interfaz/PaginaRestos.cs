using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows.Forms;
using WindowsAC.Nucleo;

namespace WindowsAC.Interfaz
{
    public class PaginaRestos : Pagina
    {
        private readonly ListView sobrantes;
        private readonly ListView cuarentena;
        private readonly Label resumen;

        public PaginaRestos()
        {
            Titulo = "Restos de programas";
            Subtitulo = "Carpetas vacías o de programas ya desinstalados. No se borran: van a una cuarentena desde la que puedes devolverlas.";

            Pestanas tabs = new Pestanas();
            tabs.Dock = DockStyle.Fill;

            // --- análisis ---
            Panel t1 = Tema.Pestana("Carpetas sobrantes");
            FlowLayoutPanel b1 = Tema.BarraBotones();
            b1.Controls.Add(Tema.Boton("Analizar", false, delegate { Analizar(); }));
            b1.Controls.Add(Tema.Boton("Mover lo marcado a la cuarentena", true, delegate { MoverMarcadas(); }));
            resumen = Tema.EtiquetaEstado();
            b1.Controls.Add(resumen);
            sobrantes = Tema.Lista(true, "Carpeta", "Tamaño", "Último cambio", "Motivo");
            sobrantes.DoubleClick += delegate { AbrirEnExplorador(Tema.Seleccionados<CarpetaSobrante>(sobrantes).Select(c => c.Ruta).FirstOrDefault()); };
            t1.Controls.Add(Tema.Envolver(sobrantes));
            t1.Controls.Add(Tema.Nota("Las carpetas vacías vienen marcadas. Las demás son sospechosas, no seguras: revisa cada una " +
                                      "(doble clic para abrirla). Pueden ser partidas guardadas o datos de programas portátiles."));
            t1.Controls.Add(b1);

            // --- cuarentena ---
            Panel t2 = Tema.Pestana("Cuarentena");
            FlowLayoutPanel b2 = Tema.BarraBotones();
            b2.Controls.Add(Tema.Boton("Actualizar", false, delegate { CargarCuarentena(); }));
            b2.Controls.Add(Tema.Boton("Devolver a su sitio", true, delegate { Devolver(); }));
            b2.Controls.Add(Tema.Boton("Borrar definitivamente", false, delegate { BorrarDefinitivo(); }));
            cuarentena = Tema.Lista(true, "Carpeta original", "Tamaño", "Movida el");
            t2.Controls.Add(Tema.Envolver(cuarentena));
            t2.Controls.Add(Tema.Nota("Cuando lleves unos días sin echar nada en falta, puedes borrarlas definitivamente para recuperar el espacio."));
            t2.Controls.Add(b2);

            tabs.Agregar(t1);
            tabs.Agregar(t2);
            tabs.Cambio += delegate { if (tabs.Seleccionada == 1) CargarCuarentena(); };
            Controls.Add(tabs);
        }

        protected override void AlMostrarPrimeraVez()
        {
            Analizar();
        }

        private static void AbrirEnExplorador(string ruta)
        {
            if (string.IsNullOrEmpty(ruta)) return;
            try { Process.Start(new ProcessStartInfo("explorer.exe", "\"" + ruta + "\"") { UseShellExecute = true }); }
            catch { }
        }

        private async void Analizar()
        {
            List<CarpetaSobrante> l = null;
            if (!await Trabajar("Buscando carpetas sobrantes (puede tardar un poco)…", delegate { l = Restos.Analizar(); })) return;
            sobrantes.BeginUpdate();
            sobrantes.Items.Clear();
            foreach (CarpetaSobrante c in l)
            {
                ListViewItem it = new ListViewItem(c.Ruta);
                it.SubItems.Add(c.Vacia ? "—" : Sistema.FormatearTamano(c.Tamano));
                it.SubItems.Add(c.UltimoCambio.ToString("dd/MM/yyyy"));
                it.SubItems.Add(c.Motivo);
                it.Tag = c;
                it.Checked = c.Vacia;
                sobrantes.Items.Add(it);
            }
            sobrantes.EndUpdate();
            Tema.AjustarColumnas(sobrantes);
            resumen.Text = l.Count + " carpetas encontradas (" + l.Count(c => c.Vacia) + " vacías, " +
                           Sistema.FormatearTamano(l.Sum(c => c.Tamano)) + " en total).";
        }

        private async void MoverMarcadas()
        {
            List<CarpetaSobrante> sel = Tema.Marcados<CarpetaSobrante>(sobrantes);
            if (sel.Count == 0)
            {
                Info("Marca al menos una carpeta.");
                return;
            }
            if (!Confirmar("Se moverán " + sel.Count + " carpetas a la cuarentena (" + Sistema.FormatearTamano(sel.Sum(c => c.Tamano)) +
                           ").\nPodrás devolverlas desde la pestaña «Cuarentena». ¿Continuar?")) return;
            if (!await AsegurarPuntoRestauracion()) return;

            List<string> errores = new List<string>();
            await Trabajar("Moviendo a la cuarentena…", delegate
            {
                foreach (CarpetaSobrante c in sel)
                {
                    Progreso(sel.IndexOf(c), sel.Count);
                    try { Restos.MoverACuarentena(c); }
                    catch (Exception ex)
                    {
                        errores.Add(c.Ruta + ": " + ex.Message);
                        Registro.Error("Cuarentena: " + c.Ruta + ": " + ex.Message);
                    }
                }
            });
            if (errores.Count > 0) Error("Algunas carpetas no se pudieron mover (suelen estar en uso):\n\n" + string.Join("\n", errores.Take(15)));
            Analizar();
        }

        private async void CargarCuarentena()
        {
            List<ElementoCuarentena> l = null;
            if (!await Trabajar("Leyendo la cuarentena…", delegate { l = Restos.Cuarentena(); })) return;
            cuarentena.BeginUpdate();
            cuarentena.Items.Clear();
            foreach (ElementoCuarentena e in l)
            {
                ListViewItem it = new ListViewItem(e.RutaOriginal);
                it.SubItems.Add(Sistema.FormatearTamano(e.Tamano));
                it.SubItems.Add(e.Fecha.ToString("dd/MM/yyyy HH:mm"));
                it.Tag = e;
                cuarentena.Items.Add(it);
            }
            cuarentena.EndUpdate();
            Tema.AjustarColumnas(cuarentena);
        }

        private async void Devolver()
        {
            List<ElementoCuarentena> sel = Tema.Marcados<ElementoCuarentena>(cuarentena);
            if (sel.Count == 0)
            {
                Info("Marca al menos una carpeta.");
                return;
            }
            List<string> errores = new List<string>();
            await Trabajar("Devolviendo carpetas…", delegate
            {
                foreach (ElementoCuarentena e in sel)
                {
                    Progreso(sel.IndexOf(e), sel.Count);
                    try { Restos.Restaurar(e); }
                    catch (Exception ex) { errores.Add(e.RutaOriginal + ": " + ex.Message); }
                }
            });
            if (errores.Count > 0) Error(string.Join("\n", errores));
            else Info("Carpetas devueltas a su sitio.");
            CargarCuarentena();
        }

        private async void BorrarDefinitivo()
        {
            List<ElementoCuarentena> sel = Tema.Marcados<ElementoCuarentena>(cuarentena);
            if (sel.Count == 0)
            {
                Info("Marca al menos una carpeta.");
                return;
            }
            if (!Confirmar("Se borrarán DEFINITIVAMENTE " + sel.Count + " carpetas (" + Sistema.FormatearTamano(sel.Sum(e => e.Tamano)) +
                           ").\nEsto no se puede deshacer. ¿Continuar?")) return;
            List<string> errores = new List<string>();
            await Trabajar("Borrando…", delegate
            {
                foreach (ElementoCuarentena e in sel)
                {
                    Progreso(sel.IndexOf(e), sel.Count);
                    try { Restos.BorrarDefinitivamente(e); }
                    catch (Exception ex) { errores.Add(e.RutaOriginal + ": " + ex.Message); }
                }
            });
            if (errores.Count > 0) Error(string.Join("\n", errores));
            CargarCuarentena();
        }
    }
}
