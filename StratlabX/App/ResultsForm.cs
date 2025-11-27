using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Series;
using OxyPlot.WindowsForms;
using StratlabX.Core;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace StratlabX
{
    public partial class ResultsForm : Form
    {
        private readonly BacktestResult _result;
        private readonly BacktestRunner _runner;
        private OptimizationResult _optimizationResult;
        private MonteCarloResult _monteCarloResult;

        // Dark Theme Colors
        private readonly Color _darkBg = Color.FromArgb(30, 30, 30);
        private readonly Color _panelBg = Color.FromArgb(45, 45, 48);
        private readonly Color _accentColor = Color.FromArgb(0, 122, 204);
        private readonly Color _homeButtonColor = Color.Firebrick;
        private readonly Color _textColor = Color.WhiteSmoke;
        private readonly Color _gridHeaderColor = Color.FromArgb(60, 60, 60);

        public ResultsForm(BacktestResult result, BacktestRunner runner)
        {
            _result = result;
            _runner = runner;

            InitializeComponentCustom();
            ApplyDarkTheme();
            DisplayResults();
        }

        private void InitializeComponentCustom()
        {
            this.Text = "StratlabX - Performance Analysis";
            this.Size = new Size(1320, 720);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = _darkBg;
            this.ForeColor = _textColor;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;

            var mainTabControl = new TabControl
            {
                Dock = DockStyle.Fill,
                Name = "mainTabControl",
                Padding = new Point(10, 5)
            };

            // Create Tabs
            mainTabControl.TabPages.Add(CreateTabPage("Summary", "summaryTab"));
            mainTabControl.TabPages.Add(CreateTabPage("Charts", "chartTab"));
            mainTabControl.TabPages.Add(CreateTabPage("Advanced Analysis", "advancedTab"));
            mainTabControl.TabPages.Add(CreateTabPage("Optimization", "optimizationTab"));
            mainTabControl.TabPages.Add(CreateTabPage("Monte Carlo", "monteCarloTab"));

            this.Controls.Add(mainTabControl);

            // Setup contents
            SetupSummaryTab(mainTabControl.TabPages[0]);
            SetupChartsTab(mainTabControl.TabPages[1]);
            SetupAdvancedTab(mainTabControl.TabPages[2]);
            SetupOptimizationTab(mainTabControl.TabPages[3]);
            SetupMonteCarloTab(mainTabControl.TabPages[4]);
        }

        private TabPage CreateTabPage(string title, string name)
        {
            return new TabPage(title)
            {
                Name = name,
                BackColor = _darkBg,
                Padding = new Padding(10)
            };
        }

        #region UI Setup - Summary Tab

        private void SetupSummaryTab(TabPage tab)
        {
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = _darkBg
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 75F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));

            // 1. Left Side: Main Chart
            var quickChartPlot = new PlotView
            {
                Dock = DockStyle.Fill,
                Name = "quickEquityPlot",
                BackColor = _darkBg
            };
            layout.Controls.Add(quickChartPlot, 0, 0);

            // 2. Right Side: Dashboard Panel
            var rightPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                Padding = new Padding(10)
            };

            // Action Buttons Container
            var btnPanel = new Panel { Size = new Size(300, 160), Margin = new Padding(0, 0, 0, 20) };

            var btnOpt = CreateStyledButton("Optimize Parameters", (s, e) => OptimizeButton_Click(s, e), _accentColor);
            btnOpt.Location = new Point(0, 0);
            btnOpt.Size = new Size(280, 40);

            var btnMC = CreateStyledButton("Monte Carlo Validation", (s, e) => MonteCarloButton_Click(s, e), _accentColor);
            btnMC.Location = new Point(0, 50);
            btnMC.Size = new Size(280, 40);

            // Home Button
            var btnHome = CreateStyledButton("🏠 Back to Menu", (s, e) =>
            {
                this.DialogResult = DialogResult.Yes;
                this.Close();
            }, _homeButtonColor);
            btnHome.Location = new Point(0, 110);
            btnHome.Size = new Size(280, 40);

            btnPanel.Controls.Add(btnOpt);
            btnPanel.Controls.Add(btnMC);
            btnPanel.Controls.Add(btnHome);
            rightPanel.Controls.Add(btnPanel);

            // Metrics Container
            var metricsContainer = new FlowLayoutPanel
            {
                Name = "metricsContainer",
                AutoSize = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Width = 300
            };
            rightPanel.Controls.Add(metricsContainer);

            layout.Controls.Add(rightPanel, 1, 0);
            tab.Controls.Add(layout);
        }

        #endregion

        #region UI Setup - Charts Tab

        private void SetupChartsTab(TabPage tab)
        {
            var splitContainer = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Horizontal,
                SplitterDistance = 500,
                BackColor = _darkBg
            };

            var equityPlot = new PlotView { Dock = DockStyle.Fill, Name = "mainEquityPlot", BackColor = _darkBg };
            var drawdownPlot = new PlotView { Dock = DockStyle.Fill, Name = "drawdownPlot", BackColor = _darkBg };

            splitContainer.Panel1.Controls.Add(equityPlot);
            splitContainer.Panel2.Controls.Add(drawdownPlot);

            tab.Controls.Add(splitContainer);
        }

        #endregion

        #region UI Setup - Advanced Tab

        private void SetupAdvancedTab(TabPage tab)
        {
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = _darkBg
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));

            // Pie Chart for Win/Loss
            var piePlot = new PlotView { Dock = DockStyle.Fill, Name = "piePlot", BackColor = _darkBg };

            // Bar Chart for Annual Returns
            var barPlot = new PlotView { Dock = DockStyle.Fill, Name = "annualPlot", BackColor = _darkBg };

            layout.Controls.Add(piePlot, 0, 0);
            layout.Controls.Add(barPlot, 1, 0);
            tab.Controls.Add(layout);
        }

        #endregion

        #region UI Setup - Optimization Tab

        private void SetupOptimizationTab(TabPage tab)
        {
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 2
            };
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));

            // DataGridView
            var grid = new DataGridView
            {
                Name = "optimizationGrid",
                Dock = DockStyle.Fill,
                BackgroundColor = _darkBg,
                BorderStyle = BorderStyle.None,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
                EnableHeadersVisualStyles = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };

            grid.DefaultCellStyle.BackColor = _panelBg;
            grid.DefaultCellStyle.ForeColor = _textColor;
            grid.DefaultCellStyle.SelectionBackColor = _accentColor;
            grid.DefaultCellStyle.SelectionForeColor = Color.White;

            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.Black;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(5);
            grid.GridColor = _gridHeaderColor;

            layout.Controls.Add(grid, 0, 0);
            tab.Controls.Add(layout);
        }

        #endregion

        #region UI Setup - Monte Carlo Tab

        private void SetupMonteCarloTab(TabPage tab)
        {
            var splitContainer = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterDistance = 800,
                BackColor = _darkBg
            };

            var mcPlot = new PlotView { Dock = DockStyle.Fill, Name = "monteCarloPlot", BackColor = _darkBg };

            var statsBox = new TextBox
            {
                Name = "monteCarloStats",
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                BackColor = _panelBg,
                ForeColor = _textColor,
                Font = new Font("Consolas", 11),
                BorderStyle = BorderStyle.None,
                Padding = new Padding(10)
            };

            splitContainer.Panel1.Controls.Add(mcPlot);
            splitContainer.Panel2.Controls.Add(statsBox);
            tab.Controls.Add(splitContainer);
        }

        #endregion

        #region Data Logic

        private void DisplayResults()
        {
            if (!_result.Success)
            {
                MessageBox.Show($"Error: {_result.ErrorMessage}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // 1. Metrics Cards
            var metricsPanel = this.Controls.Find("metricsContainer", true).FirstOrDefault() as FlowLayoutPanel;
            if (metricsPanel != null)
            {
                metricsPanel.Controls.Clear();
                AddMetricCard(metricsPanel, "Total Return", _result.TotalReturn, "P2");
                AddMetricCard(metricsPanel, "Annual (CAGR)", _result.AnnualizedReturn, "P2");
                AddMetricCard(metricsPanel, "Sharpe Ratio", _result.SharpeRatio, "F2");
                AddMetricCard(metricsPanel, "Sortino Ratio", _result.SortinoRatio, "F2");
                AddMetricCard(metricsPanel, "Max Drawdown", _result.MaxDrawdown, "P2", true);
                AddMetricCard(metricsPanel, "VaR (95%)", _result.ValueAtRisk, "P2", true);
            }

            // 2. Charts
            DisplayEquityCurve("quickEquityPlot", false);
            DisplayEquityCurve("mainEquityPlot", true);
            DisplayDrawdownCurve("drawdownPlot");

            // 3. Advanced Charts
            DrawPieChart(); // Calls dynamic pie chart
            DrawAnnualReturnsChart(); // Calls dynamic annual chart
        }

        private void AddMetricCard(FlowLayoutPanel parent, string title, decimal value, string format, bool isRisk = false)
        {
            var card = new Panel
            {
                Size = new Size(280, 70),
                BackColor = _panelBg,
                Margin = new Padding(0, 0, 0, 15)
            };

            var lblTitle = new Label
            {
                Text = title.ToUpper(),
                Location = new Point(15, 10),
                ForeColor = Color.Gray,
                Font = new Font("Segoe UI", 8, FontStyle.Bold),
                AutoSize = true
            };

            Color valColor = isRisk ? Color.Salmon : (value >= 0 ? Color.LimeGreen : Color.Salmon);

            var lblValue = new Label
            {
                Text = value.ToString(format),
                Location = new Point(15, 28),
                ForeColor = valColor,
                Font = new Font("Segoe UI", 18, FontStyle.Bold),
                AutoSize = true
            };

            card.Controls.Add(lblTitle);
            card.Controls.Add(lblValue);
            parent.Controls.Add(card);
        }

        private void AddMetricCard(FlowLayoutPanel parent, string title, double value, string format, bool isRisk = false)
        {
            AddMetricCard(parent, title, (decimal)value, format, isRisk);
        }

        #endregion

        #region Charting Logic (OxyPlot)

        private void DrawAnnualReturnsChart()
        {
            // Find the PlotView control
            var plotView = this.Controls.Find("annualPlot", true).FirstOrDefault() as PlotView;

            // Safety checks
            if (plotView == null || _result == null || _result.EquityCurve == null || _result.EquityCurve.Count == 0) return;

            var model = new PlotModel { Title = "Annual Returns (Actual)", TextColor = OxyColors.White };

            // --- Setup Axes ---
            var categoryAxis = new CategoryAxis
            {
                Position = AxisPosition.Left,
                TextColor = OxyColors.White,
                Title = "Year",
                Key = "Category"
            };

            var valueAxis = new LinearAxis
            {
                Position = AxisPosition.Bottom,
                TextColor = OxyColors.White,
                StringFormat = "P0",
                Title = "Return",
                Key = "Value"
            };

            var barSeries = new BarSeries
            {
                StrokeColor = OxyColors.White,
                StrokeThickness = 1,
                XAxisKey = "Value",
                YAxisKey = "Category"
            };

            // --- Dynamic Calculation Logic ---
            var equity = _result.EquityCurve;
            int currentIndex = equity.Count - 1;
            int currentYear = _result.LastDate.Year;

            // Fallback if LastDate is not set
            if (currentYear == 1) currentYear = DateTime.Now.Year;

            const int tradingDays = 252;

            while (currentIndex > 0)
            {
                int startIndex = Math.Max(0, currentIndex - tradingDays);

                decimal endValue = equity[currentIndex];
                decimal startValue = equity[startIndex];

                // Avoid division by zero
                if (startValue == 0) startValue = 1;

                double periodReturn = (double)((endValue - startValue) / startValue);

                // Add to Chart (Insert at 0 to keep chronological order top-to-bottom)
                categoryAxis.Labels.Insert(0, currentYear.ToString());

                // Green for positive, Red for negative
                var color = periodReturn >= 0 ? OxyColors.LimeGreen : OxyColors.IndianRed;
                barSeries.Items.Insert(0, new BarItem { Value = periodReturn, Color = color });

                currentYear--;
                currentIndex = startIndex;

                if (startIndex == 0) break;
            }

            model.Axes.Add(categoryAxis);
            model.Axes.Add(valueAxis);
            model.Series.Add(barSeries);

            plotView.Model = model;
        }

        private void DrawPieChart()
        {
            // Find the PlotView control
            var plotView = this.Controls.Find("piePlot", true).FirstOrDefault() as PlotView;

            // Safety checks
            if (plotView == null || _result == null || _result.EquityCurve == null || _result.EquityCurve.Count < 2) return;

            var model = new PlotModel
            {
                Title = "Daily Performance",
                TextColor = OxyColors.White,
                TitleColor = OxyColors.White
            };

            // --- Calculate Winning vs Losing Days ---
            int winningDays = 0;
            int losingDays = 0;
            var equity = _result.EquityCurve;

            for (int i = 1; i < equity.Count; i++)
            {
                if (equity[i] > equity[i - 1]) winningDays++;
                else if (equity[i] < equity[i - 1]) losingDays++;
            }

            if (winningDays == 0 && losingDays == 0) return;

            // --- Create Pie Series ---
            var series = new PieSeries
            {
                StrokeThickness = 2.0,
                InsideLabelPosition = 0.5,
                AngleSpan = 360,
                StartAngle = 0,
                TextColor = OxyColors.White,
                InsideLabelFormat = "{1}: {2:0}%",
                OutsideLabelFormat = "",
                FontSize = 13,
                FontWeight = 700 // Bold
            };

            // Add Green Slice for Winning Days
            series.Slices.Add(new PieSlice("Win", winningDays)
            {
                IsExploded = true,
                Fill = OxyColors.LimeGreen
            });

            // Add Red Slice for Losing Days
            series.Slices.Add(new PieSlice("Loss", losingDays)
            {
                Fill = OxyColors.IndianRed
            });

            model.Series.Add(series);
            plotView.Model = model;
        }

        private void DisplayEquityCurve(string plotName, bool detailed)
        {
            var plotView = this.Controls.Find(plotName, true).FirstOrDefault() as PlotView;
            if (plotView == null) return;

            var model = new PlotModel
            {
                Title = detailed ? "Equity Curve" : "",
                TextColor = OxyColors.White,
                PlotAreaBorderColor = OxyColors.Transparent,
                Background = OxyColors.Transparent
            };

            model.Axes.Add(new DateTimeAxis
            {
                Position = AxisPosition.Bottom,
                StringFormat = "dd/MM/yy",
                AxislineColor = OxyColors.Gray,
                TextColor = OxyColors.Gray,
                TicklineColor = OxyColors.Gray,
                MajorGridlineStyle = LineStyle.Solid,
                MajorGridlineColor = OxyColor.FromAColor(30, OxyColors.White)
            });

            model.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Right,
                AxislineColor = OxyColors.Gray,
                TextColor = OxyColors.Gray,
                TicklineColor = OxyColors.Gray,
                MajorGridlineStyle = LineStyle.Solid,
                MajorGridlineColor = OxyColor.FromAColor(30, OxyColors.White),
                StringFormat = "$0"
            });

            var areaSeries = new AreaSeries
            {
                Title = "Portfolio",
                Color = OxyColors.CornflowerBlue,
                Fill = OxyColor.FromAColor(60, OxyColors.CornflowerBlue),
                StrokeThickness = 2,
                MarkerType = MarkerType.None
            };

            DateTime currentDate = _result.LastDate;
            for (int i = _result.EquityCurve.Count - 1; i >= 0; i--)
            {
                var val = (double)_result.EquityCurve[i];
                areaSeries.Points.Add(new DataPoint(DateTimeAxis.ToDouble(currentDate), val));
                areaSeries.Points2.Add(new DataPoint(DateTimeAxis.ToDouble(currentDate), (double)_result.EquityCurve.Min() * 0.95));
                currentDate = currentDate.AddDays(-1);
            }

            areaSeries.Points.Reverse();
            areaSeries.Points2.Reverse();

            model.Series.Add(areaSeries);
            plotView.Model = model;
        }

        private void DisplayDrawdownCurve(string plotName)
        {
            var plotView = this.Controls.Find(plotName, true).FirstOrDefault() as PlotView;
            if (plotView == null) return;

            var model = new PlotModel
            {
                Title = "Underwater Plot (Drawdown)",
                TextColor = OxyColors.White,
                Background = OxyColors.Transparent
            };

            model.Axes.Add(new DateTimeAxis
            {
                Position = AxisPosition.Bottom,
                StringFormat = "dd/MM",
                TextColor = OxyColors.Gray,
                AxislineColor = OxyColors.Gray
            });

            model.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Right,
                StringFormat = "P1",
                TextColor = OxyColors.Gray,
                AxislineColor = OxyColors.Gray,
                Maximum = 0.05,
                MajorGridlineStyle = LineStyle.Dot,
                MajorGridlineColor = OxyColor.FromAColor(40, OxyColors.Gray)
            });

            var areaSeries = new AreaSeries
            {
                Color = OxyColors.IndianRed,
                Fill = OxyColor.FromAColor(80, OxyColors.IndianRed),
                StrokeThickness = 1
            };

            decimal maxPeak = _result.EquityCurve[0];
            DateTime currentDate = _result.LastDate.AddDays(-(_result.EquityCurve.Count - 1));

            foreach (var val in _result.EquityCurve)
            {
                if (val > maxPeak) maxPeak = val;
                double dd = (double)((val - maxPeak) / maxPeak);
                areaSeries.Points.Add(new DataPoint(DateTimeAxis.ToDouble(currentDate), dd));
                areaSeries.Points2.Add(new DataPoint(DateTimeAxis.ToDouble(currentDate), 0));
                currentDate = currentDate.AddDays(1);
            }

            model.Series.Add(areaSeries);
            plotView.Model = model;
        }

        private void DisplayMonteCarloHistogram()
        {
            var plotView = this.Controls.Find("monteCarloPlot", true).FirstOrDefault() as PlotView;
            if (plotView == null || _monteCarloResult == null || _monteCarloResult.SimulationSharpeRatios == null) return;

            var data = _monteCarloResult.SimulationSharpeRatios;
            if (!data.Any()) return;

            var model = new PlotModel
            {
                Title = "Monte Carlo Distribution (Sharpe Ratio)",
                TextColor = OxyColors.White,
                Background = OxyColors.Transparent
            };

            int binCount = 25;
            double min = data.Min();
            double max = data.Max();
            double range = max - min;
            double width = range / binCount;

            var bins = new int[binCount];
            foreach (var val in data)
            {
                int index = (int)((val - min) / width);
                if (index >= binCount) index = binCount - 1;
                if (index < 0) index = 0;
                bins[index]++;
            }

            var catAxis = new CategoryAxis
            {
                Position = AxisPosition.Bottom,
                Key = "CatAxis",
                Title = "Sharpe Ratio",
                TextColor = OxyColors.White,
                TicklineColor = OxyColors.White
            };

            var valAxis = new LinearAxis
            {
                Position = AxisPosition.Left,
                Key = "ValAxis",
                Title = "Frequency",
                TextColor = OxyColors.White,
                TicklineColor = OxyColors.White,
                MajorGridlineStyle = LineStyle.Solid,
                MajorGridlineColor = OxyColor.FromAColor(30, OxyColors.White)
            };

            model.Axes.Add(catAxis);
            model.Axes.Add(valAxis);

            var barSeries = new BarSeries
            {
                FillColor = OxyColors.Teal,
                StrokeColor = OxyColors.White,
                StrokeThickness = 1,
                XAxisKey = "ValAxis",
                YAxisKey = "CatAxis"
            };

            for (int i = 0; i < binCount; i++)
            {
                double center = min + (i * width) + (width / 2);
                catAxis.Labels.Add(center.ToString("F2"));
                barSeries.Items.Add(new BarItem { Value = bins[i] });
            }

            model.Series.Add(barSeries);
            plotView.Model = model;
        }

        #endregion

        #region Event Handlers

        private void OptimizeButton_Click(object sender, EventArgs e)
        {
            var btn = sender as Button;
            if (btn != null) btn.Enabled = false;
            Cursor = Cursors.WaitCursor;

            Task.Run(() =>
            {
                _optimizationResult = _runner.RunOptimization();

                this.Invoke(new Action(() =>
                {
                    UpdateOptimizationGrid();
                    var tabs = this.Controls.Find("mainTabControl", true)[0] as TabControl;
                    tabs.SelectedIndex = 3;
                    if (btn != null) btn.Enabled = true;
                    Cursor = Cursors.Default;
                    MessageBox.Show("Optimization Complete!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }));
            });
        }

        private void UpdateOptimizationGrid()
        {
            // 1. Ensure the grid exists and we have results
            if (!(base.Controls.Find("optimizationGrid", searchAllChildren: true).FirstOrDefault() is DataGridView grid) || _optimizationResult == null)
            {
                return;
            }

            // 2. Clear existing data
            grid.DataSource = null;
            grid.Rows.Clear();
            grid.Columns.Clear();

            // 3. Setup Columns
            grid.Columns.Add("Score", "Score (Sharpe)");
            grid.Columns.Add("Return", "Return");
            grid.Columns.Add("DD", "Max DD");
            grid.Columns.Add("Params", "Parameters");

            // 4. Populate Data
            if (_optimizationResult.AllRuns != null && _optimizationResult.AllRuns.Any())
            {
                // Sort runs by highest score first
                List<OptimizationRun> sortedRuns = _optimizationResult.AllRuns.OrderByDescending((OptimizationRun r) => r.Score).ToList();

                foreach (OptimizationRun run in sortedRuns)
                {
                    // Check if Parameters is null before using Select()
                    string paramStr = "N/A";
                    if (run.Parameters != null)
                    {
                        paramStr = string.Join(", ", run.Parameters.Select((KeyValuePair<string, int> kv) => $"{kv.Key}={kv.Value}"));
                    }

                    grid.Rows.Add(run.Score.ToString("F3"), run.TotalReturn.ToString("P2"), run.MaxDrawdown.ToString("P2"), paramStr);
                }
            }
            else
            {
                // Check if BestParams is null before using Select()
                string bestParams = "N/A";
                if (_optimizationResult.BestParameters != null)
                {
                    bestParams = string.Join(", ", _optimizationResult.BestParameters.Select((KeyValuePair<string, int> kv) => $"{kv.Key}={kv.Value}"));
                }

                grid.Rows.Add(_optimizationResult.BestScore.ToString("F3"), "N/A", "N/A", bestParams);
            }

            // 5. Adjust visuals
            grid.AutoResizeColumns();
        }

        private string ShowInputDialog(string text, string caption)
        {
            Form prompt = new Form()
            {
                Width = 400,
                Height = 180,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                Text = caption,
                StartPosition = FormStartPosition.CenterScreen,
                MinimizeBox = false,
                MaximizeBox = false
            };

            Label textLabel = new Label() { Left = 20, Top = 20, Text = text, AutoSize = true, ForeColor = Color.Black };
            TextBox textBox = new TextBox() { Left = 20, Top = 50, Width = 340, Text = "1000" };
            Button confirmation = new Button() { Text = "Ok", Left = 260, Width = 100, Top = 90, DialogResult = DialogResult.OK, BackColor = Color.LightGray };

            prompt.Controls.Add(textBox);
            prompt.Controls.Add(confirmation);
            prompt.Controls.Add(textLabel);
            prompt.AcceptButton = confirmation;

            return prompt.ShowDialog() == DialogResult.OK ? textBox.Text : "";
        }

        private void MonteCarloButton_Click(object sender, EventArgs e)
        {
            string input = ShowInputDialog("Number of simulations?", "Monte Carlo");
            if (!int.TryParse(input, out int simulations)) return;

            var btn = sender as Button;
            if (btn != null) btn.Enabled = false;
            Cursor = Cursors.WaitCursor;

            Task.Run(() =>
            {
                _monteCarloResult = _runner.RunMonteCarloValidation(simulations);

                this.Invoke(new Action(() =>
                {
                    DisplayMonteCarloHistogram();

                    var txt = this.Controls.Find("monteCarloStats", true).FirstOrDefault() as TextBox;
                    if (txt != null)
                    {
                        txt.Text = $"MONTE CARLO RESULTS ({simulations} simulations)\r\n\r\n" +
                                   $"Avg Sharpe:    {_monteCarloResult.MeanSharpeRatio:F3}\r\n" +
                                   $"Std Dev:       {_monteCarloResult.StdDevSharpeRatio:F3}\r\n" +
                                   $"Minimum:       {_monteCarloResult.MinSharpeRatio:F3}\r\n" +
                                   $"Maximum:       {_monteCarloResult.MaxSharpeRatio:F3}\r\n" +
                                   $"VaR 5%:        {_monteCarloResult.Percentile5SharpeRatio:F3}\r\n";
                    }

                    var tabs = this.Controls.Find("mainTabControl", true)[0] as TabControl;
                    tabs.SelectedIndex = 4;
                    if (btn != null) btn.Enabled = true;
                    Cursor = Cursors.Default;
                }));
            });
        }

        #endregion

        #region Style Helpers

        private void ApplyDarkTheme()
        {
            // Pass
        }

        private Button CreateStyledButton(string text, EventHandler onClick, Color backColor)
        {
            var btn = new Button
            {
                Text = text,
                FlatStyle = FlatStyle.Flat,
                BackColor = backColor,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.Click += onClick;
            return btn;
        }

        #endregion
    }
}