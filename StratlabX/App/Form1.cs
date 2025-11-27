using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace StratlabX
{
    public partial class Form1 : Form
    {
        // --- UI & Navigation ---
        private PictureBox _menuBackground;
        private Label _lblStart, _lblAbout, _lblQuit;

        // --- Animation Variables ---
        private Timer _genericTextTimer;
        private Label _targetLabelForAnim;
        private int _genericCharIndex;
        private string _textToAnimate;

        // --- Data & Selection ---
        private string _selectedStrategy = "";
        private List<string> _selectedAssets = new List<string>();
        private int _maxSelections = 1;

        // --- Text ---
        private const string TXT_WELCOME = "Welcome, \n\n It's Pierre Chartier, X2007, Head of trading Vol and Hybrids !";
        private const string TXT_STRATEGY = "Lay out your strategy.\n\nEvery second counts.";
        private const string TXT_MARKET = "Which market will you\n\nbe trading in ?";
        private const string TXT_COMMO = "Choose one commodity\n\nto trade.";
        private const string TXT_INDICES = "Choose wisely.\n\nYour future starts here.";
        private const string TXT_STOCKS = "Pick your champion.\n\nMake it count.";
        private const string TXT_PERIOD = "How far back\n\nshould we look?";

        // --- About Page Content ---
        private readonly string[] _aboutSlides = {
            "About Stratlab X\n\n🌃 The Story\nParis, 2025. Markets are volatile, and alpha is scarce. You embody Pierre Chartier (X2007), a brilliant vol & hybrids trader obsessed with mathematical perfection.\n\nWelcome to Stratlab X. It's not just code, it's your competitive advantage.",
            "🎯 The Mission (Gameplay)\n\nStratlab X is a high-performance event-driven backtesting simulator developed in C#.\nYour goal is to transform raw data into net profits by validating rigorous market hypotheses.",
            "🛠️ Tech Specs (Under the Hood)\n\nStratlab X is an academic project realized as part of the Master 272 in Economic and Financial Engineering.\nIt demonstrates an advanced mastery of modern software architecture:\nLanguage: C# (.NET)"
        };
        private int _aboutSlideIndex = 0;
        private Label _aboutTextLabel;

        public Form1()
        {
            InitializeComponent();
            ConfigWindow();

            try
            {
                string iconName = "StratlabX.ico";
                string iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, iconName);

                if (!File.Exists(iconPath))
                    iconPath = Path.Combine(Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory).Parent.Parent.FullName, iconName);

                if (File.Exists(iconPath)) this.Icon = new Icon(iconPath);
            }
            catch { }
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            // Start Music
            MusicPlayer.PlayLoop("BackgroundMusic.wav");
            CreateMainMenu();
        }

        private void ConfigWindow()
        {
            this.Text = "StratLab X";
            this.ClientSize = new Size(1280, 720);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.BackColor = Color.Black;
        }

        // ====================================================================================
        // 1. DATA LOADING ENGINE
        // ====================================================================================
        private Dictionary<string, List<string>> LoadExcelData(string fileName, string groupCol, string nameCol)
        {
            var result = new Dictionary<string, List<string>>();
            string dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "DataBase", fileName);

            if (!File.Exists(dbPath))
                dbPath = Path.Combine(Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory).Parent.Parent.FullName, "DataBase", fileName);

            if (!File.Exists(dbPath)) return null;

            string[] providers = { "Microsoft.ACE.OLEDB.16.0", "Microsoft.ACE.OLEDB.12.0" };

            foreach (var provider in providers)
            {
                try
                {
                    string connStr = $"Provider={provider};Data Source={dbPath};Extended Properties=\"Excel 12.0 Xml;HDR=YES;IMEX=1\"";
                    using (var conn = new OleDbConnection(connStr))
                    {
                        conn.Open();
                        var schema = conn.GetOleDbSchemaTable(OleDbSchemaGuid.Tables, null);
                        string sheetName = null;

                        foreach (DataRow row in schema.Rows)
                        {
                            string name = row["TABLE_NAME"].ToString();
                            if (!name.Contains("Data") && !name.Contains("Filter"))
                            {
                                sheetName = name;
                                break;
                            }
                        }
                        if (sheetName == null && schema.Rows.Count > 0)
                            sheetName = schema.Rows[0]["TABLE_NAME"].ToString();

                        if (sheetName == null) return null;

                        string query = $"SELECT [{groupCol}], [{nameCol}] FROM [{sheetName}]";
                        using (var cmd = new OleDbCommand(query, conn))
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                string group = reader[groupCol]?.ToString() ?? "Other";
                                string name = reader[nameCol]?.ToString();

                                if (!string.IsNullOrWhiteSpace(name))
                                {
                                    if (!result.ContainsKey(group)) result[group] = new List<string>();
                                    result[group].Add(name);
                                }
                            }
                        }
                        return result;
                    }
                }
                catch { continue; }
            }
            return null;
        }

        // ====================================================================================
        // 2. MAIN MENU
        // ====================================================================================
        private void CreateMainMenu()
        {
            this.Controls.Clear();
            Image bgImg = LoadImage("menubackground.png") ?? LoadImage("MenuBackground.png");

            if (bgImg != null)
            {
                _menuBackground = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.StretchImage, Image = bgImg };
                this.Controls.Add(_menuBackground);

                _lblStart = CreateMenuButton("Start Game", 28f);
                _lblAbout = CreateMenuButton("About", 26f);
                _lblQuit = CreateMenuButton("Quit", 26f);

                _lblStart.Click += (s, e) => { MusicPlayer.PlaySFX("click.wav"); StartGameSequence(); };
                _lblAbout.Click += (s, e) => { MusicPlayer.PlaySFX("click.wav"); ShowAboutPage(); };
                _lblQuit.Click += (s, e) => this.Close();

                int cx = (ClientSize.Width - 300) / 2;
                int cy = ClientSize.Height / 2 + 50;

                _lblStart.Location = new Point(cx, cy);
                _lblAbout.Location = new Point(cx, cy + 70);
                _lblQuit.Location = new Point(cx, cy + 140);

                // --- VOLUME SLIDER ---
                VolumeSlider volSlider = new VolumeSlider();
                volSlider.Location = new Point(ClientSize.Width - 100, ClientSize.Height - 220); // Position in bottom-right
                volSlider.Value = 50;
                volSlider.Cursor = Cursors.Hand;

                // Update volume when slider moves
                volSlider.ValueChanged += (val) => MusicPlayer.SetVolume(val);

                _menuBackground.Controls.Add(_lblStart);
                _menuBackground.Controls.Add(_lblAbout);
                _menuBackground.Controls.Add(_lblQuit);
                _menuBackground.Controls.Add(volSlider);
            }
            else
            {
                this.BackColor = Color.Black;
                var start = new Button { Text = "Start", Size = new Size(200, 50), Location = new Point((Width - 200) / 2, 300) };
                start.Click += (s, e) => StartGameSequence();
                this.Controls.Add(start);
            }
        }

        private Label CreateMenuButton(string text, float size)
        {
            var lbl = new Label
            {
                Text = text,
                Size = new Size(300, 60),
                BackColor = Color.Transparent,
                ForeColor = Color.White,
                Font = new Font("minecraft", size, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand
            };
            lbl.MouseEnter += (s, e) =>
            {
                MusicPlayer.PlaySFX("hover.wav");
                lbl.ForeColor = Color.Gold;
            };
            lbl.MouseLeave += (s, e) => { lbl.ForeColor = Color.White; };
            return lbl;
        }

        private void StartGameSequence()
        {
            if (_menuBackground != null) _menuBackground.Visible = false;
            ShowPage("Welcome.png", TXT_WELCOME, box =>
            {
                CreateBackButton(box, () =>
                {
                    if (_menuBackground != null) _menuBackground.Visible = true;
                    box.Dispose();
                });
                CreateNextArrow(box, () => ShowStrategySelector());
            });
        }

        // ====================================================================================
        // 3. PAGE MANAGEMENT & NAVIGATION
        // ====================================================================================
        private void ShowPage(string imgName, string animText, Action<PictureBox> setupControls)
        {
            if (_genericTextTimer != null) { _genericTextTimer.Stop(); }

            var box = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.StretchImage,
                BackColor = Color.Black
            };

            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, imgName);
            if (!File.Exists(path)) path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Year.png"); // Fallback
            if (File.Exists(path)) box.Image = Image.FromFile(path);

            this.Controls.Add(box);
            box.BringToFront();

            _targetLabelForAnim = new Label
            {
                Text = "",
                AutoSize = true,
                Location = new Point(150, ClientSize.Height - 165),
                BackColor = Color.Transparent,
                ForeColor = Color.White,
                Font = new Font("minecraft", 18, FontStyle.Bold)
            };
            box.Controls.Add(_targetLabelForAnim);

            _textToAnimate = animText;
            _genericCharIndex = 0;
            _genericTextTimer = new Timer { Interval = 40 };
            _genericTextTimer.Tick += (s, e) =>
            {
                if (_targetLabelForAnim != null && _genericCharIndex < _textToAnimate.Length)
                    _targetLabelForAnim.Text += _textToAnimate[_genericCharIndex++];
                else
                    _genericTextTimer.Stop();
            };
            _genericTextTimer.Start();

            setupControls(box);
        }

        private void CreateBackButton(PictureBox parent, Action onClick)
        {
            var lbl = new Label
            {
                Text = "Back",
                Size = new Size(100, 40),
                Location = new Point(70, ClientSize.Height - 50),
                BackColor = Color.Transparent,
                ForeColor = Color.White,
                Font = new Font("minecraft", 14, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand
            };
            lbl.MouseEnter += (s, e) => { MusicPlayer.PlaySFX("hover.wav"); lbl.ForeColor = Color.Gold; };
            lbl.MouseLeave += (s, e) => { lbl.ForeColor = Color.White; };
            lbl.Click += (s, e) => { MusicPlayer.PlaySFX("click.wav"); onClick(); };
            parent.Controls.Add(lbl);
            lbl.BringToFront();
        }

        private void CreateNextArrow(PictureBox parent, Action onClick)
        {
            var pnl = new Panel
            {
                Size = new Size(100, 100),
                BackColor = Color.FromArgb(100, 100, 150),
                Cursor = Cursors.Hand,
                Location = new Point(ClientSize.Width - 130, ClientSize.Height - 130)
            };
            GraphicsPath gp = new GraphicsPath(); gp.AddEllipse(0, 0, 100, 100); pnl.Region = new Region(gp);

            var lbl = new Label
            {
                Text = "→",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 40, FontStyle.Bold),
                BackColor = Color.Transparent
            };

            EventHandler doClick = (s, e) => { MusicPlayer.PlaySFX("click.wav"); onClick(); };
            lbl.Click += doClick;
            pnl.Click += doClick;

            pnl.MouseEnter += (s, e) => { MusicPlayer.PlaySFX("hover.wav"); pnl.BackColor = Color.FromArgb(120, 120, 170); };
            pnl.MouseLeave += (s, e) => pnl.BackColor = Color.FromArgb(100, 100, 150);
            lbl.MouseEnter += (s, e) => { MusicPlayer.PlaySFX("hover.wav"); pnl.BackColor = Color.FromArgb(120, 120, 170); };

            pnl.Controls.Add(lbl);
            parent.Controls.Add(pnl);
            pnl.BringToFront();
        }

        // ====================================================================================
        // 4. SPECIFIC PAGE LOGIC
        // ====================================================================================

        private void ShowStrategySelector()
        {
            ShowPage("Strategy.png", TXT_STRATEGY, box =>
            {
                CreateBackButton(box, () => { box.Dispose(); StartGameSequence(); });

                int w = 750, h = 60, x = 120, cy = ClientSize.Height / 2;

                var btnPairs = CreateSelectionButton("Pairs Trading", w, h, new Point(x, cy - 50));
                btnPairs.Click += (s, e) =>
                {
                    MusicPlayer.PlaySFX("click.wav");
                    _selectedStrategy = "Pairs Trading"; _maxSelections = 2; _selectedAssets.Clear();
                    box.Dispose(); ShowMarketSelector();
                };

                var btnMA = CreateSelectionButton("Moving Average", w, h, new Point(x, cy + 50));
                btnMA.Click += (s, e) =>
                {
                    MusicPlayer.PlaySFX("click.wav");
                    _selectedStrategy = "Moving Average"; _maxSelections = 1; _selectedAssets.Clear();
                    box.Dispose(); ShowMarketSelector();
                };

                box.Controls.Add(btnPairs);
                box.Controls.Add(btnMA);
            });
        }

        private void ShowMarketSelector()
        {
            ShowPage("Market.png", TXT_MARKET, box =>
            {
                CreateBackButton(box, () => { box.Dispose(); ShowStrategySelector(); });

                int w = 750, h = 60, x = 120, cy = ClientSize.Height / 2;

                var btnCommo = CreateSelectionButton("COMMODITIES", w, h, new Point(x, cy - 100));
                btnCommo.Click += (s, e) => { MusicPlayer.PlaySFX("click.wav"); box.Dispose(); ShowAssetSelector("COMMODITIES"); };

                var btnIndex = CreateSelectionButton("INDICES", w, h, new Point(x, cy));
                btnIndex.Click += (s, e) => { MusicPlayer.PlaySFX("click.wav"); box.Dispose(); ShowAssetSelector("INDICES"); };

                var btnStock = CreateSelectionButton("STOCKS", w, h, new Point(x, cy + 100));
                btnStock.Click += (s, e) => { MusicPlayer.PlaySFX("click.wav"); box.Dispose(); ShowAssetSelector("STOCKS"); };

                box.Controls.Add(btnCommo); box.Controls.Add(btnIndex); box.Controls.Add(btnStock);
            });
        }

        private void ShowAssetSelector(string type)
        {
            string img = "Year.png";
            string txt = type == "COMMODITIES" ? TXT_COMMO : (type == "INDICES" ? TXT_INDICES : TXT_STOCKS);
            string file = type == "COMMODITIES" ? "Commo.xlsx" : (type == "INDICES" ? "Indices.xlsx" : "Stocks.xlsx");
            string groupCol = type == "COMMODITIES" ? "Category" : (type == "INDICES" ? "Region" : "Sector");
            string nameCol = type == "COMMODITIES" ? "Name" : (type == "INDICES" ? "Index" : "Stock");

            ShowPage(img, txt, box =>
            {
                CreateBackButton(box, () => { box.Dispose(); ShowMarketSelector(); });

                var panel = new FlowLayoutPanel
                {
                    Location = new Point(140, 260),
                    Size = new Size(700, 205),
                    BackColor = Color.FromArgb(45, 45, 45),
                    AutoScroll = true,
                    FlowDirection = FlowDirection.TopDown,
                    WrapContents = false,
                    Padding = new Padding(10)
                };
                box.Controls.Add(panel); panel.BringToFront();

                var data = LoadExcelData(file, groupCol, nameCol);

                if (data != null && data.Count > 0)
                {
                    foreach (var group in data.Keys)
                    {
                        var hdr = new Label
                        {
                            Text = group,
                            ForeColor = Color.Gold,
                            Font = new Font("minecraft", 11, FontStyle.Bold),
                            AutoSize = true,
                            Margin = new Padding(5, 15, 5, 5)
                        };
                        panel.Controls.Add(hdr);

                        foreach (var item in data[group])
                        {
                            CreateAssetCard(panel, item);
                        }
                    }
                }
                else
                {
                    var errLbl = new Label { Text = "Data not found: " + file, ForeColor = Color.Red, AutoSize = true };
                    panel.Controls.Add(errLbl);
                }
            });
        }

        private void CreateAssetCard(FlowLayoutPanel panel, string name)
        {
            var p = new Panel
            {
                Size = new Size(panel.ClientSize.Width - 30, 50),
                BackColor = Color.FromArgb(50, 50, 50),
                Margin = new Padding(5),
                Cursor = Cursors.Hand
            };

            var l1 = new Label
            {
                Text = name,
                Dock = DockStyle.Fill,
                ForeColor = Color.White,
                Font = new Font("minecraft", 10, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(10, 0, 0, 0)
            };

            p.Controls.Add(l1);
            string key = name;

            void ToggleSelection()
            {
                MusicPlayer.PlaySFX("click.wav");
                if (_selectedAssets.Contains(key))
                {
                    _selectedAssets.Remove(key);
                    p.BackColor = Color.FromArgb(50, 50, 50);
                }
                else
                {
                    if (_selectedAssets.Count >= _maxSelections)
                    {
                        MessageBox.Show($"Limit reached: max {_maxSelections} asset(s) for {_selectedStrategy}."); return;
                    }
                    _selectedAssets.Add(key);
                    p.BackColor = Color.FromArgb(100, 100, 150);

                    if (_selectedAssets.Count == _maxSelections)
                    {
                        var t = new Timer { Interval = 300 };
                        t.Tick += (ss, ee) =>
                        {
                            t.Stop();
                            panel.Parent.Dispose();
                            ShowPeriodSelector();
                        };
                        t.Start();
                    }
                }
            }

            p.Click += (s, e) => ToggleSelection();
            l1.Click += (s, e) => ToggleSelection();

            EventHandler enter = (s, e) =>
            {
                if (!_selectedAssets.Contains(key))
                {
                    MusicPlayer.PlaySFX("hover.wav");
                    p.BackColor = Color.FromArgb(80, 80, 80);
                }
            };
            EventHandler leave = (s, e) =>
            {
                if (!_selectedAssets.Contains(key)) p.BackColor = Color.FromArgb(50, 50, 50);
            };

            p.MouseEnter += enter; p.MouseLeave += leave;
            l1.MouseEnter += enter;

            panel.Controls.Add(p);
        }

        private void ShowPeriodSelector()
        {
            ShowPage("Year.png", TXT_PERIOD, box =>
            {
                CreateBackButton(box, () => { box.Dispose(); ShowMarketSelector(); });

                int w = 750, h = 60, x = 120, cy = ClientSize.Height / 2;
                var b3 = CreateSelectionButton("3 YEARS", w, h, new Point(x, cy - 60));
                var b5 = CreateSelectionButton("5 YEARS", w, h, new Point(x, cy + 20));
                var b10 = CreateSelectionButton("10 YEARS", w, h, new Point(x, cy + 100));

                b3.Click += (s, e) => { MusicPlayer.PlaySFX("click.wav"); StartBacktest("3Y"); };
                b5.Click += (s, e) => { MusicPlayer.PlaySFX("click.wav"); StartBacktest("5Y"); };
                b10.Click += (s, e) => { MusicPlayer.PlaySFX("click.wav"); StartBacktest("10Y"); };

                box.Controls.Add(b3); box.Controls.Add(b5); box.Controls.Add(b10);
            });
        }

        // ====================================================================================
        // 5. BACKTEST EXECUTION
        // ====================================================================================
        private void StartBacktest(string period)
        {
            using (var cashForm = new CashInputForm())
            {
                if (cashForm.ShowDialog() != DialogResult.OK) return;
                decimal initialCash = cashForm.InitialCash;

                var loadingForm = new Form
                {
                    Text = "Loading",
                    Size = new Size(400, 150),
                    StartPosition = FormStartPosition.CenterScreen,
                    FormBorderStyle = FormBorderStyle.FixedDialog,
                    ControlBox = false
                };

                loadingForm.Controls.Add(new Label
                {
                    Text = "Executing backtest...",
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Font = new Font("Arial", 12)
                });

                Task.Run(() =>
                {
                    BacktestResult result = null;

                    try
                    {
                        var runner = new BacktestRunner(_selectedStrategy, _selectedAssets, period, initialCash);
                        result = runner.RunBacktest();
                    }
                    catch (Exception ex)
                    {
                        // If an exception occurs during the backtest
                        result = new BacktestResult
                        {
                            Success = false,
                            ErrorMessage = $"Critical Exception: {ex.Message}\n\nStack: {ex.StackTrace}"
                        };
                    }

                    this.Invoke(new Action(() =>
                    {
                        loadingForm.Close();

                        // ===== COMPLETE RESULT VALIDATION =====
                        if (result == null)
                        {
                            MessageBox.Show("Error: The backtest returned no result.",
                                "Critical Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            return;
                        }

                        if (!result.Success)
                        {
                            MessageBox.Show($"Error: {result.ErrorMessage}",
                                "Backtest Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            return;
                        }

                        // ===== EQUITY CURVE VALIDATION =====
                        if (result.EquityCurve == null || result.EquityCurve.Count == 0)
                        {
                            MessageBox.Show("Error: No equity curve data available.\n\n" +
                                "The backtest ran but produced no results.",
                                "Data Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }

                        // ===== OPEN THE RESULTS FORM =====
                        try
                        {
                            var runner = new BacktestRunner(_selectedStrategy, _selectedAssets, period, initialCash);
                            var resultsForm = new ResultsForm(result, runner);

                            if (resultsForm.ShowDialog() == DialogResult.Yes)
                            {
                                CreateMainMenu();
                                _selectedAssets.Clear();
                                _selectedStrategy = "";
                            }
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"Error displaying results:\n\n{ex.Message}",
                                "Interface Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }));
                });

                loadingForm.ShowDialog();
            }
        }

        // ====================================================================================
        // 6. ABOUT PAGE
        // ====================================================================================
        private void ShowAboutPage()
        {
            try
            {
                this.Controls.Clear();
                string bgPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "MenuBackground.png");
                PictureBox bg = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.StretchImage, BackColor = Color.Black };
                if (File.Exists(bgPath)) bg.Image = Image.FromFile(bgPath);
                this.Controls.Add(bg);

                var pnl = new Panel { Size = new Size(700, 450), BackColor = Color.FromArgb(30, 30, 30) };
                pnl.Location = new Point((Width - 700) / 2, (Height - 450) / 2);

                GraphicsPath gp = new GraphicsPath();
                int r = 34;
                gp.AddArc(0, 0, r, r, 180, 90); gp.AddArc(pnl.Width - r, 0, r, r, 270, 90);
                gp.AddArc(pnl.Width - r, pnl.Height - r, r, r, 0, 90); gp.AddArc(0, pnl.Height - r, r, r, 90, 90);
                pnl.Region = new Region(gp);
                bg.Controls.Add(pnl); pnl.BringToFront();

                _aboutTextLabel = new Label
                {
                    Size = new Size(640, 330),
                    Location = new Point(30, 30),
                    ForeColor = Color.White,
                    Font = new Font("minecraft", 14),
                    TextAlign = ContentAlignment.TopLeft
                };
                pnl.Controls.Add(_aboutTextLabel);

                Label lblNext = new Label
                {
                    Text = ">",
                    Size = new Size(60, 40),
                    Location = new Point(620, 390),
                    BackColor = Color.FromArgb(100, 100, 150),
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 22, FontStyle.Bold),
                    TextAlign = ContentAlignment.MiddleCenter,
                    Cursor = Cursors.Hand
                };

                Label lblBack = new Label
                {
                    Text = "Back",
                    Size = new Size(100, 40),
                    Location = new Point(30, 395),
                    ForeColor = Color.White,
                    Font = new Font("minecraft", 14, FontStyle.Bold),
                    TextAlign = ContentAlignment.MiddleLeft,
                    Cursor = Cursors.Hand
                };

                _aboutSlideIndex = 0;
                void UpdateSlide() { _aboutTextLabel.Text = _aboutSlides[_aboutSlideIndex]; }
                UpdateSlide();

                lblNext.Click += (s, e) =>
                {
                    MusicPlayer.PlaySFX("click.wav");
                    _aboutSlideIndex = (_aboutSlideIndex + 1) % _aboutSlides.Length;
                    UpdateSlide();
                };

                lblBack.Click += (s, e) => { MusicPlayer.PlaySFX("click.wav"); CreateMainMenu(); };

                lblBack.MouseEnter += (s, e) => { MusicPlayer.PlaySFX("hover.wav"); lblBack.ForeColor = Color.Gold; };
                lblBack.MouseLeave += (s, e) => lblBack.ForeColor = Color.White;
                lblNext.MouseEnter += (s, e) => { MusicPlayer.PlaySFX("hover.wav"); lblNext.BackColor = Color.FromArgb(120, 120, 170); };
                lblNext.MouseLeave += (s, e) => lblNext.BackColor = Color.FromArgb(100, 100, 150);

                pnl.Controls.Add(lblNext);
                pnl.Controls.Add(lblBack);
            }
            catch { CreateMainMenu(); }
        }

        // ====================================================================================
        // 7. GRAPHICS HELPERS
        // ====================================================================================
        private Label CreateSelectionButton(string txt, int w, int h, Point loc)
        {
            var lbl = new Label
            {
                Text = txt,
                Size = new Size(w, h),
                Location = loc,
                BackColor = Color.Transparent,
                ForeColor = Color.White,
                Font = new Font("minecraft", 14, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand
            };

            GraphicsPath gp = new GraphicsPath();
            int r = 30;
            gp.AddArc(0, 0, r, r, 180, 90); gp.AddArc(w - r, 0, r, r, 270, 90);
            gp.AddArc(w - r, h - r, r, r, 0, 90); gp.AddArc(0, h - r, r, r, 90, 90);
            lbl.Region = new Region(gp);

            lbl.MouseEnter += (s, e) => { MusicPlayer.PlaySFX("hover.wav"); lbl.BackColor = Color.White; lbl.ForeColor = Color.Black; };
            lbl.MouseLeave += (s, e) => { lbl.BackColor = Color.Transparent; lbl.ForeColor = Color.White; };
            return lbl;
        }

        private Image LoadImage(string name)
        {
            try
            {
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, name);
                if (!File.Exists(path)) path = Path.Combine(Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory).Parent.Parent.FullName, name);
                return File.Exists(path) ? Image.FromFile(path) : null;
            }
            catch { return null; }
        }
    }

    // ====================================================================================
    // 8. MUSIC PLAYER 
    // ====================================================================================
    public static class MusicPlayer
    {
        [DllImport("winmm.dll")]
        private static extern long mciSendString(string strCommand, StringBuilder strReturn, int iReturnLength, IntPtr hwndCallback);

        public static void PlayLoop(string fileName)
        {
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, fileName);

            if (!File.Exists(path))
            {
                try
                {
                    path = Path.Combine(Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory).Parent.Parent.FullName, fileName);
                }
                catch { }
            }

            if (!File.Exists(path)) return;

            try
            {
                mciSendString("close BackgroundMusic", null, 0, IntPtr.Zero);

                // TRY 1: MPEGVIDEO (Most compatible)
                // Quotes are mandatory for paths with spaces
                string command = $"open \"{path}\" type mpegvideo alias BackgroundMusic";
                long result = mciSendString(command, null, 0, IntPtr.Zero);

                // TRY 2: WAVEAUDIO (Specific for WAV if try 1 fails)
                if (result != 0)
                {
                    command = $"open \"{path}\" type waveaudio alias BackgroundMusic";
                    mciSendString(command, null, 0, IntPtr.Zero);
                }

                mciSendString("play BackgroundMusic repeat", null, 0, IntPtr.Zero);
                SetVolume(50);
            }
            catch { }
        }

        public static void SetVolume(int volume)
        {
            int mciVolume = volume * 10;
            mciSendString($"setaudio BackgroundMusic volume to {mciVolume}", null, 0, IntPtr.Zero);
        }

        public static void Stop()
        {
            mciSendString("close BackgroundMusic", null, 0, IntPtr.Zero);
        }

        public static void PlaySFX(string fileName)
        {
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, fileName);
            if (!File.Exists(path))
            {
                try
                {
                    path = Path.Combine(Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory).Parent.Parent.FullName, fileName);
                }
                catch { }
            }

            if (File.Exists(path))
            {
                try { using (var player = new System.Media.SoundPlayer(path)) { player.Play(); } } catch { }
            }
        }
    }

    // ====================================================================================
    // 9. VOLUME SLIDER 
    // ====================================================================================
    public class VolumeSlider : Control, IDisposable
    {
        private Image _volumeOnImage;
        private Image _volumeOffImage;
        private bool _disposed = false;

        // --- State Variables ---
        private bool _isSliderVisible = false;
        private int _previousVolume = 50;

        // Constants for drawing
        private const int THUMB_SIZE = 12;
        private const int TRACK_WIDTH = 6; 
        private const int ICON_SIZE = 40;
        private const int MARGIN = 10;

        public int Value { get; set; } = 50;
        public int Max { get; set; } = 100;
        public event Action<int> ValueChanged;

        public VolumeSlider()
        {
            this.SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            this.BackColor = Color.Transparent;
            this.Size = new Size(80, 200);
            _previousVolume = this.Value;
            LoadVolumeIcons();
        }

        private void LoadVolumeIcons()
        {
            try
            {
                string basePath = AppDomain.CurrentDomain.BaseDirectory;
                string iconPathOn = Path.Combine(basePath, "volume_on.png");
                string iconPathOff = Path.Combine(basePath, "volume_off.png");

                if (!File.Exists(iconPathOn))
                {
                    basePath = Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory).Parent.Parent.FullName;
                    iconPathOn = Path.Combine(basePath, "volume_on.png");
                    iconPathOff = Path.Combine(basePath, "volume_off.png");
                }

                if (File.Exists(iconPathOn)) _volumeOnImage = Image.FromFile(iconPathOn);
                if (File.Exists(iconPathOff)) _volumeOffImage = Image.FromFile(iconPathOff);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Could not load volume icons: {ex.Message}");
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            // --- Draw Volume Icon (always visible) ---
            if (_volumeOnImage != null && _volumeOffImage != null)
            {
                Image iconToDraw = (Value == 0) ? _volumeOffImage : _volumeOnImage;
                int iconX = this.Width - ICON_SIZE - MARGIN;
                int iconY = this.Height - ICON_SIZE - MARGIN;
                e.Graphics.DrawImage(iconToDraw, iconX, iconY, ICON_SIZE, ICON_SIZE);
            }

            // --- Draw Slider (track, fill, thumb) only if visible ---
            if (_isSliderVisible)
            {
                int trackX = this.Width - TRACK_WIDTH - MARGIN;
                int trackTopY = MARGIN;
                int trackHeight = this.Height - 2 * MARGIN;
                int radius = TRACK_WIDTH / 2;

                // --- Draw Track (background with rounded ends) ---
                using (var trackPath = new GraphicsPath())
                {
                    trackPath.AddArc(trackX, trackTopY, TRACK_WIDTH, TRACK_WIDTH, 180, 180);
                    trackPath.AddArc(trackX, trackTopY + trackHeight - TRACK_WIDTH, TRACK_WIDTH, TRACK_WIDTH, 0, 180);
                    trackPath.CloseFigure();
                    using (var trackBrush = new SolidBrush(Color.FromArgb(70, 70, 70)))
                    {
                        e.Graphics.FillPath(trackBrush, trackPath);
                    }
                }

                // --- Draw Fill (with gradient and rounded ends) ---
                float percent = (Max > 0) ? (float)Value / Max : 0;
                int fillHeight = (int)(trackHeight * percent);
                int fillY = trackTopY + trackHeight - fillHeight;

                if (fillHeight > 0)
                {
                    using (var fillPath = new GraphicsPath())
                    {
                        fillPath.AddArc(trackX, fillY, TRACK_WIDTH, TRACK_WIDTH, 180, 180);
                        if (fillHeight > TRACK_WIDTH)
                        {
                            fillPath.AddRectangle(new Rectangle(trackX, fillY + radius, TRACK_WIDTH, fillHeight - TRACK_WIDTH));
                        }
                        fillPath.AddArc(trackX, trackTopY + trackHeight - TRACK_WIDTH, TRACK_WIDTH, TRACK_WIDTH, 0, 180);
                        fillPath.CloseFigure();

                        // Use a gradient for a more dynamic look
                        using (var fillBrush = new LinearGradientBrush(new Rectangle(trackX, fillY, TRACK_WIDTH, fillHeight), Color.Gold, Color.FromArgb(255, 220, 100), LinearGradientMode.Vertical))
                        {
                            e.Graphics.FillPath(fillBrush, fillPath);
                        }
                    }
                }

                // --- Draw Thumb (with a soft glow effect) ---
                int thumbY = fillY - (THUMB_SIZE / 2);
                int thumbX = trackX - (THUMB_SIZE - TRACK_WIDTH) / 2;

                // Draw the glow
                using (var glowBrush = new SolidBrush(Color.FromArgb(50, 255, 255, 255)))
                {
                    e.Graphics.FillEllipse(glowBrush, thumbX - 2, thumbY - 2, THUMB_SIZE + 4, THUMB_SIZE + 4);
                }
                // Draw the main thumb
                using (var thumbBrush = new SolidBrush(Color.White))
                {
                    e.Graphics.FillEllipse(thumbBrush, thumbX, thumbY, THUMB_SIZE, THUMB_SIZE);
                }
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _isSliderVisible = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _isSliderVisible = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                Rectangle iconRect = new Rectangle(this.Width - ICON_SIZE - MARGIN, this.Height - ICON_SIZE - MARGIN, ICON_SIZE, ICON_SIZE);

                if (iconRect.Contains(e.Location))
                {
                    if (Value > 0)
                    {
                        _previousVolume = Value;
                        Value = 0;
                    }
                    else
                    {
                        Value = _previousVolume;
                    }
                    ValueChanged?.Invoke(Value);
                    Invalidate();
                }
                else if (_isSliderVisible)
                {
                    UpdateValue(e.Y);
                }
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && _isSliderVisible)
            {
                UpdateValue(e.Y);
            }
            base.OnMouseMove(e);
        }

        private void UpdateValue(int mouseY)
        {
            int trackTopY = MARGIN;
            int trackHeight = this.Height - 2 * MARGIN;

            float percent = 1.0f - (float)(mouseY - trackTopY) / trackHeight;

            if (percent < 0) percent = 0;
            if (percent > 1) percent = 1;

            int newValue = (int)(percent * Max);
            if (newValue != Value)
            {
                Value = newValue;
                if (Value > 0) _previousVolume = Value;

                Invalidate();
                ValueChanged?.Invoke(Value);
            }
        }

        // Implement IDisposable to properly release image resources
        public new void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }
        protected override void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                if (disposing)
                {
                    _volumeOnImage?.Dispose();
                    _volumeOffImage?.Dispose();
                }
                _disposed = true;
            }
            base.Dispose(disposing);
        }
    }
}