using StratlabX.Analytics;
using StratlabX.Models;
using StratlabX.Strategies;
using System;
using System.Collections.Generic;
using System.Linq;

namespace StratlabX.Core
{
    public class MonteCarloValidator
    {
        private readonly Random _random = new Random();
        private string _assetTicker = "ASSET";

        public void SetAssetTicker(string ticker)
        {
            _assetTicker = ticker;
        }

        // --- Moving Average VALIDATION ---
        public MonteCarloResult Validate(Strategy originalStrategy, List<PriceBar> historicalData, int numberOfSimulations)
        {
            var sharpeRatios = new List<double>();

            // 1. Calculate Historical Drift & Volatility
            var stats = CalculateSingleAssetStats(historicalData);

            // Get params from strategy
            int shortPeriod = 10;
            int longPeriod = 20;
            if (originalStrategy is MACrossover ma)
            {
                shortPeriod = ma.ShortPeriod;
                longPeriod = ma.LongPeriod;
            }

            for (int i = 0; i < numberOfSimulations; i++)
            {
                try
                {
                    // 2. Generate Synthetic Data
                    var simulatedData = GenerateGBMPath(historicalData, stats);

                    var portfolio = new Portfolio(originalStrategy.Portfolio.Cash);
                    var simStrategy = new MACrossover(shortPeriod, longPeriod, portfolio);
                    simStrategy.SetAssetTicker(_assetTicker);

                    var backtest = new Backtest(simStrategy, portfolio, simulatedData, _assetTicker);
                    backtest.Run();

                    if (backtest.EquityCurve.Count > 0)
                    {
                        var perf = new Performance(backtest.EquityCurve);
                        double sharpe = perf.SharpeRatio();
                        if (IsValidScore(sharpe)) sharpeRatios.Add(sharpe);
                    }
                }
                catch { }
            }
            return BuildResult(sharpeRatios, numberOfSimulations);
        }

        // --- PAIRS TRADING VALIDATION ---
        public MonteCarloResult ValidatePairsTrading(
            List<PriceBar> data1,
            List<PriceBar> data2,
            string asset1Ticker,
            string asset2Ticker,
            decimal entryZScore,
            int lookbackPeriod,
            decimal initialCash,
            int numberOfSimulations)
        {
            var sharpeRatios = new List<double>();

            // 1. Calculate Statistics & Correlation 
            var pairStats = CalculatePairStatistics(data1, data2);

            for (int i = 0; i < numberOfSimulations; i++)
            {
                try
                {
                    // 2. Generate Two Correlated Price Paths
                    var (simPath1, simPath2) = GenerateCorrelatedGBMPaths(data1, data2, pairStats);

                    var portfolio = new Portfolio(initialCash);

                    // We use an Exit Z-Score of 0 for validation if not specified
                    decimal exitZScore = 0.0m;

                    var strategy = new PairsTrading(asset1Ticker, asset2Ticker, entryZScore, exitZScore, lookbackPeriod, portfolio);
                    var backtest = new PairsBacktest(strategy, portfolio, simPath1, simPath2, asset1Ticker, asset2Ticker);
                    backtest.Run();

                    if (backtest.EquityCurve.Count > 0)
                    {
                        var perf = new Performance(backtest.EquityCurve);
                        double sharpe = perf.SharpeRatio();

                        // Filter out NaNs 
                        if (IsValidScore(sharpe)) sharpeRatios.Add(sharpe);
                    }
                }
                catch { }
            }

            return BuildResult(sharpeRatios, numberOfSimulations);
        }

        // --- HELPERS ---
        private MonteCarloResult BuildResult(List<double> sharpes, int totalSims)
        {
            if (sharpes.Count == 0)
                return new MonteCarloResult { NumberOfSimulations = totalSims, ErrorMessage = "No valid simulations." };

            sharpes.Sort();

            double mean = sharpes.Average();
            double stdDev = Math.Sqrt(sharpes.Sum(val => Math.Pow(val - mean, 2)) / sharpes.Count);

            return new MonteCarloResult
            {
                NumberOfSimulations = totalSims,
                MeanSharpeRatio = mean,
                StdDevSharpeRatio = stdDev,
                MinSharpeRatio = sharpes.First(),
                MaxSharpeRatio = sharpes.Last(),
                Percentile5SharpeRatio = sharpes[(int)(sharpes.Count * 0.05)],
                SimulationSharpeRatios = sharpes
            };
        }

        private bool IsValidScore(double score) => !double.IsNaN(score) && !double.IsInfinity(score);

        // --- MATH ---
        private class AssetStats { public double Drift; public double Volatility; }
        private class PairStats { public double Drift1, Vol1, Drift2, Vol2, Correlation; }

        private AssetStats CalculateSingleAssetStats(List<PriceBar> data)
        {
            var logReturns = GetLogReturns(data);
            double mean = logReturns.Average();
            double variance = logReturns.Select(r => Math.Pow(r - mean, 2)).Average();
            return new AssetStats { Drift = mean * 252, Volatility = Math.Sqrt(variance * 252) };
        }

        private PairStats CalculatePairStatistics(List<PriceBar> d1, List<PriceBar> d2)
        {
            var r1 = GetLogReturns(d1);
            var r2 = GetLogReturns(d2);
            int n = Math.Min(r1.Count, r2.Count);
            double sum1 = 0, sum2 = 0, sum1Sq = 0, sum2Sq = 0, sumProd = 0;

            for (int i = 0; i < n; i++)
            {
                sum1 += r1[i]; sum2 += r2[i];
                sum1Sq += r1[i] * r1[i]; sum2Sq += r2[i] * r2[i];
                sumProd += r1[i] * r2[i];
            }
            double mean1 = sum1 / n; double mean2 = sum2 / n;
            double var1 = (sum1Sq / n) - (mean1 * mean1);
            double var2 = (sum2Sq / n) - (mean2 * mean2);
            double cov = (sumProd / n) - (mean1 * mean2);

            return new PairStats
            {
                Drift1 = mean1 * 252,
                Vol1 = Math.Sqrt(var1 * 252),
                Drift2 = mean2 * 252,
                Vol2 = Math.Sqrt(var2 * 252),
                Correlation = cov / Math.Sqrt(var1 * var2)
            };
        }

        private List<PriceBar> GenerateGBMPath(List<PriceBar> original, AssetStats stats)
        {
            var path = new List<PriceBar>();
            decimal currentPrice = original[0].Close;
            double dt = 1.0 / 252.0;

            foreach (var bar in original)
            {
                double u1 = _random.NextDouble(); double u2 = _random.NextDouble();
                double z = Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
                double exp = (stats.Drift - 0.5 * Math.Pow(stats.Volatility, 2)) * dt + stats.Volatility * z * Math.Sqrt(dt);
                currentPrice = currentPrice * (decimal)Math.Exp(exp);
                path.Add(new PriceBar(bar.Date, currentPrice));
            }
            return path;
        }

        private (List<PriceBar>, List<PriceBar>) GenerateCorrelatedGBMPaths(List<PriceBar> d1, List<PriceBar> d2, PairStats s)
        {
            var p1 = new List<PriceBar>(); var p2 = new List<PriceBar>();
            decimal price1 = d1[0].Close; decimal price2 = d2[0].Close;
            double dt = 1.0 / 252.0;
            int count = Math.Min(d1.Count, d2.Count);

            for (int i = 0; i < count; i++)
            {
                double u1 = _random.NextDouble(); double u2 = _random.NextDouble();
                double z1 = Math.Sqrt(-2 * Math.Log(u1)) * Math.Cos(2 * Math.PI * u2);
                double u3 = _random.NextDouble(); double u4 = _random.NextDouble();
                double z2_indep = Math.Sqrt(-2 * Math.Log(u3)) * Math.Cos(2 * Math.PI * u4);

                // Cholesky decomposition for correlation
                double z2 = s.Correlation * z1 + Math.Sqrt(1 - s.Correlation * s.Correlation) * z2_indep;

                price1 *= (decimal)Math.Exp((s.Drift1 - 0.5 * s.Vol1 * s.Vol1) * dt + s.Vol1 * z1 * Math.Sqrt(dt));
                price2 *= (decimal)Math.Exp((s.Drift2 - 0.5 * s.Vol2 * s.Vol2) * dt + s.Vol2 * z2 * Math.Sqrt(dt));

                p1.Add(new PriceBar(d1[i].Date, price1));
                p2.Add(new PriceBar(d2[i].Date, price2));
            }
            return (p1, p2);
        }

        private List<double> GetLogReturns(List<PriceBar> data)
        {
            var list = new List<double>();
            for (int i = 1; i < data.Count; i++) list.Add(Math.Log((double)(data[i].Close / data[i - 1].Close)));
            return list;
        }
    }
}