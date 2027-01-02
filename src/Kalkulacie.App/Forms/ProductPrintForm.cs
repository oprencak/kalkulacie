using System.Drawing.Printing;
using System.Drawing.Text;

namespace Kalkulacie.App.Forms;

/// <summary>
/// Náhľad tlačového listu výrobku (<see cref="ProductSheet"/>) s tlačidlom Tlačiť. Strany sú pod sebou na šírku
/// okna a kreslí ich ten istý kód ako tlač. Náhľad ráta s papierom A4 na výšku — tlačiareň sa pri ňom
/// nepotrebuje, takže sa otvorí aj bez nej; iný papier zvolený v dialógu tlače môže list rozdeliť inak.
/// </summary>
internal sealed class ProductPrintForm : AppForm
{
    /// <summary>Papier A4 a okraj tlače v stotinách palca (jednotka tlače); okraj je asi 18 mm.</summary>
    private static readonly Size Paper = new(827, 1169);
    private const int PageMargin = 70;

    private static RectangleF PrintArea =>
        new(PageMargin, PageMargin, Paper.Width - 2 * PageMargin, Paper.Height - 2 * PageMargin);

    private readonly ProductSheet _sheet;

    public ProductPrintForm(ProductSheet sheet)
    {
        _sheet = sheet;
        Text = $"Tlač výrobku — {sheet.Name}";
        ClientSize = new Size(940, 680);
        MinimumSize = new Size(560, 400);
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        MinimizeBox = false;

        int pages = sheet.PageCount(PrintArea);
        var preview = new PagePreview(sheet, pages) { Dock = DockStyle.Fill, Margin = new Padding(3, 3, 3, 6) };

        var print = EditionControls.Button("Tlačiť…", Print);
        var close = EditionControls.Button("Zavrieť", Close);
        AcceptButton = print;
        CancelButton = close;
        var info = new Label
        {
            Text = $"Papier A4 na výšku · počet strán: {pages}", AutoSize = true, Margin = new Padding(12, 9, 3, 3),
        };

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(10) };
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(preview, 0, 0);
        layout.Controls.Add(EditionControls.Bar(print, close, info), 0, 1);
        Controls.Add(layout);

        // Náhľad má zameranie hneď — posúva sa kolieskom aj klávesmi; Enter tlačí, Esc zatvára
        ActiveControl = preview;
    }

    private void Print()
    {
        using var document = new PrintDocument { DocumentName = Text };
        document.DefaultPageSettings.Margins = new Margins(PageMargin, PageMargin, PageMargin, PageMargin);

        int page = 0;
        document.BeginPrint += (_, _) => page = 0;
        document.PrintPage += (_, e) =>
        {
            // Plocha tlače začína až za nepotlačiteľným okrajom tlačiarne — bez posunu by bol list o tento okraj mimo stredu
            e.Graphics!.TranslateTransform(-e.PageSettings.HardMarginX, -e.PageSettings.HardMarginY);
            page++;
            e.HasMorePages = page < _sheet.Draw(e.Graphics, e.MarginBounds, page);
        };

        using var dialog = new PrintDialog { Document = document, UseEXDialog = false };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        document.Print();
        Close();
    }

    /// <summary>Strany listu pod sebou, zmenšené alebo zväčšené na šírku okna; posúva sa zvislo.</summary>
    private sealed class PagePreview : ScrollableControl, ICustomPainted
    {
        /// <summary>Najväčšie zväčšenie strany oproti skutočnej veľkosti papiera — v širokom okne nech nie je obrovská.</summary>
        private const float MaxZoom = 1.5f;

        private readonly ProductSheet _sheet;
        private readonly int _pages;

        public PagePreview(ProductSheet sheet, int pages)
        {
            _sheet = sheet;
            _pages = pages;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            AutoScroll = true;
            TabStop = true;
            BackColor = Theme.Pressed;
            AccessibleName = "Náhľad tlače";
        }

        /// <summary>Umiestnenie strán v bodoch obrazovky: ľavý okraj, veľkosť strany a medzera okolo strán.</summary>
        private (float Left, SizeF Page, float Gap) Measure()
        {
            float gap = 18 * Theme.Scale(this);
            // Miesto na zvislý posuvník sa ráta vždy — šírka strany sa tak nemení podľa toho, či je práve zobrazený
            float available = Width - SystemInformation.VerticalScrollBarWidth;
            float largest = Paper.Width / 100f * DeviceDpi * MaxZoom * UiZoom.Factor;
            float width = Math.Max(100, Math.Min(available - 2 * gap, largest));
            var page = new SizeF(width, width * Paper.Height / Paper.Width);
            return (Math.Max(gap, (available - width) / 2), page, gap);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            var (_, page, gap) = Measure();
            AutoScrollMinSize = new Size(0, (int)Math.Ceiling(gap + _pages * (page.Height + gap)));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);

            var (left, page, gap) = Measure();
            float scale = page.Width / Paper.Width;
            using var shadow = new SolidBrush(Theme.Border);
            using var paper = new SolidBrush(Theme.Surface);

            for (int i = 0; i < _pages; i++)
            {
                var bounds = new RectangleF(left, AutoScrollPosition.Y + gap + i * (page.Height + gap), page.Width, page.Height);
                if (bounds.Bottom < e.ClipRectangle.Top || bounds.Top > e.ClipRectangle.Bottom) continue;

                float offset = Math.Max(2, gap / 6);
                g.FillRectangle(shadow, bounds.X + offset, bounds.Y + offset, bounds.Width, bounds.Height);
                g.FillRectangle(paper, bounds);

                // List sa kreslí v stotinách palca — na stranu v náhľade ho prevedie len posun a mierka
                var state = g.Save();
                g.SetClip(bounds, System.Drawing.Drawing2D.CombineMode.Intersect);
                g.TranslateTransform(bounds.X, bounds.Y);
                g.ScaleTransform(scale, scale);
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                _sheet.Draw(g, PrintArea, i + 1);
                g.Restore(state);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            base.OnMouseDown(e);
        }

        protected override bool IsInputKey(Keys keyData) =>
            keyData is Keys.Up or Keys.Down or Keys.PageUp or Keys.PageDown or Keys.Home or Keys.End || base.IsInputKey(keyData);

        protected override void OnKeyDown(KeyEventArgs e)
        {
            int line = Font.Height * 3, screen = ClientSize.Height * 9 / 10;
            int? step = e.KeyCode switch
            {
                Keys.Down => line,
                Keys.Up => -line,
                Keys.PageDown => screen,
                Keys.PageUp => -screen,
                Keys.End => AutoScrollMinSize.Height,
                Keys.Home => -AutoScrollMinSize.Height,
                _ => null,
            };
            if (step is { } delta)
            {
                // AutoScrollPosition sa číta ako záporný posun, ale nastavuje sa kladný
                AutoScrollPosition = new Point(0, Math.Max(0, -AutoScrollPosition.Y + delta));
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }
    }
}
