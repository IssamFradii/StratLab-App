using StratlabX.Analytics;
using StratlabX.Models;
using StratlabX.Strategies;
using System;
using System.Collections.Generic;
using System.Linq;

namespace StratlabX.Core
{
    public class Optimizer
    {
        private string _assetTicker = "ASSET";

        public void SetAssetTicker(string ticker)
        {
            _assetTicker = ticker;
        }

        // Optimizes the MACrossover strategy
        public OptimizationResult OptimizeMACrossover(List<PriceBar> data, decimal initialCash)
        {
            // Initialization of the overall result
            OptimizationResult bestResult = new OptimizationResult
            {
                BestScore = double.MinValue,
                BestParameters = new Dictionary<string, int>(),
                Report = "",
                AllRuns = new List<OptimizationRun>()
            };

            // Define parameter ranges to test
            int[] shortPeriods = { 5, 10, 15, 20, 25, 30 };
            int[] longPeriods = { 20, 30, 40, 50, 60, 80, 100, 150, 200 };

            int totalTests = 0;
            int validTests = 0;
            string progressReport = "=== OPTIMIZATION IN PROGRESS (Grid Search) ===\n\n";

            // Loop over all combinations
            foreach (int shortPeriod in shortPeriods)
            {
                foreach (int longPeriod in longPeriods)
                {
                    if (shortPeriod >= longPeriod) continue; 

                    totalTests++;

                    // Create the object to store the results of this run
                    var currentRun = new OptimizationRun
                    {
                        Parameters = new Dictionary<string, int>
                        {
                            { "Short", shortPeriod },
                            { "Long", longPeriod }
                        }
                    };

                    try
                    {
                        // 1. Create a new instance for each test
                        var portfolio = new Portfolio(initialCash);
                        var strategy = new MACrossover(shortPeriod, longPeriod, portfolio);
                        strategy.SetAssetTicker(_assetTicker);

                        var backtest = new Backtest(strategy, portfolio, data, _assetTicker);

                        // 2. Run the backtest
                        backtest.Run();

                        // 3. Calculate metrics
                        var performance = new Performance(backtest.EquityCurve);
                        var risk = new Risk(backtest.EquityCurve);

                        double sharpeRatio = performance.SharpeRatio();
                        decimal totalReturn = performance.TotalReturn();
                        decimal maxDrawdown = risk.MaxDrawdown();

                        // 4. Store data in the run object
                        currentRun.Score = sharpeRatio;
                        currentRun.TotalReturn = totalReturn;
                        currentRun.MaxDrawdown = maxDrawdown;

                        // Add to the global list
                        bestResult.AllRuns.Add(currentRun);

                        // Console or debug logging
                        System.Diagnostics.Debug.WriteLine($"Test {totalTests}: {shortPeriod}/{longPeriod} => Sharpe: {sharpeRatio:F2}");

                        validTests++;

                        // 5. Check if it's the best score
                        if (sharpeRatio > bestResult.BestScore)
                        {
                            bestResult.BestScore = sharpeRatio;
                            bestResult.BestParameters = new Dictionary<string, int>
                            {
                                { "ShortPeriod", shortPeriod },
                                { "LongPeriod", longPeriod }
                            };

                            // Keep the detailed report only for the best run
                            bestResult.Report = backtest.GetReport();

                            progressReport += string.Format("★ NEW TOP: Short={0}, Long={1} -> Sharpe: {2:F4}\n", shortPeriod, longPeriod, sharpeRatio);
                        }
                    }
                    catch (Exception ex)
                    {
                        // In case of error, still add the run with a null score to see it in the grid
                        currentRun.Score = -999;
                        bestResult.AllRuns.Add(currentRun);

                        progressReport += string.Format("ERROR Test {0}: {1}\n", totalTests, ex.Message);
                    }
                }
            }

            // Preparation of the final report
            string summary = "\n=== FINAL RESULTS ===\n";
            summary += $"Total Tests: {totalTests} | Valid: {validTests}\n";

            if (bestResult.BestParameters.Count > 0)
            {
                summary += $"Best Sharpe: {bestResult.BestScore:F4}\n";
                summary += "Parameters: ";
                foreach (var p in bestResult.BestParameters) summary += $"{p.Key}={p.Value} ";
                summary += "\n\n=== DETAILS OF THE BEST RUN ===\n" + bestResult.Report;
            }
            else
            {
                summary += "No profitable combination found.\n";
            }

            bestResult.Report = progressReport + summary;

            return bestResult;
        }

        // Optimizes the PairsTrading strategy
        public OptimizationResult OptimizePairsTrading(
            List<PriceBar> data1, List<PriceBar> data2,
            string asset1, string asset2, decimal cash)
        {
            var result = new OptimizationResult
            {
                BestScore = double.MinValue,
                BestParameters = new Dictionary<string, int>(),
                Report = "",
                AllRuns = new List<OptimizationRun>()
            };

            // Grid Search Ranges
            int[] lookbacks = { 10, 20, 30, 40 };
            decimal[] entryZs = { 1.5m, 2.0m, 2.5m, 3.0m };
            decimal[] exitZs = { 0.0m, 0.5m };

            foreach (var lookback in lookbacks)
            {
                foreach (var entryZ in entryZs)
                {
                    foreach (var exitZ in exitZs)
                    {
                        if (exitZ >= entryZ) continue; 

                        try
                        {
                            var pf = new Portfolio(cash);
  
                            var strat = new PairsTrading(asset1, asset2, entryZ, exitZ, lookback, pf);

                            var bt = new PairsBacktest(strat, pf, data1, data2, asset1, asset2);
                            bt.Run();

                            var perf = new Performance(bt.EquityCurve);
                            double score = perf.SharpeRatio();

                            // Handle NaN scores 
                            if (double.IsNaN(score)) score = -1.0;

                            var run = new OptimizationRun
                            {
                                Parameters = new Dictionary<string, int> {
                                    { "Lookback", lookback },
                                    { "EntryZ", (int)(entryZ * 100) },
                                    { "ExitZ", (int)(exitZ * 100) }
                                },
                                Score = score,
                                TotalReturn = perf.TotalReturn(),
                                MaxDrawdown = new Risk(bt.EquityCurve).MaxDrawdown()
                            };

                            result.AllRuns.Add(run);

                            if (score > result.BestScore)
                            {
                                result.BestScore = score;
                                result.BestParameters = run.Parameters;
                                result.Report = bt.GetReport();
                            }
                        }
                        catch { /* Skip failed combo */ }
                    }
                }
            }
            return result;
        }
    }
}