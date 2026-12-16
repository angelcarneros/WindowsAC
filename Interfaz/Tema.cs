using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WindowsAC.Interfaz
{
    /// <summary>Paleta «Premium Purple», fuentes y fábricas de controles.</summary>
    public static class Tema
    {
        // ---- Paleta ----
        public static readonly Color Fondo = Hex("#09090B");
        public static readonly Color Barra = Hex("#0D0D10");
        public static readonly Color Superficie = Hex("#18181B");
        public static readonly Color SuperficieAlta = Hex("#222226");
        public static readonly Color Borde = Hex("#27272A");
        public static readonly Color Acento = Hex("#A78BFA");
        public static readonly Color AcentoFuerte = Hex("#8B5CF6");
        public static readonly Color AcentoOscuro = Hex("#6D28D9");
        public static readonly Color AcentoSuave = Hex("#221B33");
        public static readonly Color Texto = Hex("#FAFAFA");
        public static readonly Color TextoSuave = Hex("#A1A1AA");
        public static readonly Color TextoTenue = Hex("#71717A");
        public static readonly Color Exito = Hex("#4ADE80");
        public static readonly Color Aviso = Hex("#FBBF24");
        public static readonly Color Peligro = Hex("#F87171");
        public static readonly Color Pendiente = Aviso;
        public static readonly Color FondoConsola = Hex("#0E0E11");

        // ---- Fuentes ----
        private static readonly string Familia = Existe("Segoe UI Variable Text") ? "Segoe UI Variable Text" : "Segoe UI";
        private static readonly string FamiliaTitulo = Existe("Segoe UI Variable Display") ? "Segoe UI Variable Display" : "Segoe UI";
        private static readonly string FamiliaIconos = Existe("Segoe Fluent Icons") ? "Segoe Fluent Icons" : "Segoe MDL2 Assets";

        public static readonly Font Normal = new Font(Familia, 9.75f);
        public static readonly Font Pequena = new Font(Familia, 8.75f);
        public static readonly Font Mini = new Font(Familia, 7.75f, FontStyle.Bold);
        public static readonly Font Negrita = new Font(Familia, 10f, FontStyle.Bold);
        public static readonly Font Subtitulo = new Font(FamiliaTitulo, 12.5f, FontStyle.Bold);
        public static readonly Font Titulo = new Font(FamiliaTitulo, 20f, FontStyle.Bold);
        public static readonly Font Cifra = new Font(FamiliaTitulo, 21f, FontStyle.Bold);
        public static readonly Font Marca = new Font(FamiliaTitulo, 13.5f, FontStyle.Bold);
        public static readonly Font Mono = new Font("Consolas", 9.5f);
        public static readonly Font Iconos = new Font(FamiliaIconos, 11f);
        public static readonly Font IconosGrandes = new Font(FamiliaIconos, 15f);

        // Glifos de Segoe MDL2 / Fluent Icons
        public const string IcoInicio = "";
        public const string IcoBorrar = "";
        public const string IcoCarpeta = "";
        public const string IcoCodigo = "";
        public const string IcoApps = "";
        public const string IcoEncendido = "";
        public const string IcoReloj = "";
        public const string IcoCandado = "";
        public const string IcoVelocidad = "";
        public const string IcoAjustes = "";
        public const string IcoPincel = "";
        public const string IcoReparar = "";
        public const string IcoHistorial = "";
        public const string IcoDisco = "";
        public const string IcoMemoria = "";
        public const string IcoEscudo = "";
        public const string IcoBuscar = "";
        public const string IcoCheck = "";
        public const string IcoAviso = "";
        public const string IcoFlecha = "";
        public const string IcoEstrella = "";
        public const string IcoPc = "";
        public const string IcoChispa = "";

        public static Color Hex(string hex)
        {
            int v = Convert.ToInt32(hex.TrimStart('#'), 16);
            return Color.FromArgb((v >> 16) & 255, (v >> 8) & 255, v & 255);
        }

        public static Color Mezcla(Color a, Color b, float t)
        {
            return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }

        private static bool Existe(string familia)
        {
            try { return FontFamily.Families.Any(f => f.Name.Equals(familia, StringComparison.OrdinalIgnoreCase)); }
            catch { return false; }
        }

        public static GraphicsPath Redondeado(Rectangle r, int radio)
        {
            GraphicsPath p = new GraphicsPath();
            int d = Math.Max(1, Math.Min(radio * 2, Math.Min(r.Width, r.Height)));
            p.AddArc(r.Left, r.Top, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Top, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        // ---- Fábricas ----

        public static BotonAC Boton(string texto, bool primario, EventHandler alPulsar)
        {
            BotonAC b = new BotonAC(texto, primario ? EstiloBoton.Primario : EstiloBoton.Secundario);
            if (alPulsar != null) b.Click += alPulsar;
            return b;
        }

        public static FlowLayoutPanel BarraBotones()
        {
            FlowLayoutPanel f = new FlowLayoutPanel();
            f.Dock = DockStyle.Top;
            f.AutoSize = true;
            f.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            f.WrapContents = true;
            f.BackColor = Color.Transparent;
            f.Padding = new Padding(0, 0, 0, 12);
            return f;
        }

        public static Label EtiquetaEstado()
        {
            Label l = new Label();
            l.AutoSize = true;
            l.ForeColor = TextoSuave;
            l.BackColor = Color.Transparent;
            l.Margin = new Padding(8, 9, 0, 0);
            return l;
        }

        public static Label Nota(string texto)
        {
            Label l = new Label();
            l.Text = texto;
            l.Dock = DockStyle.Bottom;
            l.AutoSize = false;
            l.Height = 42;
            l.ForeColor = TextoTenue;
            l.BackColor = Color.Transparent;
            l.Font = Pequena;
            l.Padding = new Padding(2, 8, 0, 0);
            return l;
        }

        public static Label Etiqueta(string texto, Font fuente, Color color)
        {
            Label l = new Label();
            l.Text = texto;
            l.Font = fuente;
            l.ForeColor = color;
            l.BackColor = Color.Transparent;
            l.AutoSize = true;
            return l;
        }

        public static CheckBox Casilla(string texto)
        {
            CheckBox c = new CheckBox();
            c.Text = texto;
            c.AutoSize = true;
            c.ForeColor = TextoSuave;
            c.BackColor = Color.Transparent;
            c.FlatStyle = FlatStyle.Flat;
            c.FlatAppearance.BorderColor = Borde;
            c.FlatAppearance.CheckedBackColor = AcentoFuerte;
            c.Margin = new Padding(10, 8, 0, 0);
            c.Cursor = Cursors.Hand;
            return c;
        }

        public static CajaTexto Buscador(string marcador, int ancho)
        {
            CajaTexto c = new CajaTexto(marcador);
            c.Width = ancho;
            c.Margin = new Padding(8, 0, 0, 0);
            return c;
        }

        public static ListView Lista(bool casillas, params string[] columnas)
        {
            ListView lv = new ListView();
            lv.Dock = DockStyle.Fill;
            lv.View = View.Details;
            lv.FullRowSelect = true;
            lv.CheckBoxes = casillas;
            lv.HideSelection = false;
            lv.BorderStyle = BorderStyle.None;
            lv.BackColor = Superficie;
            lv.ForeColor = Texto;
            lv.Font = Normal;
            lv.OwnerDraw = true;
            lv.DrawColumnHeader += DibujarCabecera;
            lv.DrawItem += delegate(object s, DrawListViewItemEventArgs e) { e.DrawDefault = true; };
            lv.DrawSubItem += delegate(object s, DrawListViewSubItemEventArgs e) { e.DrawDefault = true; };
            lv.HandleCreated += delegate { ModoOscuro(lv.Handle); CabeceraOscura(lv); };
            foreach (string c in columnas) lv.Columns.Add(c);
            return lv;
        }

        private static void DibujarCabecera(object sender, DrawListViewColumnHeaderEventArgs e)
        {
            ListView lv = (ListView)sender;
            using (SolidBrush f = new SolidBrush(Barra)) e.Graphics.FillRectangle(f, e.Bounds);
            using (Pen p = new Pen(Borde)) e.Graphics.DrawLine(p, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
            Rectangle r = new Rectangle(e.Bounds.X + 8, e.Bounds.Y, e.Bounds.Width - 12, e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, e.Header.Text, Pequena, r, TextoSuave,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            if (e.ColumnIndex == lv.Columns.Count - 1)
            {
                // Relleno a la derecha de la última columna.
                int x = e.Bounds.Right;
                using (SolidBrush f = new SolidBrush(Barra)) e.Graphics.FillRectangle(f, x, e.Bounds.Y, lv.Width, e.Bounds.Height);
            }
        }

        /// <summary>Envuelve un control en una tarjeta redondeada que ocupa todo el espacio.</summary>
        public static Tarjeta Envolver(Control c)
        {
            Tarjeta t = new Tarjeta();
            t.Dock = DockStyle.Fill;
            t.Padding = new Padding(6, 6, 6, 6);
            c.Dock = DockStyle.Fill;
            t.Controls.Add(c);
            return t;
        }

        /// <summary>Ajusta columnas al contenido (con tope) y estira la última.</summary>
        public static void AjustarColumnas(ListView lv)
        {
            if (lv.Columns.Count == 0) return;
            int max = lv.LogicalToDeviceUnits(420);
            lv.BeginUpdate();
            for (int i = 0; i < lv.Columns.Count; i++)
            {
                lv.AutoResizeColumn(i, ColumnHeaderAutoResizeStyle.HeaderSize);
                int cabecera = lv.Columns[i].Width + lv.LogicalToDeviceUnits(10);
                if (lv.Items.Count > 0)
                {
                    lv.AutoResizeColumn(i, ColumnHeaderAutoResizeStyle.ColumnContent);
                    lv.Columns[i].Width = Math.Min(max, Math.Max(cabecera, lv.Columns[i].Width + lv.LogicalToDeviceUnits(10)));
                }
                else
                {
                    lv.Columns[i].Width = cabecera;
                }
            }
            lv.EndUpdate();
        }

        public static List<T> Marcados<T>(ListView lv) where T : class
        {
            List<T> l = new List<T>();
            foreach (ListViewItem it in lv.CheckedItems)
            {
                T t = it.Tag as T;
                if (t != null) l.Add(t);
            }
            return l;
        }

        public static List<T> Seleccionados<T>(ListView lv) where T : class
        {
            List<T> l = new List<T>();
            foreach (ListViewItem it in lv.SelectedItems)
            {
                T t = it.Tag as T;
                if (t != null) l.Add(t);
            }
            return l;
        }

        /// <summary>Panel para una pestaña de <see cref="Pestanas"/>.</summary>
        public static Panel Pestana(string titulo)
        {
            Panel p = new Panel();
            p.Text = titulo;
            p.BackColor = Fondo;
            p.Padding = new Padding(0, 12, 0, 0);
            return p;
        }

        public static TextBox Consola()
        {
            TextBox t = new TextBox();
            t.Multiline = true;
            t.ReadOnly = true;
            t.ScrollBars = ScrollBars.Both;
            t.WordWrap = false;
            t.Dock = DockStyle.Fill;
            t.Font = Mono;
            t.BorderStyle = BorderStyle.None;
            t.BackColor = FondoConsola;
            t.ForeColor = Hex("#D4D4D8");
            t.HandleCreated += delegate { ModoOscuro(t.Handle); };
            return t;
        }

        public static ContextMenuStrip Menu()
        {
            ContextMenuStrip m = new ContextMenuStrip();
            m.Renderer = new ToolStripProfessionalRenderer(new ColoresMenu());
            m.BackColor = Superficie;
            m.ForeColor = Texto;
            m.Font = Normal;
            m.ShowImageMargin = false;
            return m;
        }

        // ---- Modo oscuro nativo (barras de desplazamiento y barra de título) ----

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hWnd, string pszSubAppName, string pszSubIdList);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int valor, int tamano);

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);

        /// <summary>Tema oscuro para la zona de la cabecera que queda a la derecha de la última columna.</summary>
        private static void CabeceraOscura(ListView lv)
        {
            try
            {
                IntPtr cab = SendMessage(lv.Handle, 0x101F, IntPtr.Zero, IntPtr.Zero); // LVM_GETHEADER
                if (cab != IntPtr.Zero) SetWindowTheme(cab, "DarkMode_ItemsView", null);
            }
            catch { }
        }

        public static void ModoOscuro(IntPtr h)
        {
            try { SetWindowTheme(h, "DarkMode_Explorer", null); }
            catch { }
        }

        public static void TituloOscuro(Form f)
        {
            try
            {
                int si = 1;
                DwmSetWindowAttribute(f.Handle, 20, ref si, 4); // modo oscuro
                int color = (Fondo.B << 16) | (Fondo.G << 8) | Fondo.R;
                DwmSetWindowAttribute(f.Handle, 35, ref color, 4); // color del título (Windows 11)
                int borde = (Borde.B << 16) | (Borde.G << 8) | Borde.R;
                DwmSetWindowAttribute(f.Handle, 34, ref borde, 4);
                int texto = (Texto.B << 16) | (Texto.G << 8) | Texto.R;
                DwmSetWindowAttribute(f.Handle, 36, ref texto, 4);
            }
            catch { }
        }
    }

    public class ColoresMenu : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground { get { return Tema.Superficie; } }
        public override Color MenuBorder { get { return Tema.Borde; } }
        public override Color MenuItemBorder { get { return Tema.AcentoSuave; } }
        public override Color MenuItemSelected { get { return Tema.AcentoSuave; } }
        public override Color ImageMarginGradientBegin { get { return Tema.Superficie; } }
        public override Color ImageMarginGradientMiddle { get { return Tema.Superficie; } }
        public override Color ImageMarginGradientEnd { get { return Tema.Superficie; } }
        public override Color SeparatorDark { get { return Tema.Borde; } }
        public override Color SeparatorLight { get { return Tema.Borde; } }
    }
}
