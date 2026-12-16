using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using WindowsAC.Nucleo;

namespace WindowsAC.Interfaz
{
    public class PaginaLimpieza : Pagina
    {
        private readonly ListView lista;
        private readonly Label total;
        private List<CategoriaLimpieza> categorias = new List<CategoriaLimpieza>();
        private bool rellenando;
        private bool analizado;

        public PaginaLimpieza()
        {
            Titulo = L.T("Limpieza", "Cleanup");
            Subtitulo = L.T("Temporales, cachés de navegadores, descargas de Windows Update y cachés de sombreadores. Primero se mide, luego tú decides.", "Temporary files, browser caches, Windows Update downloads and shader caches. First it measures, then you decide.");

            FlowLayoutPanel botones = Tema.BarraBotones();
            botones.Controls.Add(Tema.Boton(L.T("Analizar", "Scan"), false, delegate { Analizar(); }));
            botones.Controls.Add(Tema.Boton(L.T("Limpiar lo marcado", "Clean selected"), true, delegate { Limpiar(); }));
            total = Tema.EtiquetaEstado();
            botones.Controls.Add(total);

            lista = Tema.Lista(true, L.T("Qué se limpia", "What gets cleaned"), L.T("Tamaño", "Size"), L.T("Archivos", "Files"), L.T("Descripción", "Description"));
            lista.ItemChecked += delegate { if (!rellenando) ActualizarTotal(); };

            Controls.Add(Tema.Envolver(lista));
            Controls.Add(Tema.Nota(L.T("Los archivos en uso se omiten. La limpieza no se puede deshacer, pero solo toca temporales y cachés que " +
                                   "Windows y los programas vuelven a crear (salvo la papelera, que está desmarcada por defecto).",
                                   "Files in use are skipped. Cleanup can't be undone, but it only touches temporary files and caches that " +
                                   "Windows and your programs create again (except the Recycle Bin, which is unchecked by default).")));
            Controls.Add(botones);
        }

        protected override void AlMostrarPrimeraVez()
        {
            Analizar();
        }

        private async void Analizar()
        {
            List<CategoriaLimpieza> nuevas = null;
            bool ok = await Trabajar(L.T("Analizando cuánto espacio se puede liberar…", "Measuring how much space can be freed…"), delegate
            {
                nuevas = Limpieza.Catalogo();
                foreach (CategoriaLimpieza c in nuevas)
                {
                    Progreso(nuevas.IndexOf(c), nuevas.Count);
                    Limpieza.Medir(c);
                }
            });
            if (!ok) return;

            // Conserva lo que el usuario había marcado.
            HashSet<string> marcadas = new HashSet<string>(Tema.Marcados<CategoriaLimpieza>(lista).Select(c => c.Nombre));
            categorias = nuevas;
            rellenando = true;
            lista.BeginUpdate();
            lista.Items.Clear();
            foreach (CategoriaLimpieza c in categorias)
            {
                ListViewItem it = new ListViewItem(c.Nombre);
                it.SubItems.Add(Sistema.FormatearTamano(c.Tamano));
                it.SubItems.Add(c.Archivos.ToString("N0", L.Cultura));
                it.SubItems.Add(c.Descripcion);
                it.Tag = c;
                it.Checked = analizado ? marcadas.Contains(c.Nombre) : c.PorDefecto;
                if (c.Tamano == 0) it.ForeColor = Tema.TextoSuave;
                lista.Items.Add(it);
            }
            lista.EndUpdate();
            rellenando = false;
            analizado = true;
            Tema.AjustarColumnas(lista);
            ActualizarTotal();
        }

        private void ActualizarTotal()
        {
            long suma = Tema.Marcados<CategoriaLimpieza>(lista).Sum(c => c.Tamano);
            total.Text = L.T("Se pueden liberar " + Sistema.FormatearTamano(suma) + " con lo marcado.", Sistema.FormatearTamano(suma) + " can be freed with the selected items.");
        }

        private async void Limpiar()
        {
            List<CategoriaLimpieza> sel = Tema.Marcados<CategoriaLimpieza>(lista);
            if (sel.Count == 0)
            {
                Info(L.T("Marca al menos una categoría.", "Select at least one category."));
                return;
            }
            StringBuilder sb = new StringBuilder(L.T("Se borrará:\n\n", "This will be deleted:\n\n"));
            foreach (CategoriaLimpieza c in sel) sb.AppendLine("• " + c.Nombre + ": " + Sistema.FormatearTamano(c.Tamano));
            sb.AppendLine("\nTotal: " + Sistema.FormatearTamano(sel.Sum(c => c.Tamano)));
            if (sel.Any(c => c.Navegador))
                sb.AppendLine(L.T("\nCierra los navegadores antes de continuar.", "\nClose your browsers before continuing."));
            sb.AppendLine(L.T("\nEsto no se puede deshacer. ¿Continuar?", "\nThis can't be undone. Continue?"));
            if (!Confirmar(sb.ToString())) return;

            long liberado = 0;
            bool ok = await Trabajar(L.T("Limpiando…", "Cleaning…"), delegate
            {
                foreach (CategoriaLimpieza c in sel)
                {
                    Progreso(sel.IndexOf(c), sel.Count);
                    Estado(L.T("Limpiando: ", "Cleaning: ") + c.Nombre + "…");
                    liberado += Limpieza.Limpiar(c);
                }
            });
            if (ok)
            {
                Info(Sistema.Simulacion
                    ? L.T("Simulación terminada: no se ha borrado nada. Mira el Historial para ver lo que se habría borrado.", "Simulation finished: nothing was deleted. Check History to see what would have been deleted.")
                    : L.T("Limpieza terminada. Espacio liberado: ", "Cleanup finished. Space freed: ") + Sistema.FormatearTamano(liberado) + ".");
            }
            Analizar();
        }
    }
}
