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
            Titulo = "Limpieza";
            Subtitulo = "Temporales, cachés de navegadores, descargas de Windows Update y cachés de sombreadores. Primero se mide, luego tú decides.";

            FlowLayoutPanel botones = Tema.BarraBotones();
            botones.Controls.Add(Tema.Boton("Analizar", false, delegate { Analizar(); }));
            botones.Controls.Add(Tema.Boton("Limpiar lo marcado", true, delegate { Limpiar(); }));
            total = Tema.EtiquetaEstado();
            botones.Controls.Add(total);

            lista = Tema.Lista(true, "Qué se limpia", "Tamaño", "Archivos", "Descripción");
            lista.ItemChecked += delegate { if (!rellenando) ActualizarTotal(); };

            Controls.Add(Tema.Envolver(lista));
            Controls.Add(Tema.Nota("Los archivos en uso se omiten. La limpieza no se puede deshacer, pero solo toca temporales y cachés que " +
                                   "Windows y los programas vuelven a crear (salvo la papelera, que está desmarcada por defecto)."));
            Controls.Add(botones);
        }

        protected override void AlMostrarPrimeraVez()
        {
            Analizar();
        }

        private async void Analizar()
        {
            List<CategoriaLimpieza> nuevas = null;
            bool ok = await Trabajar("Analizando cuánto espacio se puede liberar…", delegate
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
                it.SubItems.Add(c.Archivos.ToString("N0"));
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
            total.Text = "Se pueden liberar " + Sistema.FormatearTamano(suma) + " con lo marcado.";
        }

        private async void Limpiar()
        {
            List<CategoriaLimpieza> sel = Tema.Marcados<CategoriaLimpieza>(lista);
            if (sel.Count == 0)
            {
                Info("Marca al menos una categoría.");
                return;
            }
            StringBuilder sb = new StringBuilder("Se borrará:\n\n");
            foreach (CategoriaLimpieza c in sel) sb.AppendLine("• " + c.Nombre + ": " + Sistema.FormatearTamano(c.Tamano));
            sb.AppendLine("\nTotal: " + Sistema.FormatearTamano(sel.Sum(c => c.Tamano)));
            if (sel.Any(c => c.Nombre.StartsWith("Caché de") && c.Descripcion.Contains("navegador")))
                sb.AppendLine("\nCierra los navegadores antes de continuar.");
            sb.AppendLine("\nEsto no se puede deshacer. ¿Continuar?");
            if (!Confirmar(sb.ToString())) return;

            long liberado = 0;
            bool ok = await Trabajar("Limpiando…", delegate
            {
                foreach (CategoriaLimpieza c in sel)
                {
                    Progreso(sel.IndexOf(c), sel.Count);
                    Estado("Limpiando: " + c.Nombre + "…");
                    liberado += Limpieza.Limpiar(c);
                }
            });
            if (ok)
            {
                Info(Sistema.Simulacion
                    ? "Simulación terminada: no se ha borrado nada. Mira el Historial para ver lo que se habría borrado."
                    : "Limpieza terminada. Espacio liberado: " + Sistema.FormatearTamano(liberado) + ".");
            }
            Analizar();
        }
    }
}
