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
            Titulo = L.T("Registro de Windows", "Windows Registry");
            Subtitulo = L.T("Entradas que apuntan a programas o archivos que ya no existen. Antes de borrar se guarda una copia .reg restaurable.", "Entries pointing to programs or files that no longer exist. A restorable .reg backup is saved before deleting.");

            Pestanas tabs = new Pestanas();
            tabs.Dock = DockStyle.Fill;

            Panel t1 = Tema.Pestana(L.T("Entradas huérfanas", "Orphaned entries"));
            FlowLayoutPanel b1 = Tema.BarraBotones();
            b1.Controls.Add(Tema.Boton(L.T("Analizar", "Scan"), false, delegate { Analizar(); }));
            b1.Controls.Add(Tema.Boton(L.T("Limpiar lo marcado", "Clean selected"), true, delegate { Limpiar(); }));
            resumen = Tema.EtiquetaEstado();
            b1.Controls.Add(resumen);
            entradas = Tema.Lista(true, L.T("Tipo", "Type"), L.T("Nombre", "Name"), L.T("Detalle", "Detail"), L.T("Clave", "Key"));
            t1.Controls.Add(Tema.Envolver(entradas));
            t1.Controls.Add(Tema.Nota(L.T("Solo se revisan zonas seguras: desinstaladores, rutas de apps, DLL compartidas, cachés del Explorador y programas de inicio. " +
                                      "Limpiar el registro apenas mejora la velocidad; sirve sobre todo para quitar restos y entradas rotas.", "Only safe areas are checked: uninstallers, app paths, shared DLLs, Explorer caches and startup programs. Cleaning the registry barely improves speed; it is mainly for removing leftovers and broken entries.")));
            t1.Controls.Add(b1);

            Panel t2 = Tema.Pestana(L.T("Copias de seguridad", "Backups"));
            FlowLayoutPanel b2 = Tema.BarraBotones();
            b2.Controls.Add(Tema.Boton(L.T("Actualizar", "Refresh"), false, delegate { CargarCopias(); }));
            b2.Controls.Add(Tema.Boton(L.T("Restaurar la copia seleccionada", "Restore selected backup"), true, delegate { Restaurar(); }));
            b2.Controls.Add(Tema.Boton(L.T("Abrir la carpeta", "Open folder"), false, delegate
            {
                System.IO.Directory.CreateDirectory(LimpiezaRegistro.CarpetaCopias);
                Process.Start(new ProcessStartInfo("explorer.exe", "\"" + LimpiezaRegistro.CarpetaCopias + "\"") { UseShellExecute = true });
            }));
            copias = Tema.Lista(false, L.T("Fecha", "Date"), L.T("Entradas", "Entries"), L.T("Estado", "Status"), L.T("Carpeta", "Folder"));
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
            if (!await Trabajar(L.T("Analizando el registro…", "Scanning the registry…"), delegate { l = LimpiezaRegistro.Analizar(); })) return;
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
            resumen.Text = l.Count == 0 ? L.T("No se han encontrado entradas huérfanas.", "No orphaned entries found.") : l.Count + L.T(" entradas huérfanas.", " orphaned entries.");
        }

        private async void Limpiar()
        {
            List<EntradaHuerfana> sel = Tema.Marcados<EntradaHuerfana>(entradas);
            if (sel.Count == 0)
            {
                Info(L.T("Marca al menos una entrada.", "Select at least one entry."));
                return;
            }
            if (!Confirmar(L.T("Se borrarán " + sel.Count + " entradas del registro.\n\nAntes se exportarán a un archivo .reg para poder restaurarlas desde «Copias de seguridad». ¿Continuar?", sel.Count + " registry entries will be deleted.\n\nThey will first be exported to a .reg file so you can restore them from \"Backups\". Continue?"))) return;
            if (!await AsegurarPuntoRestauracion()) return;
            int n = 0;
            if (await Trabajar(L.T("Haciendo la copia y limpiando…", "Backing up and cleaning…"), delegate { n = LimpiezaRegistro.Limpiar(sel); }))
            {
                Info(Sistema.Simulacion ? L.T("Simulación: no se ha borrado nada (mira el Historial).", "Simulation: nothing was deleted (see History).") : n + L.T(" entradas borradas. La copia está en «Copias de seguridad».", " entries deleted. The backup is in \"Backups\"."));
            }
            Analizar();
        }

        private async void CargarCopias()
        {
            List<CopiaRegistro> l = null;
            if (!await Trabajar(L.T("Leyendo copias…", "Reading backups…"), delegate { l = LimpiezaRegistro.Copias(); })) return;
            copias.BeginUpdate();
            copias.Items.Clear();
            foreach (CopiaRegistro c in l)
            {
                ListViewItem it = new ListViewItem(L.FechaHora(c.Fecha, true));
                it.SubItems.Add(c.Entradas.ToString());
                it.SubItems.Add(c.Restaurada ? L.T("Ya restaurada", "Already restored") : L.T("Disponible", "Available"));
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
                Info(L.T("Selecciona una copia.", "Select a backup."));
                return;
            }
            if (!Confirmar(L.T("Se volverán a importar las " + c.Entradas + " entradas guardadas el " + L.FechaHora(c.Fecha) + ". ¿Continuar?", "The " + c.Entradas + " entries saved on " + L.FechaHora(c.Fecha) + " will be imported again. Continue?"))) return;
            if (await Trabajar(L.T("Restaurando el registro…", "Restoring the registry…"), delegate { LimpiezaRegistro.Restaurar(c); }))
                Info(L.T("Copia restaurada.", "Backup restored."));
            CargarCopias();
        }
    }
}
