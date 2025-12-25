using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace lastlab222
{
    public partial class MainForm : Form
    {
        private DataGridView grid;
        private Chart chart;
        private MenuStrip menu;

        public MainForm()
        {
            InitializeComponent();
            InitMenu();
            InitGrid();
            InitChart();
        }

        private bool Gauss(double[,] m, out double[] x)
        {
            x = new double[3];
            int n = 3;

            for (int i = 0; i < n; i++)
            {
                int max = i;
                for (int k = i + 1; k < n; k++)
                    if (Math.Abs(m[k, i]) > Math.Abs(m[max, i]))
                        max = k;

                if (Math.Abs(m[max, i]) < 1e-12)
                    return false;

                for (int j = i; j <= n; j++)
                {
                    double temp = m[i, j];
                    m[i, j] = m[max, j];
                    m[max, j] = temp;
                }

                for (int k = i + 1; k < n; k++)
                {
                    double f = m[k, i] / m[i, i];
                    for (int j = i; j <= n; j++)
                        m[k, j] -= f * m[i, j];
                }
            }

            for (int i = n - 1; i >= 0; i--)
            {
                double sum = m[i, n];
                for (int j = i + 1; j < n; j++)
                    sum -= m[i, j] * x[j];
                x[i] = sum / m[i, i];
            }

            return true;
        }

        private void InitMenu()
        {
            menu = new MenuStrip();

            var file = new ToolStripMenuItem("Файл");
            var load = new ToolStripMenuItem("Загрузить CSV", null, LoadCsv);
            var clear = new ToolStripMenuItem("Очистить", null, ClearAll);
            var exit = new ToolStripMenuItem("Выход", null, (s, e) => Close());

            file.DropDownItems.AddRange(new[] { load, clear, exit });

            var calc = new ToolStripMenuItem("Вычисления");
            var lin = new ToolStripMenuItem("Аппроксимация n=1", null, CalcLinear);
            var quad = new ToolStripMenuItem("Аппроксимация n=2", null, CalcQuad);

            calc.DropDownItems.AddRange(new[] { lin, quad });

            menu.Items.AddRange(new[] { file, calc });
            MainMenuStrip = menu;
            Controls.Add(menu);
        }

        private void InitGrid()
        {
            grid = new DataGridView
            {
                Dock = DockStyle.Left,
                Width = 300,
                AllowUserToAddRows = true
            };

            grid.Columns.Add("X", "X");
            grid.Columns.Add("Y", "Y");

            Controls.Add(grid);
        }

        private void InitChart()
        {
            chart = new Chart { Dock = DockStyle.Fill };
            chart.ChartAreas.Add(new ChartArea());
            Controls.Add(chart);
        }

        private bool TryGetPoints(out List<PointF> pts)
        {
            pts = new List<PointF>();

            foreach (DataGridViewRow row in grid.Rows)
            {
                if (row.IsNewRow)
                    continue;

                if (row.Cells[0].Value == null || row.Cells[1].Value == null)
                    continue;

                if (!double.TryParse(row.Cells[0].Value.ToString(), out double x) ||
                    !double.TryParse(row.Cells[1].Value.ToString(), out double y))
                {
                    MessageBox.Show("Некорректные данные");
                    return false;
                }

                pts.Add(new PointF((float)x, (float)y));
            }

            if (pts.Count < 2)
            {
                MessageBox.Show("Недостаточно точек");
                return false;
            }

            return true;
        }

        private void CalcLinear(object sender, EventArgs e)
        {
            if (!TryGetPoints(out var pts)) return;

            int n = pts.Count;
            double sx = 0, sy = 0, sxy = 0, sx2 = 0;

            foreach (var p in pts)
            {
                sx += p.X;
                sy += p.Y;
                sxy += p.X * p.Y;
                sx2 += p.X * p.X;
            }

            double d = n * sx2 - sx * sx;
            if (Math.Abs(d) < 1e-9) return;

            double a1 = (n * sxy - sx * sy) / d;
            double a0 = (sy - a1 * sx) / n;

            Draw(pts, x => a0 + a1 * x);
        }

        private void CalcQuad(object sender, EventArgs e)
        {
            if (!TryGetPoints(out var pts)) return;

            double sx = 0, sx2 = 0, sx3 = 0, sx4 = 0;
            double sy = 0, sxy = 0, sx2y = 0;

            foreach (var p in pts)
            {
                double x = p.X;
                double y = p.Y;

                sx += x;
                sx2 += x * x;
                sx3 += x * x * x;
                sx4 += x * x * x * x;

                sy += y;
                sxy += x * y;
                sx2y += x * x * y;
            }

            double[,] m =
            {
        { pts.Count, sx,  sx2, sy   },
        { sx,        sx2, sx3, sxy  },
        { sx2,       sx3, sx4, sx2y }
    };

            if (!Gauss(m, out double[] a))
            {
                MessageBox.Show("Невозможно выполнить квадратичную аппроксимацию");
                return;
            }

            Draw(pts, x => a[0] + a[1] * x + a[2] * x * x);
        }

        private void Draw(List<PointF> pts, Func<double, double> f)
        {
            chart.Series.Clear();

            var p = chart.Series.Add("Точки");
            p.ChartType = SeriesChartType.Point;
            foreach (var pt in pts)
                p.Points.AddXY(pt.X, pt.Y);

            var s = chart.Series.Add("Функция");
            s.ChartType = SeriesChartType.Line;

            double min = pts.Min(x => x.X);
            double max = pts.Max(x => x.X);

            for (double x = min; x <= max; x += (max - min) / 100)
                s.Points.AddXY(x, f(x));
        }

        private void LoadCsv(object sender, EventArgs e) { }
        private void ClearAll(object sender, EventArgs e)
        {
            grid.Rows.Clear();
            chart.Series.Clear();
        }
    }
}