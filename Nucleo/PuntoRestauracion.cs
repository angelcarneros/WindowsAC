using System;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WindowsAC.Nucleo
{
    /// <summary>
    /// Crea un punto de restauración del sistema una vez por sesión, antes del primer cambio.
    /// </summary>
    public static class PuntoRestauracion
    {
        public static bool Activado = true;
        private static bool resuelto; // creado, o el usuario decidió seguir sin él

        private const string Script = @"
$k = 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore'
$prev = (Get-ItemProperty -Path $k -Name SystemRestorePointCreationFrequency -ErrorAction SilentlyContinue).SystemRestorePointCreationFrequency
try {
  # Windows solo permite un punto cada 24 h; se levanta el límite temporalmente y se deja como estaba.
  Set-ItemProperty -Path $k -Name SystemRestorePointCreationFrequency -Value 0 -Type DWord -ErrorAction SilentlyContinue
  Checkpoint-Computer -Description 'WindowsAC - antes de aplicar cambios' -RestorePointType MODIFY_SETTINGS -ErrorAction Stop
  'RESULTADO:OK'
} catch {
  'RESULTADO:ERROR ' + $_.Exception.Message
} finally {
  if ($null -eq $prev) { Remove-ItemProperty -Path $k -Name SystemRestorePointCreationFrequency -ErrorAction SilentlyContinue }
  else { Set-ItemProperty -Path $k -Name SystemRestorePointCreationFrequency -Value $prev -Type DWord }
}";

        private static Task<bool> enCurso; // creación en marcha: quien llegue a la vez espera a la misma

        /// <summary>Devuelve true si se puede continuar con los cambios. Nunca crea dos puntos a la vez.</summary>
        public static Task<bool> AsegurarAsync(IWin32Window ventana, Action<string> estado)
        {
            if (!Activado || resuelto) return Task.FromResult(true);
            if (enCurso != null) return enCurso;
            Task<bool> t = Crear(ventana, estado);
            if (!t.IsCompleted)
            {
                enCurso = t;
                t.ContinueWith(delegate { enCurso = null; }, TaskScheduler.FromCurrentSynchronizationContext());
            }
            return t;
        }

        private static async Task<bool> Crear(IWin32Window ventana, Action<string> estado)
        {

            if (Sistema.Simulacion)
            {
                Registro.Info(L.T("Se crearía un punto de restauración antes de aplicar cambios.", "A restore point would be created before applying changes."));
                resuelto = true;
                return true;
            }

            if (estado != null) estado(L.T("Creando punto de restauración (puede tardar un minuto)…", "Creating restore point (this may take a minute)…"));
            Registro.Info(L.T("Creando punto de restauración…", "Creating restore point…"));
            string salida = "";
            await Task.Run(delegate
            {
                try { Sistema.PowerShell(Script, out salida); }
                catch (Exception ex) { salida = "RESULTADO:ERROR " + ex.Message; }
            });
            if (estado != null) estado("");

            if (salida.Contains("RESULTADO:OK"))
            {
                Registro.Info(L.T("Punto de restauración creado.", "Restore point created."));
                resuelto = true;
                return true;
            }

            string motivo = salida.Trim();
            int i = motivo.IndexOf("RESULTADO:ERROR", StringComparison.Ordinal);
            if (i >= 0) motivo = motivo.Substring(i + "RESULTADO:ERROR".Length).Trim();
            Registro.Error(L.T("No se pudo crear el punto de restauración: ", "Could not create the restore point: ") + motivo);

            DialogResult r = MessageBox.Show(ventana,
                L.T("No se pudo crear el punto de restauración.\n\n", "Could not create the restore point.\n\n") + motivo + L.T(
                "\n\nSuele deberse a que la Protección del sistema está desactivada en C: " +
                "(Panel de control > Sistema > Protección del sistema).\n\n" +
                "Cada ajuste de WindowsAC guarda igualmente su propia copia para deshacerlo.\n" +
                "¿Quieres continuar sin punto de restauración?",
                "\n\nThis is usually because System Protection is turned off on C: " +
                "(Control Panel > System > System Protection).\n\n" +
                "Each WindowsAC tweak still saves its own backup so it can be undone.\n" +
                "Do you want to continue without a restore point?"),
                L.T("Punto de restauración", "Restore point"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (r == DialogResult.Yes)
            {
                Registro.Aviso(L.T("El usuario decidió continuar sin punto de restauración.", "The user chose to continue without a restore point."));
                resuelto = true;
                return true;
            }
            return false;
        }
    }
}
