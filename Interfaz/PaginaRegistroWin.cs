using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows.Forms;
using WindowsAC.Nucleo;

namespace WindowsAC.Interfaz
{
    public class PaginaRegistroWin : Pagina
    {
        private readonly ListView entradas;
        private readonly ListView copias;
        private readonly Label resumen;

        public PaginaRegistroWin()
        {
            Titulo = "Registro de Windows";
            Subtitulo = "Entradas que apuntan a programas o archivos que ya no existen. Antes de borrar se guarda una copia .reg restaurable.";

            Pestanas tabs = new Pestanas();
            tabs.Dock = DockStyle.Fill;

            Panel t1 = Tema.Pestana("Entradas huérfanas");
            FlowLayoutPanel b1 = Tema.BarraBotones();
            b1.Controls.Add(Tema.Boton("Analizar", false, delegate { Analizar(); }));
            b1.Controls.Add(Tema.Boton("Limpiar lo marcado", true, delegate { Limpiar(); }));
            resumen = Tema.EtiquetaEstado();
            b1.Controls.Add(resumen);
            entradas = Tema.Lista(true, "Tipo", "Nombre", "Detalle", "Clave");
            t1.Controls.Add(Tema.Envolver(entradas));
            t1.Controls.Add(Tema.Nota("Solo se revisan zonas seguras: desinstaladores, rutas de apps, DLL compartidas, cachés del Explorador y programas de inicio. " +
                                      "Limpiar el registro apenas mejora la velocidad; sirve sobre todo para quitar restos y entradas rotas."));
            t1.Controls.Add(b1);

            Panel t2 = Tema.Pestana("Copias de seguridad");
            FlowLayoutPanel b2 = Tema.BarraBotones();
            b2.Controls.Add(Tema.Boton("Actualizar", false, delegate { CargarCopias(); }));
            b2.Controls.Add(Tema.Boton("Restaurar la copia seleccionada", true, delegate { Restaurar(); }));
            b2.Controls.Add(Tema.Boton("Abrir la carpeta", false, delegate
            {
                System.IO.Directory.CreateDirectory(LimpiezaRegistro.CarpetaCopias);
                Process.Start(new ProcessStartInfo("explorer.exe", "\"" + LimpiezaRegistro.CarpetaCopias + "\"") { UseShellExecute = true });
            }));
            copias = Tema.Lista(false, "Fecha", "Entradas", "Estado", "Carpeta");
            copias.MultiSelect = false;
            t2.Controls.Add(Tema.Envolver(copias));
            t2.Controls.Add(b2);

            tabs.Agregar(t1);
            tabs.Agregar(t2);
            tabs.Cambio += delegate { if (tabs.Seleccionada == 1) CargarCopias(); };
            Controls.Add(tabs);
        }

        protected override void AlMostrarPrimeraVez()
        {
            Analizar();
        }

        private async void Analizar()
        {
            List<EntradaHuerfana> l = null;
            if (!await Trabajar("Analizando el registro…", delegate { l = LimpiezaRegistro.Analizar(); })) return;
            entradas.BeginUpdate();
            entradas.Items.Clear();
            foreach (EntradaHuerfana e in l)
            {
                ListViewItem it = new ListViewItem(e.Tipo);
                it.SubItems.Add(e.Nombre);
                it.SubItems.Add(e.Detalle);
                it.SubItems.Add(e.RutaReg + (e.Valor != null ? " → " + e.Valor : ""));
                it.Tag = e;
                it.Checked = true;
                entradas.Items.Add(it);
            }
            entradas.EndUpdate();
            Tema.AjustarColumnas(entradas);
            resumen.Text = l.Count == 0 ? "No se han encontrado entradas huérfanas." : l.Count + " entradas huérfanas.";
        }

        private async void Limpiar()
        {
            List<EntradaHuerfana> sel = Tema.Marcados<EntradaHuerfana>(entradas);
            if (sel.Count == 0)
            {
                Info("Marca al menos una entrada.");
                return;
            }
            if (!Confirmar("Se borrarán " + sel.Count + " entradas del registro.\n\nAntes se exportarán a un archivo .reg para poder restaurarlas " +
                           "desde «Copias de seguridad». ¿Continuar?")) return;
            if (!await AsegurarPuntoRestauracion()) return;
            int n = 0;
            if (await Trabajar("Haciendo la copia y limpiando…", delegate { n = LimpiezaRegistro.Limpiar(sel); }))
            {
                Info(Sistema.Simulacion ? "Simulación: no se ha borrado nada (mira el Historial)." : n + " entradas borradas. La copia está en «Copias de seguridad».");
            }
            Analizar();
        }

        private async void CargarCopias()
        {
            List<CopiaRegistro> l = null;
            if (!await Trabajar("Leyendo copias…", delegate { l = LimpiezaRegistro.Copias(); })) return;
            copias.BeginUpdate();
            copias.Items.Clear();
            foreach (CopiaRegistro c in l)
            {
                ListViewItem it = new ListViewItem(c.Fecha.ToString("dd/MM/yyyy HH:mm:ss"));
                it.SubItems.Add(c.Entradas.ToString());
                it.SubItems.Add(c.Restaurada ? "Ya restaurada" : "Disponible");
                it.SubItems.Add(c.Carpeta);
                it.Tag = c;
                copias.Items.Add(it);
            }
            copias.EndUpdate();
            Tema.AjustarColumnas(copias);
        }

        private async void Restaurar()
        {
            CopiaRegistro c = Tema.Seleccionados<CopiaRegistro>(copias).FirstOrDefault();
            if (c == null)
            {
                Info("Selecciona una copia.");
                return;
            }
            if (!Confirmar("Se volverán a importar las " + c.Entradas + " entradas guardadas el " + c.Fecha.ToString("dd/MM/yyyy HH:mm") + ". ¿Continuar?")) return;
            if (await Trabajar("Restaurando el registro…", delegate { LimpiezaRegistro.Restaurar(c); }))
                Info("Copia restaurada.");
            CargarCopias();
        }
    }
}
