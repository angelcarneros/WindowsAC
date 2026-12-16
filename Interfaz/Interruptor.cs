using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WindowsAC.Interfaz
{
    /// <summary>Interruptor de encendido/apagado dibujado a mano.</summary>
    public class Interruptor : Control
    {
        private bool marcado;
        private bool pendiente;

        public event EventHandler CambioEstado;

        public Interruptor()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
            Size = new Size(46, 24);
            Cursor = Cursors.Hand;
            TabStop = true;
            
        }

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool Marcado
        {
            get { return marcado; }
            set
            {
                if (marcado == value) return;
                marcado = value;
                Invalidate();
                EventHandler h = CambioEstado;
                if (h != null) h(this, EventArgs.Empty);
            }
        }

        /// <summary>Establece el valor sin disparar el evento.</summary>
        public void Fijar(bool valor)
        {
            marcado = valor;
            Invalidate();
        }

        /// <summary>Indica que hay un cambio sin aplicar (se dibuja con borde naranja).</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool Pendiente
        {
            get { return pendiente; }
            set
            {
                pendiente = value;
                Invalidate();
            }
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            Focus();
            if (Enabled) Marcado = !Marcado;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Space && Enabled) Marcado = !Marcado;
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Invalidate();
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(1, 1, Width - 3, Height - 3);
            int radio = r.Height;

            Color pista = marcado ? Tema.Acento : Tema.Hex("#3F3F46");
            if (!Enabled) pista = Tema.SuperficieAlta;
            g.Clear(BotonAC.FondoPadre(this));

            using (GraphicsPath p = Redondeado(r, radio))
            using (SolidBrush b = new SolidBrush(pista))
            {
                g.FillPath(b, p);
                if (pendiente)
                {
                    using (Pen pen = new Pen(Tema.Pendiente, 2f)) g.DrawPath(pen, p);
                }
                else if (Focused)
                {
                    using (Pen pen = new Pen(Tema.Texto, 1f) { DashStyle = DashStyle.Dot }) g.DrawPath(pen, p);
                }
            }

            int margen = Math.Max(3, r.Height / 7);
            int d = r.Height - margen * 2;
            int x = marcado ? r.Right - margen - d : r.Left + margen;
            using (SolidBrush b = new SolidBrush(marcado ? Tema.Fondo : (Enabled ? Tema.Texto : Tema.TextoTenue)))
            {
                g.FillEllipse(b, x, r.Top + margen, d, d);
            }
        }

        private static GraphicsPath Redondeado(Rectangle r, int diametro)
        {
            GraphicsPath p = new GraphicsPath();
            p.AddArc(r.Left, r.Top, diametro, diametro, 90, 180);
            p.AddArc(r.Right - diametro, r.Top, diametro, diametro, 270, 180);
            p.CloseFigure();
            return p;
        }
    }
}
