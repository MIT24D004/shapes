#nullable disable
using System.Drawing.Drawing2D;

namespace shapes
{
    // Зурах талбар (анивчихгүй байлгахын тулд DoubleBuffered)
    public class DrawPanel : Panel
    {
        public DrawPanel() { DoubleBuffered = true; ResizeRedraw = true; }
    }

    // Зурсан нэг зүйл
    public class Item
    {
        public string Kind;
        public List<Point> Pts = new List<Point>();
        public Point A, B;
        public Color Line, Fill;
        public bool Filled;
        public int Width;
    }

    public partial class Form1 : Form
    {
        private DrawPanel canvas;
        private ComboBox cmbShape;
        private NumericUpDown numWidth;
        private CheckBox chkFill;
        private Panel prevLine, prevFill;
        private Label lblInfo;

        private readonly List<Item> items = new List<Item>();
        private Item current;
        private bool drawing;

        private Color lineColor = Color.Black;
        private Color fillColor = Color.LightSkyBlue;

        private readonly Color[] palette =
        {
            Color.Black, Color.Gray, Color.White, Color.Red, Color.OrangeRed, Color.Orange,
            Color.Gold, Color.Yellow, Color.LimeGreen, Color.Green, Color.Teal, Color.Cyan,
            Color.DodgerBlue, Color.Blue, Color.Purple, Color.Magenta, Color.Pink, Color.SaddleBrown
        };

        public Form1()
        {
            InitializeComponent();
            BuildUI();
        }

        private void Form1_Load(object sender, EventArgs e) { }

        // ===== Дизайныг кодоор үүсгэх =====
        private void BuildUI()
        {
            Text = "Дүрс зурах";
            ClientSize = new Size(1000, 650);
            StartPosition = FormStartPosition.CenterScreen;

            var top = new Panel { Dock = DockStyle.Top, Height = 110, BackColor = Color.WhiteSmoke };
            canvas = new DrawPanel { Dock = DockStyle.Fill, BackColor = Color.White };
            Controls.Add(canvas);
            Controls.Add(top);

            // --- Дүрс / бийр сонгох хэсэг ---
            top.Controls.Add(new Label { Text = "Дүрс:", Left = 10, Top = 12, AutoSize = true });
            cmbShape = new ComboBox { Left = 10, Top = 32, Width = 140, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbShape.Items.AddRange(new object[] { "Бийр", "Шугам", "Тэгш өнцөгт", "Зууван", "Гурвалж" });
            cmbShape.SelectedIndex = 0;
            top.Controls.Add(cmbShape);

            top.Controls.Add(new Label { Text = "Бийрийн зузаан:", Left = 10, Top = 64, AutoSize = true });
            numWidth = new NumericUpDown { Left = 10, Top = 82, Width = 140, Minimum = 1, Maximum = 50, Value = 4 };
            top.Controls.Add(numWidth);

            // --- Өнгө сонгох хэсэг 1: шугамын өнгө ---
            top.Controls.Add(new Label { Text = "Шугамын өнгө:", Left = 180, Top = 8, AutoSize = true });
            prevLine = new Panel { Left = 290, Top = 5, Width = 24, Height = 20, BorderStyle = BorderStyle.FixedSingle, BackColor = lineColor };
            top.Controls.Add(prevLine);
            AddPalette(top, 180, 30, c => { lineColor = c; prevLine.BackColor = c; });
            var btnLineMore = new Button { Text = "Өөр...", Left = 180 + 9 * 26 + 4, Top = 30, Width = 60, Height = 50 };
            btnLineMore.Click += (s, e) => PickMore(ref lineColor, prevLine);
            top.Controls.Add(btnLineMore);

            // --- Өнгө сонгох хэсэг 2: дүүргэлтийн өнгө ---
            top.Controls.Add(new Label { Text = "Дүүргэлтийн өнгө:", Left = 560, Top = 8, AutoSize = true });
            prevFill = new Panel { Left = 690, Top = 5, Width = 24, Height = 20, BorderStyle = BorderStyle.FixedSingle, BackColor = fillColor };
            top.Controls.Add(prevFill);
            AddPalette(top, 560, 30, c => { fillColor = c; prevFill.BackColor = c; });
            var btnFillMore = new Button { Text = "Өөр...", Left = 560 + 9 * 26 + 4, Top = 30, Width = 60, Height = 50 };
            btnFillMore.Click += (s, e) => PickMore(ref fillColor, prevFill);
            top.Controls.Add(btnFillMore);

            chkFill = new Checkbox_();
            chkFill.Text = "Дүүргэх";
            chkFill.Left = 560; chkFill.Top = 86; chkFill.AutoSize = true; chkFill.Checked = true;
            top.Controls.Add(chkFill);

            // --- Товчнууд ---
            var btnUndo = new Button { Text = "Буцаах", Left = 180, Top = 82, Width = 80, Height = 24 };
            btnUndo.Click += (s, e) => { if (items.Count > 0) { items.RemoveAt(items.Count - 1); canvas.Invalidate(); UpdateInfo(); } };
            var btnClear = new Button { Text = "Цэвэрлэх", Left = 270, Top = 82, Width = 90, Height = 24 };
            btnClear.Click += (s, e) => { items.Clear(); canvas.Invalidate(); UpdateInfo(); };
            lblInfo = new Label { Left = 380, Top = 86, AutoSize = true, Text = "Зурсан: 0" };
            top.Controls.Add(btnUndo);
            top.Controls.Add(btnClear);
            top.Controls.Add(lblInfo);

            // --- Хулганы үйлдэл ---
            canvas.MouseDown += Canvas_MouseDown;
            canvas.MouseMove += Canvas_MouseMove;
            canvas.MouseUp += Canvas_MouseUp;
            canvas.Paint += Canvas_Paint;
        }

        // CheckBox үүсгэх жижиг туслах (нэр давхцахгүйн тулд)
        private class Checkbox_ : CheckBox { }

        private void AddPalette(Panel parent, int left, int top, Action<Color> onPick)
        {
            for (int i = 0; i < palette.Length; i++)
            {
                var c = palette[i];
                var b = new Button
                {
                    Left = left + (i % 9) * 26,
                    Top = top + (i / 9) * 26,
                    Width = 24,
                    Height = 24,
                    BackColor = c,
                    FlatStyle = FlatStyle.Flat
                };
                b.Click += (s, e) => onPick(c);
                parent.Controls.Add(b);
            }
        }

        private void PickMore(ref Color target, Panel preview)
        {
            using var d = new ColorDialog { Color = target };
            if (d.ShowDialog() == DialogResult.OK)
            {
                target = d.Color;
                preview.BackColor = d.Color;
            }
        }

        private void UpdateInfo() => lblInfo.Text = "Зурсан: " + items.Count;

        // ===== Зурах =====
        private void Canvas_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            drawing = true;
            string kind = new[] { "brush", "line", "rect", "ellipse", "triangle" }[cmbShape.SelectedIndex];
            current = new Item
            {
                Kind = kind,
                A = e.Location,
                B = e.Location,
                Line = lineColor,
                Fill = fillColor,
                Filled = chkFill.Checked,
                Width = (int)numWidth.Value
            };
            current.Pts.Add(e.Location);
            canvas.Invalidate();
        }

        private void Canvas_MouseMove(object sender, MouseEventArgs e)
        {
            if (!drawing || current == null) return;
            current.B = e.Location;
            if (current.Kind == "brush") current.Pts.Add(e.Location);
            canvas.Invalidate();
        }

        private void Canvas_MouseUp(object sender, MouseEventArgs e)
        {
            if (!drawing || current == null) return;
            drawing = false;
            current.B = e.Location;
            items.Add(current);
            current = null;
            canvas.Invalidate();
            UpdateInfo();
        }

        private void Canvas_Paint(object sender, PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            foreach (var it in items) Draw(e.Graphics, it);
            if (current != null) Draw(e.Graphics, current);
        }

        private static Rectangle Norm(Point a, Point b) =>
            new Rectangle(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

        private void Draw(Graphics g, Item it)
        {
            using var pen = new Pen(it.Line, it.Width)
            {
                LineJoin = LineJoin.Round,
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            };
            using var brush = new SolidBrush(it.Fill);
            var r = Norm(it.A, it.B);

            switch (it.Kind)
            {
                case "brush":
                    if (it.Pts.Count > 1) g.DrawLines(pen, it.Pts.ToArray());
                    else using (var dot = new SolidBrush(it.Line))
                            g.FillEllipse(dot, it.A.X - it.Width / 2f, it.A.Y - it.Width / 2f, it.Width, it.Width);
                    break;

                case "line":
                    g.DrawLine(pen, it.A, it.B);
                    break;

                case "rect":
                    if (it.Filled) g.FillRectangle(brush, r);
                    g.DrawRectangle(pen, r);
                    break;

                case "ellipse":
                    if (it.Filled) g.FillEllipse(brush, r);
                    g.DrawEllipse(pen, r);
                    break;

                case "triangle":
                    var pts = new[]
                    {
                        new Point(r.Left + r.Width / 2, r.Top),
                        new Point(r.Left, r.Bottom),
                        new Point(r.Right, r.Bottom)
                    };
                    if (it.Filled) g.FillPolygon(brush, pts);
                    g.DrawPolygon(pen, pts);
                    break;
            }
        }
    }
}