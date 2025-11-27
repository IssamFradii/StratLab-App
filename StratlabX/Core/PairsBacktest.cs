using StratlabX.Analytics;
using StratlabX.Models;
using StratlabX.Strategies;
using System.Collections.Generic;

namespace StratlabX.Core
{
    public class PairsBacktest
    {
        // --- Private Fields ---
        private readonly PairsTrading _strategy;
        private readonly Portfolio _portfolio;
        private readonly List<PriceBar> _data1; // Data series for Asset 1
        private readonly List<PriceBar> _data2; // Data series for Asset 2
        private readonly string _asset1Ticker;
        private readonly string _asset2Ticker;

        // --- Public Properties ---
        public List<decimal> EquityCurve { get; private set; }

        public int TotalTrades => _portfolio.OrderHistory.Count;

        // --- Constructor ---
        public PairsBacktest(PairsTrading strategy, Portfolio portfolio, List<PriceBar> data1, List<PriceBar> data2, string asset1Ticker, string asset2Ticker)
        {
            _strategy = strategy;
            _portfolio = portfolio;
            _data1 = data1;
            _data2 = data2;
            _asset1Ticker = asset1Ticker;
            _asset2Ticker = asset2Ticker;
            EquityCurve = new List<decimal>();
        }

        // --- Core Execution Method ---
        public void Run()
        {
            // Ensure we only iterate over the common length of the two data series
            int count = _data1.Count < _data2.Count ? _data1.Count : _data2.Count;

            for (int i = 0; i < count; i++)
            {
                // Pass current price bars for both assets to the strategy
                _strategy.OnData(_data1[i], _data2[i]);

                // Update Portfolio Value based on current prices
                var currentPrices = new Dictionary<string, decimal>
                {
                    { _asset1Ticker, _data1[i].Close },
                    { _asset2Ticker, _data2[i].Close }
                };

                _portfolio.UpdateTotalValue(currentPrices);

                // Record the new portfolio value in the equity curve
                EquityCurve.Add(_portfolio.TotalValue);
            }
        }

        // --- Reporting Method ---
        public string GetReport()
        {
            // Instantiate analysis classes using the final Equity Curve
            var performance = new Performance(EquityCurve);
            var risk = new Risk(EquityCurve);

            return string.Format("--- Performance Report for Strategy: {0} ---\n\n", _strategy.Name) +
                   string.Format("Traded Assets: {0} & {1}\n", _asset1Ticker, _asset2Ticker) +
                   string.Format("Total Trades Executed: {0}\n", _portfolio.OrderHistory.Count) +
                   string.Format("Total Net Return: {0:P2}\n", performance.TotalReturn()) +
                   string.Format("Annualized Return: {0:P2}\n", performance.AnnualizedReturn()) +
                   string.Format("Sharpe Ratio (Risk-Adj. Return): {0:F2}\n", performance.SharpeRatio()) +
                   string.Format("Max Drawdown: {0:P2}\n", risk.MaxDrawdown());
        }
    }
}