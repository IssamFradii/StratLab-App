using StratlabX.Core;
using StratlabX.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace StratlabX.Strategies
{
    public class PairsTrading : Strategy
    {
        private readonly string _ticker1;
        private readonly string _ticker2;

        // Settings
        private readonly decimal _entryThreshold;
        private readonly decimal _exitThreshold; 
        private readonly int _lookbackPeriod;

        // State
        private readonly List<decimal> _spreadHistory;
        private decimal _beta;
        private bool _inPosition = false;

        // Constructor 
        public PairsTrading(string ticker1, string ticker2, decimal entryThreshold, decimal exitThreshold, int lookbackPeriod, Portfolio portfolio)
            : base("Pairs Trading", portfolio)
        {
            _ticker1 = ticker1;
            _ticker2 = ticker2;
            _entryThreshold = entryThreshold;
            _exitThreshold = exitThreshold; 
            _lookbackPeriod = lookbackPeriod;
            _spreadHistory = new List<decimal>();
            _beta = 0m;
        }

        public override void OnData(PriceBar data1, PriceBar data2)
        {
            // 1. Calculate Beta
            if (_spreadHistory.Count == 0)
            {
                _beta = data1.Close / data2.Close;
            }

            // 2. Calculate Spread
            decimal spread = data1.Close - _beta * data2.Close;
            _spreadHistory.Add(spread);

            // Maintain Rolling Window
            if (_spreadHistory.Count > _lookbackPeriod)
            {
                _spreadHistory.RemoveAt(0);
            }

            // Warmup Period
            if (_spreadHistory.Count < _lookbackPeriod)
                return;

            // 3. Calculate Z-Score
            decimal meanSpread = _spreadHistory.Average();

            // Calculate StdDev
            double sumSqDiff = _spreadHistory.Sum(val => Math.Pow((double)(val - meanSpread), 2));
            decimal stdDevSpread = (decimal)Math.Sqrt(sumSqDiff / _spreadHistory.Count);

            decimal zScore = (stdDevSpread == 0) ? 0 : (spread - meanSpread) / stdDevSpread;

            // --- TRADING LOGIC ---

            // ENTRY: Short the Spread 
            if (zScore > _entryThreshold && !_inPosition)
            {
                ExecuteTrade(data1, data2, -1); // -1 direction means Short Asset 1
            }
            // ENTRY: Long the Spread 
            else if (zScore < -_entryThreshold && !_inPosition)
            {
                ExecuteTrade(data1, data2, 1); // 1 direction means Long Asset 1
            }
            // EXIT: Mean Reversion 
            else if (Math.Abs(zScore) < _exitThreshold && _inPosition)
            {
                CloseAllPositions(data1, data2);
            }
        }

        private void ExecuteTrade(PriceBar data1, PriceBar data2, int direction)
        {
            decimal cashAllocation = Portfolio.Cash / 2m; // 50% cash to each leg

            // 95% of allocation to leave room for slippage
            int qty1 = (int)(cashAllocation / data1.Close * 0.95m);
            int qty2 = (int)(cashAllocation / data2.Close * 0.95m);

            if (qty1 <= 0 || qty2 <= 0) return;

            // Direction 1: Buy Asset 1, Sell Asset 2
            // Direction -1: Sell Asset 1, Buy Asset 2

            PlaceOrder(new Order
            {
                Ticker = _ticker1,
                Quantity = qty1 * direction,
                Date = data1.Date,
                Price = data1.Close
            });

            PlaceOrder(new Order
            {
                Ticker = _ticker2,
                Quantity = qty2 * -direction,
                Date = data2.Date,
                Price = data2.Close
            });

            _inPosition = true;
        }

        private void CloseAllPositions(PriceBar data1, PriceBar data2)
        {
            if (Portfolio.HasPosition(_ticker1))
            {
                int pos1 = Portfolio.GetPosition(_ticker1);
                PlaceOrder(new Order { Ticker = _ticker1, Quantity = -pos1, Date = data1.Date, Price = data1.Close });
            }

            if (Portfolio.HasPosition(_ticker2))
            {
                int pos2 = Portfolio.GetPosition(_ticker2);
                PlaceOrder(new Order { Ticker = _ticker2, Quantity = -pos2, Date = data2.Date, Price = data2.Close });
            }

            _inPosition = false;
        }
    }
}