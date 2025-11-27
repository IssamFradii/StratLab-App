using StratlabX.Analytics;
using StratlabX.Core;
using StratlabX.Models;
using StratlabX.Strategies;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace StratlabX
{
    public class BacktestRunner
    {
        private readonly string _strategy;
        private readonly List<string> _selectedAssets;
        private readonly string _period;
        private readonly decimal _initialCash;
        private DateTime _lastDate;

        public BacktestRunner(string strategy, List<string> selectedAssets, string period, decimal initialCash)
        {
            _strategy = strategy;
            _selectedAssets = selectedAssets;
            _period = period;
            _initialCash = initialCash;
        }

        // --- MAIN BACKTEST METHOD ---
        public BacktestResult RunBacktest()
        {
            try
            {
                int years = int.Parse(_period.ToUpper().Replace("Y", "").Replace("EARS", "").Trim());
                var portfolio = new Portfolio(_initialCash);

                // --- MOVING AVERAGE ---
                if (_strategy == "Moving Average")
                {
                    if (_selectedAssets.Count != 1)
                        return Fail($"Moving Average requires 1 asset. Selection: {_selectedAssets.Count}.");

                    string asset = _selectedAssets[0];
                    var data = LoadSmartData(asset, years);

                    if (data == null || data.Count < 50)
                        return Fail($"Not enough data for {asset}.");

                    _lastDate = data.Last().Date;

                    var strat = new MACrossover(10, 20, portfolio);
                    strat.SetAssetTicker(asset);

                    var engine = new Backtest(strat, portfolio, data, asset);
                    engine.Run();

                    return BuildResult(engine);
                }
                // --- PAIRS TRADING ---
                else
                {
                    if (_selectedAssets.Count != 2)
                        return Fail($"Pairs Trading requires 2 assets. Selection: {_selectedAssets.Count}.");

                    string asset1 = _selectedAssets[0];
                    string asset2 = _selectedAssets[1];

                    var data1 = LoadSmartData(asset1, years);
                    var data2 = LoadSmartData(asset2, years);

                    if (data1 == null || data1.Count < 50) return Fail($"Insufficient data for {asset1}");
                    if (data2 == null || data2.Count < 50) return Fail($"Insufficient data for {asset2}");

                    // Aligning dates
                    var commonDates = data1.Select(p => p.Date)
                                             .Intersect(data2.Select(p => p.Date))
                                             .OrderBy(d => d).ToList();

                    if (commonDates.Count < 50)
                        return Fail("Assets do not have enough common dates.");

                    var aligned1 = commonDates.Select(d => data1.First(p => p.Date == d)).ToList();
                    var aligned2 = commonDates.Select(d => data2.First(p => p.Date == d)).ToList();

                    _lastDate = commonDates.Last();

                    // Default parameters for the simple backtest
                    var strat = new PairsTrading(asset1, asset2, 2.0m, 0.0m, 20, portfolio);
                    var engine = new PairsBacktest(strat, portfolio, aligned1, aligned2, asset1, asset2);
                    engine.Run();

                    return BuildResult(engine);
                }
            }
            catch (Exception ex)
            {
                return Fail($"Critical Error: {ex.Message}");
            }
        }

        // --- OPTIMIZATION METHOD ---
        public OptimizationResult RunOptimization()
        {
            try
            {
                int years = int.Parse(_period.Replace("Y", ""));
                var optimizer = new Optimizer();

                if (_strategy == "Pairs Trading")
                {
                    if (_selectedAssets.Count != 2)
                        return new OptimizationResult { Report = "Error: Pairs Trading requires 2 assets." };

                    var data1 = LoadSmartData(_selectedAssets[0], years);
                    var data2 = LoadSmartData(_selectedAssets[1], years);

                    if (data1 == null || data2 == null)
                        return new OptimizationResult { Report = "Error loading data." };

                    // Date synchronization
                    var commonDates = data1.Select(b => b.Date)
                                             .Intersect(data2.Select(b => b.Date))
                                             .OrderBy(d => d)
                                             .ToList();

                    if (commonDates.Count < 50)
                        return new OptimizationResult { Report = "Not enough overlapping data." };

                    var aligned1 = commonDates.Select(d => data1.First(b => b.Date == d)).ToList();
                    var aligned2 = commonDates.Select(d => data2.First(b => b.Date == d)).ToList();

                    // Call the optimizer
                    return optimizer.OptimizePairsTrading(aligned1, aligned2, _selectedAssets[0], _selectedAssets[1], _initialCash);
                }
                else if (_strategy == "Moving Average")
                {
                    var data = LoadSmartData(_selectedAssets[0], years);
                    if (data == null) return new OptimizationResult { Report = "No Data" };

                    optimizer.SetAssetTicker(_selectedAssets[0]);
                    return optimizer.OptimizeMACrossover(data, _initialCash);
                }

                return new OptimizationResult { Report = "Unknown Strategy" };
            }
            catch (Exception ex)
            {
                return new OptimizationResult
                {
                    BestScore = -999,
                    Report = "Crash: " + ex.Message,
                    BestParameters = new Dictionary<string, int>(),
                    AllRuns = new List<OptimizationRun>()
                };
            }
        }

        // --- MONTE CARLO METHOD ---
        public MonteCarloResult RunMonteCarloValidation(int sims = 1000)
        {
            try
            {
                int years = int.Parse(_period.Replace("Y", ""));
                var val = new MonteCarloValidator();

                if (_strategy == "Pairs Trading")
                {
                    if (_selectedAssets.Count != 2) return new MonteCarloResult { ErrorMessage = "Need 2 assets." };

                    var data1 = LoadSmartData(_selectedAssets[0], years);
                    var data2 = LoadSmartData(_selectedAssets[1], years);

                    if (data1 == null || data2 == null) return new MonteCarloResult { ErrorMessage = "Data Error." };

                    var commonDates = data1.Select(p => p.Date).Intersect(data2.Select(p => p.Date)).OrderBy(d => d).ToList();
                    var aligned1 = commonDates.Select(d => data1.First(p => p.Date == d)).ToList();
                    var aligned2 = commonDates.Select(d => data2.First(p => p.Date == d)).ToList();

                    return val.ValidatePairsTrading(aligned1, aligned2, _selectedAssets[0], _selectedAssets[1], 2.0m, 20, _initialCash, sims);
                }
                else if (_strategy == "Moving Average")
                {
                    var data = LoadSmartData(_selectedAssets[0], years);
                    if (data == null) return new MonteCarloResult { ErrorMessage = "No Data." };

                    val.SetAssetTicker(_selectedAssets[0]);
                    var strat = new MACrossover(10, 20, new Portfolio(_initialCash)); // Dummy strat for params

                    return val.Validate(strat, data, sims);
                }
                return new MonteCarloResult { ErrorMessage = "Unknown Strat." };
            }
            catch (Exception ex)
            {
                return new MonteCarloResult { ErrorMessage = ex.Message };
            }
        }

        // --- DATA LOADING ---
        private List<PriceBar> LoadSmartData(string assetName, int years)
        {
            DateTime end = DateTime.Now;
            DateTime start = end.AddYears(-years);
            var data = LoadFromExcel("Stocks.xlsx", assetName, start, end);
            if (data == null) data = LoadFromExcel("Indices.xlsx", assetName, start, end);
            if (data == null) data = LoadFromExcel("Commo.xlsx", assetName, start, end);
            return data?.Where(p => p.Close > 0).OrderBy(p => p.Date).ToList();
        }

        private List<PriceBar> LoadFromExcel(string fileName, string assetName, DateTime start, DateTime end)
        {
            try
            {
                string path = GetDbPath(fileName);
                if (path == null) return null;
                string connStr = $"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={path};Extended Properties=\"Excel 12.0 Xml;HDR=YES;IMEX=1\"";

                using (var conn = new OleDbConnection(connStr))
                {
                    conn.Open();
                    var schema = conn.GetOleDbSchemaTable(OleDbSchemaGuid.Tables, null);
                    string sheet = null;
                    foreach (DataRow r in schema.Rows)
                    {
                        string name = r["TABLE_NAME"].ToString();
                        if (name.Contains("Data") || name.Contains("Price")) { sheet = name; break; }
                    }
                    if (sheet == null)
                    {
                        foreach (DataRow r in schema.Rows)
                        {
                            string name = r["TABLE_NAME"].ToString();
                            if (!name.Contains("Filter") && !name.Contains("Region") && !name.Contains("Sector")) { sheet = name; break; }
                        }
                    }
                    if (sheet == null) return null;

                    using (var cmd = new OleDbCommand($"SELECT * FROM [{sheet}]", conn))
                    using (var r = cmd.ExecuteReader())
                    {
                        int colIndex = -1;
                        for (int i = 0; i < r.FieldCount; i++) if (IsMatch(r.GetName(i), assetName)) { colIndex = i; break; }
                        if (colIndex == -1) return null;

                        var bars = new List<PriceBar>();
                        while (r.Read())
                        {
                            if (r.IsDBNull(0) || r.IsDBNull(colIndex)) continue;
                            if (DateTime.TryParse(r[0].ToString(), out DateTime date) && date >= start && date <= end)
                            {
                                string priceRaw = r[colIndex].ToString().Replace(",", ".");
                                if (decimal.TryParse(priceRaw, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal price))
                                    bars.Add(new PriceBar(date, price));
                            }
                        }
                        return bars;
                    }
                }
            }
            catch { return null; }
        }

        // --- HELPERS ---
        private bool IsMatch(string header, string target)
        {
            string h = header.Trim().ToLower();
            string t = target.Trim().ToLower();
            return h == t || h.Contains(t) || t.Contains(h);
        }

        private string GetDbPath(string name)
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string p = Path.Combine(baseDir, "DataBase", name);
            if (File.Exists(p)) return p;
            try { p = Path.Combine(Directory.GetParent(baseDir).Parent.Parent.FullName, "DataBase", name); if (File.Exists(p)) return p; } catch { }
            return null;
        }

        private BacktestResult Fail(string msg) => new BacktestResult { Success = false, ErrorMessage = msg };

        private BacktestResult BuildResult(dynamic engine)
        {
            if (engine.EquityCurve == null || engine.EquityCurve.Count == 0) return Fail("No equity curve.");
            var perf = new Performance(engine.EquityCurve);
            var risk = new Risk(engine.EquityCurve);

            int trades = 0;
            try { trades = engine.TotalTrades; } catch { }

            return new BacktestResult
            {
                Success = true,
                EquityCurve = engine.EquityCurve,
                TotalReturn = perf.TotalReturn(),
                AnnualizedReturn = perf.AnnualizedReturn(),
                SharpeRatio = perf.SharpeRatio(),
                SortinoRatio = perf.SortinoRatio(),
                MaxDrawdown = risk.MaxDrawdown(),
                ValueAtRisk = risk.ValueAtRisk(0.05),
                Report = engine.GetReport(),
                LastDate = _lastDate,
                TotalTrades = trades
            };
        }
    }

    // ==================
    // SUPPORT CLASSES 
    // ===================

    public class BacktestResult
    {
        public bool Success { get; set; }
        public string ErrorMessage { get; set; }
        public List<decimal> EquityCurve { get; set; }
        public decimal TotalReturn { get; set; }
        public double AnnualizedReturn { get; set; }
        public double SharpeRatio { get; set; }
        public double SortinoRatio { get; set; }
        public decimal MaxDrawdown { get; set; }
        public double ValueAtRisk { get; set; }
        public double ConditionalValueAtRisk { get; set; }
        public string Report { get; set; }
        public DateTime LastDate { get; set; }
        public int TotalTrades { get; set; }
        public double WinRate { get; set; }
        public double ProfitFactor { get; set; }
    }

    public class OptimizationResult
    {
        public Dictionary<string, int> BestParameters { get; set; }
        public double BestScore { get; set; }
        public string Report { get; set; }
        public List<OptimizationRun> AllRuns { get; set; }
    }

    public class OptimizationRun
    {
        public Dictionary<string, int> Parameters { get; set; }
        public double Score { get; set; }
        public decimal TotalReturn { get; set; }
        public decimal MaxDrawdown { get; set; }
    }

    public class MonteCarloResult
    {
        public int NumberOfSimulations { get; set; }
        public double MeanSharpeRatio { get; set; }
        public double StdDevSharpeRatio { get; set; }
        public double MinSharpeRatio { get; set; }
        public double MaxSharpeRatio { get; set; }
        public double Percentile5SharpeRatio { get; set; }
        public string ErrorMessage { get; set; }
        public List<double> SimulationSharpeRatios { get; set; }
    }
}