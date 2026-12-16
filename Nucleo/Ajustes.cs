using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace WindowsAC.Nucleo
{
    /// <summary>Una acción atómica y reversible dentro de un ajuste.</summary>
    public abstract class Paso
    {
        /// <summary>Identificador estable: se usa para guardar y recuperar la copia.</summary>
        public abstract string Clave { get; }

        /// <summary>Estado actual serializado en una línea (para poder deshacer).</summary>
        public abstract string Capturar();

        public abstract void Aplicar();

        /// <summary>Vuelve al estado guardado; si copia es null, a los valores por defecto de Windows.</summary>
        public abstract void Restaurar(string copia);

        /// <summary>true/false si se puede saber; null si no aplica en este equipo.</summary>
        public virtual bool? EstaAplicado() { return null; }

        protected static string B64(string s) { return Convert.ToBase64String(Encoding.UTF8.GetBytes(s)); }
        protected static string DeB64(string s) { return Encoding.UTF8.GetString(Convert.FromBase64String(s)); }
    }

    // ------------------------------------------------------------------ Registro

    public class PasoRegistro : Paso
    {
        /// <summary>Valor por defecto especial: al deshacer sin copia, borrar la clave entera.</summary>
        public static readonly object BorrarClave = new object();

        private readonly RegistryHive hive;
        private readonly string ruta;
        private readonly string nombre;
        private readonly RegistryValueKind tipo;
        private readonly object valor;
        private readonly object porDefecto;
        private bool soloSiExiste;

        public PasoRegistro(RegistryHive hive, string ruta, string nombre, RegistryValueKind tipo, object valor, object porDefecto)
        {
            this.hive = hive;
            this.ruta = ruta;
            this.nombre = nombre;
            this.tipo = tipo;
            this.valor = valor;
            this.porDefecto = porDefecto;
        }

        /// <summary>No crear la clave si no existe (p. ej. servicios que no están instalados).</summary>
        public PasoRegistro SoloSiExisteLaClave()
        {
            soloSiExiste = true;
            return this;
        }

        public string Ruta { get { return ruta; } }
        public RegistryHive Hive { get { return hive; } }

        public override string Clave
        {
            get
            {
                string h = hive == RegistryHive.LocalMachine ? "HKLM" : hive == RegistryHive.CurrentUser ? "HKCU" : hive.ToString();
                return "reg:" + h + "\\" + ruta + "\\" + (nombre.Length == 0 ? L.T("(predeterminado)", "(default)") : nombre);
            }
        }

        private RegistryKey Base()
        {
            return RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
        }

        public bool ClaveExiste()
        {
            using (RegistryKey b = Base())
            using (RegistryKey k = b.OpenSubKey(ruta, false))
            {
                return k != null;
            }
        }

        public override string Capturar()
        {
            using (RegistryKey b = Base())
            {
                using (RegistryKey k = b.OpenSubKey(ruta, false))
                {
                    if (k != null)
                    {
                        object v = k.GetValue(nombre, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                        if (v == null) return "-";
                        RegistryValueKind kind = k.GetValueKind(nombre);
                        return ((int)kind).ToString(CultureInfo.InvariantCulture) + ":" + Serializar(kind, v);
                    }
                }
                // La clave no existe: se guarda el primer antepasado que falta para borrarlo al deshacer.
                string[] partes = ruta.Split('\\');
                string acumulado = "";
                foreach (string p in partes)
                {
                    acumulado = acumulado.Length == 0 ? p : acumulado + "\\" + p;
                    using (RegistryKey k = b.OpenSubKey(acumulado, false))
                    {
                        if (k == null) return "!" + acumulado;
                    }
                }
                return "-";
            }
        }

        public override void Aplicar()
        {
            if (soloSiExiste && !ClaveExiste())
            {
                Registro.Info(L.T("  (se omite ", "  (skipping ") + Clave + L.T(": no existe en este equipo)", ": not present on this PC)"));
                return;
            }
            Escribir(valor, tipo);
        }

        public override void Restaurar(string copia)
        {
            if (copia == null)
            {
                if (porDefecto == BorrarClave) BorrarArbol(ruta);
                else if (porDefecto == null) BorrarValor();
                else
                {
                    if (soloSiExiste && !ClaveExiste()) return;
                    Escribir(porDefecto, tipo);
                }
                return;
            }
            if (copia == "-")
            {
                BorrarValor();
                return;
            }
            if (copia.StartsWith("!"))
            {
                // La clave la creó WindowsAC: se quita el valor y las claves que hayan quedado vacías,
                // sin tocar nada que otro ajuste o programa haya escrito después.
                BorrarValor();
                BorrarClavesVacias(copia.Substring(1));
                return;
            }
            int i = copia.IndexOf(':');
            RegistryValueKind kind = (RegistryValueKind)int.Parse(copia.Substring(0, i), CultureInfo.InvariantCulture);
            Escribir(Deserializar(kind, copia.Substring(i + 1)), kind);
        }

        public override bool? EstaAplicado()
        {
            using (RegistryKey b = Base())
            using (RegistryKey k = b.OpenSubKey(ruta, false))
            {
                if (k == null) return soloSiExiste ? (bool?)null : false;
                object v = k.GetValue(nombre, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                if (v == null) return false;
                return Iguales(valor, v);
            }
        }

        private void Escribir(object v, RegistryValueKind kind)
        {
            if (Sistema.Simulacion)
            {
                Registro.Info(L.T("  Escribiría ", "  Would write ") + Clave + " = " + Mostrar(v));
                return;
            }
            using (RegistryKey b = Base())
            using (RegistryKey k = b.CreateSubKey(ruta))
            {
                k.SetValue(nombre, v, kind);
            }
        }

        private void BorrarValor()
        {
            if (Sistema.Simulacion)
            {
                Registro.Info(L.T("  Borraría el valor ", "  Would delete value ") + Clave);
                return;
            }
            using (RegistryKey b = Base())
            using (RegistryKey k = b.OpenSubKey(ruta, true))
            {
                if (k != null) k.DeleteValue(nombre, false);
            }
        }

        private void BorrarArbol(string subclave)
        {
            if (Sistema.Simulacion)
            {
                Registro.Info(L.T("  Borraría la clave ", "  Would delete key ") + subclave);
                return;
            }
            using (RegistryKey b = Base())
            {
                b.DeleteSubKeyTree(subclave, false);
            }
        }

        private void BorrarClavesVacias(string tope)
        {
            if (Sistema.Simulacion)
            {
                Registro.Info(L.T("  Borraría las claves vacías hasta ", "  Would delete empty keys up to ") + tope);
                return;
            }
            using (RegistryKey b = Base())
            {
                string actual = ruta;
                while (actual.Length >= tope.Length)
                {
                    using (RegistryKey k = b.OpenSubKey(actual, false))
                    {
                        if (k != null && (k.SubKeyCount > 0 || k.ValueCount > 0)) return;
                    }
                    b.DeleteSubKey(actual, false);
                    int i = actual.LastIndexOf('\\');
                    if (i < 0) return;
                    actual = actual.Substring(0, i);
                }
            }
        }

        private static string Mostrar(object v)
        {
            string[] arr = v as string[];
            return arr != null ? string.Join(" | ", arr) : Convert.ToString(v, CultureInfo.InvariantCulture);
        }

        private static bool Iguales(object a, object b)
        {
            string[] aa = a as string[];
            string[] bb = b as string[];
            if (aa != null || bb != null)
            {
                // Windows a veces guarda como REG_SZ lo que normalmente es REG_MULTI_SZ (p. ej. PagingFiles).
                if (aa == null && a is string) aa = new[] { (string)a };
                if (bb == null && b is string) bb = new[] { (string)b };
                return aa != null && bb != null &&
                       aa.Where(x => x.Length > 0).SequenceEqual(bb.Where(x => x.Length > 0), StringComparer.OrdinalIgnoreCase);
            }
            return string.Equals(Convert.ToString(a, CultureInfo.InvariantCulture),
                Convert.ToString(b, CultureInfo.InvariantCulture), StringComparison.OrdinalIgnoreCase);
        }

        private static string Serializar(RegistryValueKind kind, object v)
        {
            switch (kind)
            {
                case RegistryValueKind.DWord:
                    return Convert.ToInt32(v).ToString(CultureInfo.InvariantCulture);
                case RegistryValueKind.QWord:
                    return Convert.ToInt64(v).ToString(CultureInfo.InvariantCulture);
                case RegistryValueKind.MultiString:
                    return B64(string.Join("\0", (string[])v));
                case RegistryValueKind.Binary:
                    return Convert.ToBase64String((byte[])v);
                default:
                    return B64(Convert.ToString(v, CultureInfo.InvariantCulture));
            }
        }

        private static object Deserializar(RegistryValueKind kind, string s)
        {
            switch (kind)
            {
                case RegistryValueKind.DWord:
                    return int.Parse(s, CultureInfo.InvariantCulture);
                case RegistryValueKind.QWord:
                    return long.Parse(s, CultureInfo.InvariantCulture);
                case RegistryValueKind.MultiString:
                    string t = DeB64(s);
                    return t.Length == 0 ? new string[0] : t.Split('\0');
                case RegistryValueKind.Binary:
                    return Convert.FromBase64String(s);
                default:
                    return DeB64(s);
            }
        }
    }

    // ------------------------------------------------------------------ Servicios

    /// <summary>Cambia el tipo de inicio de un servicio (2 automático, 3 manual, 4 desactivado).</summary>
    public class PasoServicio : Paso
    {
        private readonly string servicio;
        private readonly int inicio;
        private readonly PasoRegistro registro;

        public PasoServicio(string servicio, int inicio, int porDefecto)
        {
            this.servicio = servicio;
            this.inicio = inicio;
            registro = new PasoRegistro(RegistryHive.LocalMachine, @"SYSTEM\CurrentControlSet\Services\" + servicio,
                "Start", RegistryValueKind.DWord, inicio, porDefecto).SoloSiExisteLaClave();
        }

        public override string Clave { get { return "servicio:" + servicio; } }

        public override string Capturar() { return registro.Capturar(); }

        public override void Aplicar()
        {
            registro.Aplicar();
            if (inicio == 4 && !Sistema.Simulacion && registro.ClaveExiste())
            {
                string s;
                Sistema.Ejecutar(Sistema.RutaSistema("sc.exe"), "stop " + servicio, out s);
            }
        }

        public override void Restaurar(string copia)
        {
            // Un "!" significaría que el servicio no existía: no hay nada que restaurar.
            if (copia != null && copia.StartsWith("!")) return;
            registro.Restaurar(copia);
        }

        public override bool? EstaAplicado() { return registro.EstaAplicado(); }
    }

    // ------------------------------------------------------------------ Tareas programadas

    public class PasoTarea : Paso
    {
        private readonly string ruta;

        public PasoTarea(string rutaCompleta) { ruta = rutaCompleta; }

        public override string Clave { get { return "tarea:" + ruta; } }

        public override string Capturar()
        {
            TareaProgramada t = Tareas.Buscar(ruta);
            return t == null ? "-" : t.Estado;
        }

        public override void Aplicar()
        {
            TareaProgramada t = Tareas.Buscar(ruta);
            if (t == null)
            {
                Registro.Info(L.T("  (se omite la tarea ", "  (skipping task ") + ruta + L.T(": no existe en este equipo)", ": not present on this PC)"));
                return;
            }
            if (!t.Deshabilitada) Tareas.CambiarEstado(t, false);
        }

        public override void Restaurar(string copia)
        {
            TareaProgramada t = Tareas.Buscar(ruta);
            if (t == null) return;
            bool activar = copia == null || (copia != "Disabled" && copia != "-");
            if (activar && t.Deshabilitada) Tareas.CambiarEstado(t, true);
        }

        public override bool? EstaAplicado()
        {
            TareaProgramada t = Tareas.Buscar(ruta);
            return t == null ? (bool?)null : t.Deshabilitada;
        }
    }

    /// <summary>Desactiva todas las tareas cuyo nombre coincide con un patrón (útil para NVIDIA, que añade GUIDs).</summary>
    public class PasoTareasPatron : Paso
    {
        private readonly Regex patron;
        private readonly string id;

        public PasoTareasPatron(string id, string expresion)
        {
            this.id = id;
            patron = new Regex(expresion, RegexOptions.IgnoreCase);
        }

        public override string Clave { get { return "tareas:" + id; } }

        private List<TareaProgramada> Coincidentes()
        {
            return Tareas.Listar(false).Where(t => patron.IsMatch(t.Nombre)).ToList();
        }

        public override string Capturar()
        {
            return B64(string.Join("\n", Coincidentes().Select(t => t.RutaCompleta + "\t" + t.Estado).ToArray()));
        }

        public override void Aplicar()
        {
            List<TareaProgramada> lista = Coincidentes();
            if (lista.Count == 0) Registro.Info(L.T("  (no hay tareas que coincidan con ", "  (no tasks match ") + id + ")");
            foreach (TareaProgramada t in lista)
            {
                if (!t.Deshabilitada) Tareas.CambiarEstado(t, false);
            }
        }

        public override void Restaurar(string copia)
        {
            Dictionary<string, string> antes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (copia != null)
            {
                foreach (string linea in DeB64(copia).Split('\n'))
                {
                    int i = linea.IndexOf('\t');
                    if (i > 0) antes[linea.Substring(0, i)] = linea.Substring(i + 1);
                }
            }
            foreach (TareaProgramada t in Coincidentes())
            {
                string estado;
                bool activar = copia == null || !antes.TryGetValue(t.RutaCompleta, out estado) || estado != "Disabled";
                if (activar && t.Deshabilitada) Tareas.CambiarEstado(t, true);
            }
        }

        public override bool? EstaAplicado()
        {
            List<TareaProgramada> lista = Coincidentes();
            if (lista.Count == 0) return null;
            return lista.All(t => t.Deshabilitada);
        }
    }

    // ------------------------------------------------------------------ Energía

    public class PasoPlanEnergia : Paso
    {
        public const string AltoRendimiento = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";
        public const string Equilibrado = "381b4222-f694-41f0-9685-ff5bb260df2e";
        private static readonly Regex Guid = new Regex("[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}");

        public override string Clave { get { return "energia:plan"; } }

        private static string Powercfg(string args)
        {
            string s;
            Sistema.Ejecutar(Sistema.RutaSistema("powercfg.exe"), args, Sistema.CodificacionOem(), out s);
            return s;
        }

        public override string Capturar()
        {
            Match m = Guid.Match(Powercfg("/getactivescheme"));
            return m.Success ? m.Value : Equilibrado;
        }

        public override void Aplicar()
        {
            if (Sistema.Simulacion)
            {
                Registro.Info(L.T("  Activaría el plan de energía Alto rendimiento", "  Would activate the High performance power plan"));
                return;
            }
            string plan = AltoRendimiento;
            if (Powercfg("/list").IndexOf(AltoRendimiento, StringComparison.OrdinalIgnoreCase) < 0)
            {
                // En muchos portátiles el plan está oculto: se crea una copia.
                Match m = Guid.Match(Powercfg("-duplicatescheme " + AltoRendimiento));
                if (!m.Success) throw new InvalidOperationException(L.T("Este equipo no ofrece el plan Alto rendimiento.", "This PC doesn't offer the High performance plan."));
                plan = m.Value;
            }
            Powercfg("/setactive " + plan);
        }

        public override void Restaurar(string copia)
        {
            string plan = copia ?? Equilibrado;
            if (Sistema.Simulacion)
            {
                Registro.Info(L.T("  Activaría el plan de energía ", "  Would activate power plan ") + plan);
                return;
            }
            Powercfg("/setactive " + plan);
        }
    }

    public class PasoHibernacion : Paso
    {
        private readonly PasoRegistro lectura = new PasoRegistro(RegistryHive.LocalMachine,
            @"SYSTEM\CurrentControlSet\Control\Power", "HibernateEnabled", RegistryValueKind.DWord, 0, null);

        public override string Clave { get { return "energia:hibernacion"; } }

        public override string Capturar()
        {
            bool? apagada = lectura.EstaAplicado();
            return apagada == true ? "0" : "1";
        }

        public override void Aplicar() { Powercfg("/hibernate off"); }

        public override void Restaurar(string copia)
        {
            if (copia == "0") return; // ya estaba desactivada antes
            Powercfg("/hibernate on");
        }

        public override bool? EstaAplicado() { return lectura.EstaAplicado(); }

        private static void Powercfg(string args)
        {
            if (Sistema.Simulacion)
            {
                Registro.Info(L.T("  Ejecutaría powercfg ", "  Would run powercfg ") + args);
                return;
            }
            string s;
            int c = Sistema.Ejecutar(Sistema.RutaSistema("powercfg.exe"), args, Sistema.CodificacionOem(), out s);
            if (c != 0) throw new InvalidOperationException(s.Trim());
        }
    }

    // ------------------------------------------------------------------ Ajuste y gestor

    public class Ajuste
    {
        public string Id;
        public string Categoria;
        public string Grupo;
        public string Nombre;
        public string Descripcion;
        public bool Recomendado;
        public string Aviso; // p. ej. "Requiere reiniciar"
        public List<Paso> Pasos = new List<Paso>();
    }

    /// <summary>
    /// Aplica y deshace ajustes. Antes de aplicar uno, guarda el estado original de cada paso en
    /// Escritorio\Backups WindowsAC\copias\&lt;id&gt;.txt. Deshacer restaura ese estado exacto; si no hay copia,
    /// vuelve a los valores por defecto de Windows.
    /// </summary>
    public static class GestorAjustes
    {
        private static string RutaCopia(Ajuste a)
        {
            return Path.Combine(Sistema.CarpetaCopias, a.Id + ".txt");
        }

        public static bool TieneCopia(Ajuste a)
        {
            return File.Exists(RutaCopia(a));
        }

        public static bool EstaAplicado(Ajuste a)
        {
            bool alguno = false;
            foreach (Paso p in a.Pasos)
            {
                bool? r;
                try { r = p.EstaAplicado(); }
                catch { r = null; }
                if (r.HasValue)
                {
                    alguno = true;
                    if (!r.Value) return false;
                }
            }
            return alguno || TieneCopia(a);
        }

        public static List<string> Aplicar(Ajuste a)
        {
            List<string> errores = new List<string>();
            Registro.Info(L.T("Aplicando ajuste: ", "Applying tweak: ") + a.Nombre);
            string ruta = RutaCopia(a);
            if (!File.Exists(ruta))
            {
                List<string> lineas = new List<string>();
                lineas.Add("# Copia de WindowsAC para el ajuste '" + a.Nombre + "' - " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                foreach (Paso p in a.Pasos)
                {
                    try { lineas.Add(p.Clave + "\t" + p.Capturar()); }
                    catch (Exception ex) { Registro.Aviso(L.T("  No se pudo guardar el estado de ", "  Could not save the state of ") + p.Clave + ": " + ex.Message); }
                }
                if (!Sistema.Simulacion)
                {
                    Directory.CreateDirectory(Sistema.CarpetaCopias);
                    File.WriteAllLines(ruta, lineas.ToArray(), Encoding.UTF8);
                    Registro.Info(L.T("  Estado original guardado en ", "  Original state saved in ") + ruta);
                }
            }
            foreach (Paso p in a.Pasos)
            {
                try
                {
                    p.Aplicar();
                    Registro.Info("  OK " + p.Clave);
                }
                catch (Exception ex)
                {
                    errores.Add(a.Nombre + " → " + p.Clave + ": " + ex.Message);
                    Registro.Error("  " + p.Clave + ": " + ex.Message);
                }
            }
            return errores;
        }

        public static List<string> Deshacer(Ajuste a)
        {
            List<string> errores = new List<string>();
            string ruta = RutaCopia(a);
            Dictionary<string, string> copia = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            bool hayCopia = File.Exists(ruta);
            if (hayCopia)
            {
                foreach (string linea in File.ReadAllLines(ruta, Encoding.UTF8))
                {
                    if (linea.StartsWith("#")) continue;
                    int i = linea.IndexOf('\t');
                    if (i > 0) copia[linea.Substring(0, i)] = linea.Substring(i + 1);
                }
            }
            Registro.Info(L.T("Deshaciendo ajuste: ", "Undoing tweak: ") + a.Nombre + (hayCopia ? L.T(" (con la copia guardada)", " (using the saved backup)") : L.T(" (sin copia: valores por defecto de Windows)", " (no backup: Windows defaults)")));

            // Se deshace en orden inverso al aplicado.
            for (int i = a.Pasos.Count - 1; i >= 0; i--)
            {
                Paso p = a.Pasos[i];
                string c;
                if (!copia.TryGetValue(p.Clave, out c)) c = null;
                try
                {
                    p.Restaurar(c);
                    Registro.Info(L.T("  Restaurado ", "  Restored ") + p.Clave);
                }
                catch (Exception ex)
                {
                    errores.Add(a.Nombre + " → " + p.Clave + ": " + ex.Message);
                    Registro.Error("  " + p.Clave + ": " + ex.Message);
                }
            }
            if (hayCopia && errores.Count == 0 && !Sistema.Simulacion) File.Delete(ruta);
            return errores;
        }
    }
}
