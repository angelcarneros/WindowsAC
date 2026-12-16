using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WindowsAC.Interfaz
{
    public enum EstiloBoton { Primario, Secundario, Fantasma, Grande }

    /// <summary>Botón redondeado dibujado a mano.</summary>
    public class BotonAC : Button
    {
        private readonly EstiloBoton estilo;
        private bool sobre;
        private bool pulsado;
        private string icono;

        public BotonAC(string texto, EstiloBoton estilo)
        {
            this.estilo = estilo;
            Text = texto;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            Font = estilo == EstiloBoton.Grande ? Tema.Subtitulo : Tema.Normal;
            Padding = estilo == EstiloBoton.Grande ? new Padding(24, 14, 24, 14) : new Padding(14, 7, 14, 7);
            Margin = new Padding(0, 0, 8, 0);
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            BackColor = Color.Transparent;
            UseVisualStyleBackColor = false;
        }

        /// <summary>Glifo opcional delante del texto.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Icono
        {
            get { return icono; }
            set { icono = value; Invalidate(); }
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            Size t = TextRenderer.MeasureText(Text, Font);
            int extra = string.IsNullOrEmpty(icono) ? 0 : TextRenderer.MeasureText(icono, Tema.Iconos).Width + 2;
            return new Size(t.Width + extra + Padding.Horizontal, t.Height + Padding.Vertical);
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); sobre = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); sobre = false; pulsado = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); pulsado = true; Invalidate(); }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); pulsado = false; Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(FondoPadre(this));
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color relleno, borde, texto;
            bool primario = estilo == EstiloBoton.Primario || estilo == EstiloBoton.Grande;
            if (primario)
            {
                relleno = pulsado ? Tema.AcentoFuerte : sobre ? Tema.Mezcla(Tema.Acento, Color.White, 0.12f) : Tema.Acento;
                borde = relleno;
                texto = Tema.Fondo;
                if (!Enabled)
                {
                    relleno = Tema.Mezcla(Tema.Acento, Tema.Fondo, 0.65f);
                    borde = relleno;
                    texto = Tema.Mezcla(Tema.Fondo, Tema.Acento, 0.25f);
                }
            }
            else if (estilo == EstiloBoton.Fantasma)
            {
                relleno = sobre ? Tema.Superficie : FondoPadre(this);
                borde = relleno;
                texto = Enabled ? (sobre ? Tema.Texto : Tema.TextoSuave) : Tema.TextoTenue;
            }
            else
            {
                relleno = pulsado ? Tema.Borde : sobre ? Tema.SuperficieAlta : Tema.Superficie;
                borde = Tema.Borde;
                texto = Enabled ? Tema.Texto : Tema.TextoTenue;
            }

            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            int radio = LogicalToDeviceUnits(estilo == EstiloBoton.Grande ? 12 : 8);
            using (GraphicsPath p = Tema.Redondeado(r, radio))
            {
                using (SolidBrush b = new SolidBrush(relleno)) g.FillPath(b, p);
                using (Pen pen = new Pen(Focused && ShowFocusCues ? Tema.Acento : borde)) g.DrawPath(pen, p);
            }

            if (string.IsNullOrEmpty(icono))
            {
                TextRenderer.DrawText(g, Text, Font, ClientRectangle, texto,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            }
            else
            {
                Size ti = TextRenderer.MeasureText(icono, Tema.Iconos);
                Size tt = TextRenderer.MeasureText(Text, Font);
                int x = (Width - ti.Width - tt.Width) / 2;
                TextRenderer.DrawText(g, icono, Tema.Iconos, new Rectangle(x, 0, ti.Width, Height), texto,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                TextRenderer.DrawText(g, Text, Font, new Rectangle(x + ti.Width, 0, tt.Width + 4, Height), texto,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            }
        }

        internal static Color FondoPadre(Control c)
        {
            Control p = c.Parent;
            while (p != null && p.BackColor.A < 255) p = p.Parent;
            return p != null ? p.BackColor : Tema.Fondo;
        }
    }

    /// <summary>Panel con esquinas redondeadas y color de superficie.</summary>
    public class Tarjeta : Panel
    {
        private Color relleno = Tema.Superficie;
        private bool resaltada;

        public Tarjeta()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            BackColor = Tema.Superficie;
            Padding = new Padding(16);
            Margin = new Padding(0, 0, 12, 12);
        }

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color Relleno
        {
            get { return relleno; }
            set { relleno = value; BackColor = value; Invalidate(); }
        }

        /// <summary>Borde morado (para tarjetas clicables al pasar el ratón).</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool Resaltada
        {
            get { return resaltada; }
            set { resaltada = value; Invalidate(); }
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BotonAC.FondoPadre(this));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath p = Tema.Redondeado(r, LogicalToDeviceUnits(12)))
            {
                using (SolidBrush b = new SolidBrush(relleno)) g.FillPath(b, p);
                using (Pen pen = new Pen(resaltada ? Tema.AcentoOscuro : Tema.Borde)) g.DrawPath(pen, p);
            }
        }

        protected override void OnPaint(PaintEventArgs e) { }
    }

    /// <summary>Barra de progreso redondeada.</summary>
    public class BarraProgreso : Control
    {
        private float valor;
        private Color color = Tema.Acento;

        public BarraProgreso()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Height = 8;
        }

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public float Valor
        {
            get { return valor; }
            set { valor = Math.Max(0, Math.Min(1, value)); Invalidate(); }
        }

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color Color
        {
            get { return color; }
            set { color = value; Invalidate(); }
        }

        private Timer animacion;
        private float fase;

        /// <summary>Sin porcentaje conocido: un tramo morado recorre la barra.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool Indeterminada
        {
            get { return animacion != null && animacion.Enabled; }
            set
            {
                if (value)
                {
                    if (animacion == null)
                    {
                        animacion = new Timer();
                        animacion.Interval = 30;
                        animacion.Tick += delegate
                        {
                            fase += 0.018f;
                            if (fase > 1.35f) fase = -0.35f;
                            Invalidate();
                        };
                    }
                    if (!animacion.Enabled) { fase = 0f; animacion.Start(); }
                }
                else if (animacion != null)
                {
                    animacion.Stop();
                }
                Invalidate();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && animacion != null) animacion.Dispose();
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BotonAC.FondoPadre(this));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            int radio = Height / 2;
            using (GraphicsPath p = Tema.Redondeado(r, radio))
            using (SolidBrush b = new SolidBrush(Tema.Borde)) g.FillPath(b, p);
            if (Indeterminada)
            {
                int ancho = Math.Max(Height, (int)(Width * 0.3f));
                int x = (int)((Width + ancho) * fase) - ancho;
                Rectangle tramo = Rectangle.Intersect(new Rectangle(x, 0, ancho, Height - 1), r);
                if (tramo.Width >= Height)
                {
                    using (GraphicsPath p = Tema.Redondeado(tramo, radio))
                    using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(tramo.X - 1, 0, tramo.Width + 2, Height), Tema.AcentoFuerte, color, 0f))
                        g.FillPath(b, p);
                }
                return;
            }
            int w = (int)((Width - 1) * valor);
            if (w >= Height)
            {
                using (GraphicsPath p = Tema.Redondeado(new Rectangle(0, 0, w, Height - 1), radio))
                using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(0, 0, w + 1, Height), Tema.AcentoFuerte, color, 0f))
                    g.FillPath(b, p);
            }
        }
    }

    /// <summary>Etiqueta en forma de píldora (estado).</summary>
    public class Pildora : Control
    {
        private Color color = Tema.Exito;

        public Pildora()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Font = Tema.Pequena;
        }

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color Color
        {
            get { return color; }
            set { color = value; Invalidate(); }
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            Size t = TextRenderer.MeasureText(Text, Font);
            Size = new Size(t.Width + LogicalToDeviceUnits(22), t.Height + LogicalToDeviceUnits(8));
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BotonAC.FondoPadre(this));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color fondo = Tema.Mezcla(BotonAC.FondoPadre(this), color, 0.14f);
            using (GraphicsPath p = Tema.Redondeado(new Rectangle(0, 0, Width - 1, Height - 1), Height / 2))
            using (SolidBrush b = new SolidBrush(fondo)) g.FillPath(b, p);
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, color,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }

    /// <summary>Caja de texto oscura con borde redondeado y texto de ayuda.</summary>
    public class CajaTexto : Panel
    {
        public readonly TextBox Caja = new TextBox();

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, string l);

        public CajaTexto(string marcador)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Tema.Superficie;
            Padding = new Padding(34, 8, 10, 6);
            Height = 34;
            Caja.BorderStyle = BorderStyle.None;
            Caja.BackColor = Tema.Superficie;
            Caja.ForeColor = Tema.Texto;
            Caja.Font = Tema.Normal;
            Caja.Dock = DockStyle.Fill;
            Caja.HandleCreated += delegate { SendMessage(Caja.Handle, 0x1501, (IntPtr)1, marcador); };
            Controls.Add(Caja);
            Cursor = Cursors.IBeam;
            Click += delegate { Caja.Focus(); };
        }

        public override string Text
        {
            get { return Caja.Text; }
            set { Caja.Text = value; }
        }

        public event EventHandler TextoCambiado
        {
            add { Caja.TextChanged += value; }
            remove { Caja.TextChanged -= value; }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BotonAC.FondoPadre(this));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath p = Tema.Redondeado(new Rectangle(0, 0, Width - 1, Height - 1), LogicalToDeviceUnits(8)))
            {
                using (SolidBrush b = new SolidBrush(Tema.Superficie)) g.FillPath(b, p);
                using (Pen pen = new Pen(Caja.Focused ? Tema.AcentoOscuro : Tema.Borde)) g.DrawPath(pen, p);
            }
            TextRenderer.DrawText(g, Tema.IcoBuscar, Tema.Iconos, new Rectangle(LogicalToDeviceUnits(10), 0, LogicalToDeviceUnits(22), Height),
                Tema.TextoTenue, TextFormatFlags.VerticalCenter);
        }
    }

    /// <summary>Pestañas tipo «segmentos» (sustituye al TabControl nativo, que no admite tema oscuro).</summary>
    public class Pestanas : Panel
    {
        private readonly FlowLayoutPanel cabecera = new FlowLayoutPanel();
        private readonly Panel cuerpo = new Panel();
        private readonly List<KeyValuePair<BotonPestana, Control>> paginas = new List<KeyValuePair<BotonPestana, Control>>();
        private int seleccionada = -1;

        public event EventHandler Cambio;

        public Pestanas()
        {
            BackColor = Tema.Fondo;
            cabecera.Dock = DockStyle.Top;
            cabecera.AutoSize = true;
            cabecera.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            cabecera.BackColor = Tema.Fondo;
            cuerpo.Dock = DockStyle.Fill;
            cuerpo.BackColor = Tema.Fondo;
            Controls.Add(cuerpo);
            Controls.Add(cabecera);
        }

        public int Seleccionada
        {
            get { return seleccionada; }
        }

        public void Agregar(Panel pagina)
        {
            BotonPestana b = new BotonPestana(pagina.Text);
            int indice = paginas.Count;
            b.Click += delegate { Seleccionar(indice); };
            cabecera.Controls.Add(b);
            pagina.Dock = DockStyle.Fill;
            pagina.Visible = false;
            cuerpo.Controls.Add(pagina);
            paginas.Add(new KeyValuePair<BotonPestana, Control>(b, pagina));
            if (seleccionada < 0) Seleccionar(0);
        }

        public void Seleccionar(int i)
        {
            if (i == seleccionada) return;
            seleccionada = i;
            for (int k = 0; k < paginas.Count; k++)
            {
                paginas[k].Key.Activa = k == i;
                paginas[k].Value.Visible = k == i;
            }
            EventHandler h = Cambio;
            if (h != null) h(this, EventArgs.Empty);
        }

        private class BotonPestana : Control
        {
            private bool activa;
            private bool sobre;

            public BotonPestana(string texto)
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                Text = texto;
                Font = Tema.Normal;
                Cursor = Cursors.Hand;
                Margin = new Padding(0, 0, 6, 0);
                Size t = TextRenderer.MeasureText(texto, Font);
                Size = new Size(t.Width + 28, t.Height + 14);
            }

            public bool Activa
            {
                get { return activa; }
                set { activa = value; Invalidate(); }
            }

            protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); sobre = true; Invalidate(); }
            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); sobre = false; Invalidate(); }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.Clear(Tema.Fondo);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Color fondo = activa ? Tema.AcentoSuave : sobre ? Tema.Superficie : Tema.Fondo;
                using (GraphicsPath p = Tema.Redondeado(new Rectangle(0, 0, Width - 1, Height - 1), LogicalToDeviceUnits(8)))
                using (SolidBrush b = new SolidBrush(fondo)) g.FillPath(b, p);
                TextRenderer.DrawText(g, Text, Font, ClientRectangle, activa ? Tema.Acento : sobre ? Tema.Texto : Tema.TextoSuave,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }
    }

    /// <summary>Elemento del menú lateral.</summary>
    public class ElementoMenu : Control
    {
        private readonly string icono;
        private bool activo;
        private bool sobre;

        public ElementoMenu(string texto, string icono)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Text = texto;
            this.icono = icono;
            Font = Tema.Normal;
            Cursor = Cursors.Hand;
            Height = 36;
        }

        public bool Activo
        {
            get { return activo; }
            set { activo = value; Invalidate(); }
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); sobre = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); sobre = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Tema.Barra);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int m = LogicalToDeviceUnits(10);
            Rectangle r = new Rectangle(m, 2, Width - m * 2, Height - 4);
            if (activo || sobre)
            {
                using (GraphicsPath p = Tema.Redondeado(r, LogicalToDeviceUnits(8)))
                using (SolidBrush b = new SolidBrush(activo ? Tema.AcentoSuave : Tema.Superficie)) g.FillPath(b, p);
            }
            if (activo)
            {
                using (GraphicsPath p = Tema.Redondeado(new Rectangle(r.Left, r.Top + r.Height / 4, LogicalToDeviceUnits(3), r.Height / 2), 2))
                using (SolidBrush b = new SolidBrush(Tema.Acento)) g.FillPath(b, p);
            }
            Color c = activo ? Tema.Acento : !Enabled ? Tema.TextoTenue : sobre ? Tema.Texto : Tema.TextoSuave;
            int xi = r.Left + LogicalToDeviceUnits(14);
            TextRenderer.DrawText(g, icono, Tema.Iconos, new Rectangle(xi, 0, LogicalToDeviceUnits(22), Height), c, TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(g, Text, Font, new Rectangle(xi + LogicalToDeviceUnits(28), 0, Width - xi, Height),
                activo ? Tema.Texto : c, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    /// <summary>Selector de dos opciones (por ejemplo «English | Español»).</summary>
    public class Segmentado : Control
    {
        private readonly string[] opciones;
        private int seleccion;
        private int sobre = -1;

        /// <summary>Se dispara cuando el usuario elige otra opción.</summary>
        public event EventHandler Cambio;

        public Segmentado(params string[] opciones)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            this.opciones = opciones;
            Font = Tema.Pequena;
            Cursor = Cursors.Hand;
            Height = 28;
        }

        public int Seleccion
        {
            get { return seleccion; }
            set { seleccion = value; Invalidate(); }
        }

        private int Indice(int x)
        {
            int i = x * opciones.Length / Math.Max(1, Width);
            return Math.Max(0, Math.Min(opciones.Length - 1, i));
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int i = Indice(e.X);
            if (i != sobre) { sobre = i; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); sobre = -1; Invalidate(); }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            int i = Indice(e.X);
            if (i == seleccion) return;
            seleccion = i;
            Invalidate();
            EventHandler h = Cambio;
            if (h != null) h(this, EventArgs.Empty);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BotonAC.FondoPadre(this));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            int radio = LogicalToDeviceUnits(8);
            using (GraphicsPath p = Tema.Redondeado(r, radio))
            {
                using (SolidBrush b = new SolidBrush(Tema.Superficie)) g.FillPath(b, p);
                using (Pen pen = new Pen(Tema.Borde)) g.DrawPath(pen, p);
            }
            int n = opciones.Length;
            int m = LogicalToDeviceUnits(3);
            for (int i = 0; i < n; i++)
            {
                int x0 = r.Width * i / n, x1 = r.Width * (i + 1) / n;
                Rectangle s = new Rectangle(x0 + m, m, x1 - x0 - m * 2 + 1, Height - m * 2 - 1);
                bool activa = i == seleccion;
                if (activa || i == sobre)
                {
                    using (GraphicsPath p = Tema.Redondeado(s, Math.Max(2, radio - m)))
                    using (SolidBrush b = new SolidBrush(activa ? Tema.AcentoSuave : Tema.SuperficieAlta)) g.FillPath(b, p);
                }
                TextRenderer.DrawText(g, opciones[i], Font, s,
                    activa ? Tema.Acento : !Enabled ? Tema.TextoTenue : i == sobre ? Tema.Texto : Tema.TextoSuave,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }
    }

    /// <summary>Logotipo de WindowsAC (cuadrado con degradado morado).</summary>
    public class Logo : Control
    {
        public Logo()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Size = new Size(34, 34);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Dibujar(e.Graphics, new Rectangle(0, 0, Width - 1, Height - 1), BotonAC.FondoPadre(this));
        }

        public static void Dibujar(Graphics g, Rectangle r, Color fondo)
        {
            g.Clear(fondo);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            using (GraphicsPath p = Tema.Redondeado(r, Math.Max(4, r.Width * 28 / 100)))
            using (LinearGradientBrush b = new LinearGradientBrush(r, Tema.Acento, Tema.AcentoOscuro, 45f))
                g.FillPath(b, p);
            using (Font f = new Font("Segoe UI", r.Height * 0.36f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (SolidBrush b = new SolidBrush(Color.White))
                g.DrawString("AC", f, b, new RectangleF(r.X, r.Y + 1, r.Width, r.Height), sf);
        }
    }
}
