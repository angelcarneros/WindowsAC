using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Win32;

namespace WindowsAC.Nucleo
{
    public class ElementoInicio
    {
        public string Nombre;
        public string Comando;
        public string Origen;
        public bool Activado;

        // Dónde guarda Windows el estado activado/desactivado (lo mismo que usa el Administrador de tareas).
        public RegistryHive HiveAprobado;
        public string ClaveAprobado;
        public string ValorAprobado;
    }

    /// <summary>
    /// Programas de inicio. Se activan/desactivan con las claves StartupApproved, igual que el
    /// Administrador de tareas: no se borra nada, así que siempre se puede volver atrás.
    /// </summary>
    public static class Inicio
    {
        private const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunWow = @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run";
        private const string Aprobado = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\";

        public static List<ElementoInicio> Listar()
        {
            List<ElementoInicio> lista = new List<ElementoInicio>();

            LeerRun(lista, RegistryHive.CurrentUser, Run, L.T("Registro (usuario)", "Registry (user)"), Aprobado + "Run");
            LeerRun(lista, RegistryHive.LocalMachine, Run, L.T("Registro (todos los usuarios)", "Registry (all users)"), Aprobado + "Run");
            LeerRun(lista, RegistryHive.LocalMachine, RunWow, L.T("Registro (todos, 32 bits)", "Registry (all users, 32-bit)"), Aprobado + "Run32");

            LeerCarpeta(lista, Environment.GetFolderPath(Environment.SpecialFolder.Startup),
                RegistryHive.CurrentUser, L.T("Carpeta Inicio (usuario)", "Startup folder (user)"));
            LeerCarpeta(lista, Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup),
                RegistryHive.LocalMachine, L.T("Carpeta Inicio (todos los usuarios)", "Startup folder (all users)"));

            lista.Sort(delegate(ElementoInicio a, ElementoInicio b)
            {
                return string.Compare(a.Nombre, b.Nombre, StringComparison.CurrentCultureIgnoreCase);
            });
            return lista;
        }

        private static void LeerRun(List<ElementoInicio> lista, RegistryHive hive, string ruta, string origen, string claveAprobado)
        {
            using (RegistryKey b = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64))
            using (RegistryKey k = b.OpenSubKey(ruta, false))
            {
                if (k == null) return;
                foreach (string nombre in k.GetValueNames())
                {
                    if (string.IsNullOrEmpty(nombre)) continue;
                    object v = k.GetValue(nombre);
                    ElementoInicio e = new ElementoInicio();
                    e.Nombre = nombre;
                    e.Comando = v == null ? "" : v.ToString();
                    e.Origen = origen;
                    e.HiveAprobado = hive;
                    e.ClaveAprobado = claveAprobado;
                    e.ValorAprobado = nombre;
                    e.Activado = LeerAprobado(e);
                    lista.Add(e);
                }
            }
        }

        private static void LeerCarpeta(List<ElementoInicio> lista, string carpeta, RegistryHive hive, string origen)
        {
            if (string.IsNullOrEmpty(carpeta) || !Directory.Exists(carpeta)) return;
            string[] archivos;
            try { archivos = Directory.GetFiles(carpeta); }
            catch { return; }
            foreach (string f in archivos)
            {
                string nombre = Path.GetFileName(f);
                if (nombre.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;
                ElementoInicio e = new ElementoInicio();
                e.Nombre = Path.GetFileNameWithoutExtension(f);
                e.Comando = f;
                e.Origen = origen;
                e.HiveAprobado = hive;
                e.ClaveAprobado = Aprobado + "StartupFolder";
                e.ValorAprobado = nombre;
                e.Activado = LeerAprobado(e);
                lista.Add(e);
            }
        }

        private static bool LeerAprobado(ElementoInicio e)
        {
            using (RegistryKey b = RegistryKey.OpenBaseKey(e.HiveAprobado, RegistryView.Registry64))
            using (RegistryKey k = b.OpenSubKey(e.ClaveAprobado, false))
            {
                if (k == null) return true;
                byte[] datos = k.GetValue(e.ValorAprobado) as byte[];
                if (datos == null || datos.Length == 0) return true;
                return (datos[0] & 1) == 0; // 02/06 = activado, 03/07 = desactivado
            }
        }

        public static void CambiarEstado(ElementoInicio e, bool activar)
        {
            string accion = (activar ? L.T("Activar inicio de '", "Enable startup of '") : L.T("Desactivar inicio de '", "Disable startup of '")) + e.Nombre + "' (" + e.Origen + ")";
            if (Sistema.Simulacion)
            {
                Registro.Info(accion);
                return;
            }

            byte[] datos = new byte[12];
            if (activar)
            {
                datos[0] = 0x02;
            }
            else
            {
                datos[0] = 0x03;
                byte[] fecha = BitConverter.GetBytes(DateTime.UtcNow.ToFileTimeUtc());
                Array.Copy(fecha, 0, datos, 4, 8);
            }

            using (RegistryKey b = RegistryKey.OpenBaseKey(e.HiveAprobado, RegistryView.Registry64))
            using (RegistryKey k = b.CreateSubKey(e.ClaveAprobado))
            {
                k.SetValue(e.ValorAprobado, datos, RegistryValueKind.Binary);
            }
            e.Activado = activar;
            Registro.Info(accion + L.T(": hecho. Comando: ", ": done. Command: ") + e.Comando);
        }
    }
}
