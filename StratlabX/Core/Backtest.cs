using StratlabX.Analytics;
using StratlabX.Models;
using StratlabX.Strategies;
using System.Collections.Generic;

namespace StratlabX.Core
{
    public class Backtest
    {
        private readonly Strategy _strategy;
        private readonly Portfolio _portfolio;
        private readonly List<PriceBar> _data;
        private readonly string _assetTicker;

        public List<decimal> EquityCurve { get; private set; }

        public Backtest(Strategy strategy, Portfolio portfolio, List<PriceBar> data, string assetTicker = "ASSET")
        {
            _strategy = strategy;
            _portfolio = portfolio;
            _data = data;
            _assetTicker = assetTicker;
            EquityCurve = new List<decimal>();
        }

        public void Run()
        {
            foreach (var bar in _data)
            {
                // Pass the price bar to the strategy
                _strategy.OnData(bar);

                // Update total portfolio value with current price
                _portfolio.UpdateTotalValue(new Dictionary<string, decimal> { { _assetTicker, bar.Close } });

                // Record total value in the equity curve
                EquityCurve.Add(_portfolio.TotalValue);
            }
        }

        public string GetReport()
        {
            // Instantiate our new analysis classes
            var performance = new Performance(EquityCurve);
            var risk = new Risk(EquityCurve);

            // Generate the report using methods from each class
            return string.Format("--- Performance Report for {0} ---\n\n", _strategy.Name) +
                   string.Format("Number of trades: {0}\n", _portfolio.OrderHistory.Count) +
                   string.Format("Total Return: {0:P2}\n", performance.TotalReturn()) +
                   string.Format("Annualized Return: {0:P2}\n", performance.AnnualizedReturn()) +
                   string.Format("Sharpe Ratio: {0:F2}\n", performance.SharpeRatio()) +
                   string.Format("Sortino Ratio: {0:F2}\n\n", performance.SortinoRatio()) +
                   "--- Risk Metrics ---\n" +
                   string.Format("Max Drawdown: {0:P2}\n", risk.MaxDrawdown()) +
                   string.Format("Value at Risk (95%): {0:P2}\n", risk.ValueAtRisk(0.05)) +
                   string.Format("Conditional VaR (95%): {0:P2}\n", risk.ConditionalValueAtRisk(0.05));
        }
    }
}