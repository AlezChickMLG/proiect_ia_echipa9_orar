using NSGAIINonForms.Algorithm;
using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace NSGAIINonForms.UI
{
    public class ParetoPlotControl : Control
    {
        private readonly record struct PlotPoint(
            Chromosome Chromosome,
            int FrontIndex,
            PointF ScreenPos
        );

        private List<Population> _fronts = new();
        private readonly List<PlotPoint> _renderedPoints = new();
        private bool _showAllFronts;
        private Chromosome? _selectedChromosome;
        private Chromosome? _hoveredChromosome;
        private Point _mousePosition;

        private const int MarginLeft = 72;
        private const int MarginRight = 24;
        private const int MarginTop = 34;
        private const int MarginBottom = 56;
        private const float HitRadiusPx = 12f;

        private static readonly Color[] FrontPalette =
        {
            Color.FromArgb(37, 99, 235),   // Front 1
            Color.FromArgb(13, 148, 136),  // Front 2
            Color.FromArgb(217, 119, 6),   // Front 3
            Color.FromArgb(147, 51, 234),  // Front 4
            Color.FromArgb(100, 116, 139)  // Front 5+
        };

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string XAxisLabel { get; set; } = "Obiectiv Studenti (Ferestre)";

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string YAxisLabel { get; set; } = "Obiectiv Profesori";

        public event EventHandler<Chromosome>? SolutionSelected;

        public ParetoPlotControl()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9f);
        }

        public void SetData(List<Population> fronts, bool showAllFronts)
        {
            _fronts = fronts;
            _showAllFronts = showAllFronts;
            _hoveredChromosome = null;
            Invalidate();
        }

        public void SetShowAllFronts(bool showAllFronts)
        {
            _showAllFronts = showAllFronts;
            Invalidate();
        }

        public void SelectChromosome(Chromosome? chromosome)
        {
            _selectedChromosome = chromosome;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            _renderedPoints.Clear();

            Rectangle plotRect = new(
                MarginLeft,
                MarginTop,
                Math.Max(10, Width - MarginLeft - MarginRight),
                Math.Max(10, Height - MarginTop - MarginBottom));

            using Pen borderPen = new(Color.FromArgb(203, 213, 225));
            g.DrawRectangle(borderPen, plotRect);

            if (0 == _fronts.Count || 0 == _fronts[0].Chromosomes.Count)
            {
                using Brush mutedBrush = new SolidBrush(Color.FromArgb(100, 116, 139));

                using StringFormat centerFormat = new()
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };

                g.DrawString(
                    "Rulati algoritmul NSGA-II pentru a vizualiza frontul Pareto",
                    Font,
                    mutedBrush,
                    plotRect,
                    centerFormat);

                return;
            }

            int frontsToDraw = _showAllFronts ? _fronts.Count : 1;
            List<(Chromosome Chrom, int FrontIdx)> visibleItems = new();

            for (int f = 0; f < frontsToDraw; ++f)
            {
                foreach (Chromosome c in _fronts[f].Chromosomes)
                {
                    visibleItems.Add((c, f));
                }
            }

            double minX = visibleItems.Min(item => item.Chrom.Fitness.StudentObjective);
            double maxX = visibleItems.Max(item => item.Chrom.Fitness.StudentObjective);
            double minY = visibleItems.Min(item => item.Chrom.Fitness.TeacherObjective);
            double maxY = visibleItems.Max(item => item.Chrom.Fitness.TeacherObjective);

            ApplyAxisPadding(ref minX, ref maxX);
            ApplyAxisPadding(ref minY, ref maxY);

            DrawGridAndAxes(g, plotRect, minX, maxX, minY, maxY);

            // Mapam fiecare punct vizibil la coordonatele ecranului
            for (int f = frontsToDraw - 1; f >= 0; --f)
            {
                List<Chromosome> sortedFront = _fronts[f].Chromosomes
                    .OrderBy(c => c.Fitness.StudentObjective)
                    .ThenBy(c => c.Fitness.TeacherObjective)
                    .ToList();

                List<PointF> frontScreenPoints = new(sortedFront.Count);
                foreach (Chromosome c in sortedFront)
                {
                    PointF pt = ToScreen(
                        c.Fitness.StudentObjective,
                        c.Fitness.TeacherObjective,
                        minX,
                        maxX,
                        minY,
                        maxY,
                        plotRect);
                    frontScreenPoints.Add(pt);
                    _renderedPoints.Add(new PlotPoint(c, f, pt));
                }

                Color frontColor = FrontPalette[Math.Min(f, FrontPalette.Length - 1)];

                // Conectam frontul pareto cu o linie
                if (frontScreenPoints.Count > 1)
                {
                    using Pen linePen = new(Color.FromArgb(110, frontColor), 1.8f);
                    g.DrawLines(linePen, frontScreenPoints.ToArray());
                }

                float radius = 0 == f ? 5.5f : 4.2f;
                int alpha = 0 == f ? 245 : 165;

                using Brush fillBrush = new SolidBrush(Color.FromArgb(alpha, frontColor));
                using Pen conflictPen = new(Color.FromArgb(220, 38, 38), 1.8f);
                using Pen whiteBorder = new(Color.White, 1.2f);

                for (int i = 0; i < sortedFront.Count; ++i)
                {
                    PointF pt = frontScreenPoints[i];
                    Chromosome c = sortedFront[i];

                    g.FillEllipse(fillBrush, pt.X - radius, pt.Y - radius, radius * 2f, radius * 2f);
                    g.DrawEllipse(
                        c.NrOfConflicts > 0 ? conflictPen : whiteBorder,
                        pt.X - radius, pt.Y - radius, radius * 2f, radius * 2f);

                    if (ReferenceEquals(c, _selectedChromosome))
                    {
                        using Pen selectedPen = new(Color.FromArgb(15, 23, 42), 2.2f);
                        float ring = radius + 4f;
                        g.DrawEllipse(selectedPen, pt.X - ring, pt.Y - ring, ring * 2f, ring * 2f);
                    }
                }
            }

            DrawLegend(g, plotRect, frontsToDraw);

            if (null != _hoveredChromosome)
            {
                DrawTooltip(g, plotRect, _hoveredChromosome);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            _mousePosition = e.Location;
            Chromosome? hit = FindNearestChromosome(e.Location);

            if (!ReferenceEquals(hit, _hoveredChromosome))
            {
                _hoveredChromosome = hit;
                Cursor = null != hit ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
            else if (null != _hoveredChromosome)
            {
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (null != _hoveredChromosome)
            {
                _hoveredChromosome = null;
                Cursor = Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (MouseButtons.Left != e.Button)
                return;

            Chromosome? hit = FindNearestChromosome(e.Location);
            if (null != hit)
            {
                _selectedChromosome = hit;
                Invalidate();
                SolutionSelected?.Invoke(this, hit);
            }
        }

        private Chromosome? FindNearestChromosome(Point location)
        {
            Chromosome? best = null;
            float bestDistSq = HitRadiusPx * HitRadiusPx;

            // Iterate backwards so Front 1 (drawn last) takes priority on overlapping points
            for (int i = _renderedPoints.Count - 1; i >= 0; --i)
            {
                PlotPoint pt = _renderedPoints[i];
                float dx = pt.ScreenPos.X - location.X;
                float dy = pt.ScreenPos.Y - location.Y;
                float distSq = dx * dx + dy * dy;

                if (distSq <= bestDistSq)
                {
                    bestDistSq = distSq;
                    best = pt.Chromosome;
                }
            }

            return best;
        }

        private void DrawGridAndAxes(
            Graphics g,
            Rectangle plotRect,
            double minX,
            double maxX,
            double minY,
            double maxY)
        {
            const int ticks = 5;
            using Pen gridPen = new(Color.FromArgb(236, 240, 245));
            using Brush labelBrush = new SolidBrush(Color.FromArgb(51, 65, 85));
            using Font tickFont = new("Segoe UI", 8f);
            using Font axisFont = new("Segoe UI", 9f, FontStyle.Bold);

            for (int i = 0; i <= ticks; ++i)
            {
                float ratio = (float)i / ticks;

                // Linie de grila verticala + eticheta pe axa X
                float x = plotRect.Left + ratio * plotRect.Width;
                g.DrawLine(gridPen, x, plotRect.Top, x, plotRect.Bottom);
                double xVal = minX + ratio * (maxX - minX);
                string xText = $"{xVal:0.#}";
                SizeF xSize = g.MeasureString(xText, tickFont);
                g.DrawString(xText, tickFont, labelBrush, x - xSize.Width / 2f, plotRect.Bottom + 5f);

                // Linie de grila orizontala + eticheta pe axa Y
                float y = plotRect.Bottom - ratio * plotRect.Height;
                g.DrawLine(gridPen, plotRect.Left, y, plotRect.Right, y);
                double yVal = minY + ratio * (maxY - minY);
                string yText = $"{yVal:0.#}";
                SizeF ySize = g.MeasureString(yText, tickFont);
                g.DrawString(yText, tickFont, labelBrush, plotRect.Left - ySize.Width - 6f, y - ySize.Height / 2f);
            }

            // Titlu pe X
            SizeF xTitleSize = g.MeasureString(XAxisLabel, axisFont);
            g.DrawString(
                XAxisLabel,
                axisFont,
                labelBrush,
                plotRect.Left + (plotRect.Width - xTitleSize.Width) / 2f,
                Height - xTitleSize.Height - 6f);

            // Titlu pe Y care e rotit
            GraphicsState state = g.Save();
            g.TranslateTransform(14f, plotRect.Top + plotRect.Height / 2f);
            g.RotateTransform(-90f);
            SizeF yTitleSize = g.MeasureString(YAxisLabel, axisFont);
            g.DrawString(YAxisLabel, axisFont, labelBrush, -yTitleSize.Width / 2f, -yTitleSize.Height / 2f);
            g.Restore(state);
        }

        private void DrawLegend(Graphics g, Rectangle plotRect, int frontsToDraw)
        {
            using Font legendFont = new("Segoe UI", 8f);
            using Brush textBrush = new SolidBrush(Color.FromArgb(51, 65, 85));

            float x = plotRect.Left;
            float y = 8f;
            int maxLegendItems = Math.Min(frontsToDraw, FrontPalette.Length);

            for (int f = 0; f < maxLegendItems; ++f)
            {
                string text = 0 == f
                    ? "Front 1 (Pareto)"
                    : (f == FrontPalette.Length - 1 && frontsToDraw > FrontPalette.Length
                        ? $"Front {f + 1}+"
                        : $"Front {f + 1}");

                using Brush dotBrush = new SolidBrush(FrontPalette[f]);
                g.FillEllipse(dotBrush, x, y + 3f, 9f, 9f);
                g.DrawString(text, legendFont, textBrush, x + 13f, y);
                x += g.MeasureString(text, legendFont).Width + 24f;
            }
        }

        private void DrawTooltip(Graphics g, Rectangle plotRect, Chromosome c)
        {
            string crowdingText = double.IsPositiveInfinity(c.CrowdingDistance)
                ? "inf"
                : $"{c.CrowdingDistance:0.###}";

            string info =
                $"Front: {c.Rank}\n" +
                $"Studenti: {c.Fitness.StudentObjective:0.##}\n" +
                $"Profesori: {c.Fitness.TeacherObjective:0.##}\n" +
                $"Conflicte: {c.NrOfConflicts}\n" +
                $"Crowding: {crowdingText}";

            using Font tipFont = new("Segoe UI", 8.5f);
            SizeF textSize = g.MeasureString(info, tipFont);
            int pad = 8;
            int boxW = (int)textSize.Width + pad * 2;
            int boxH = (int)textSize.Height + pad * 2;

            int boxX = _mousePosition.X + 14;
            int boxY = _mousePosition.Y - boxH - 10;

            if (boxX + boxW > plotRect.Right)
                boxX = _mousePosition.X - boxW - 14;
            if (boxY < plotRect.Top)
                boxY = _mousePosition.Y + 14;

            Rectangle box = new(boxX, boxY, boxW, boxH);
            using Brush bg = new SolidBrush(Color.FromArgb(245, 255, 255, 255));
            using Pen border = new(Color.FromArgb(148, 163, 184));
            using Brush fg = new SolidBrush(Color.FromArgb(15, 23, 42));

            g.FillRectangle(bg, box);
            g.DrawRectangle(border, box);
            g.DrawString(info, tipFont, fg, boxX + pad, boxY + pad);
        }

        private static void ApplyAxisPadding(ref double min, ref double max)
        {
            double span = max - min;
            if (span < 1e-6)
            {
                min = Math.Max(0, min - 1.0);
                max += 1.0;
            }
            else
            {
                double pad = span * 0.08;
                min = Math.Max(0, min - pad);
                max += pad;
            }
        }

        private static PointF ToScreen(
            double xVal,
            double yVal,
            double minX,
            double maxX,
            double minY,
            double maxY,
            Rectangle plotRect)
        {
            float nx = (float)((xVal - minX) / (maxX - minX));
            float ny = (float)((yVal - minY) / (maxY - minY));

            float sx = plotRect.Left + nx * plotRect.Width;
            float sy = plotRect.Bottom - ny * plotRect.Height;
            return new PointF(sx, sy);
        }
    }
}