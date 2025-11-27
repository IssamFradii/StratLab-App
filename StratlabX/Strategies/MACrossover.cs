using StratlabX.Core;
using StratlabX.Models;
using System.Collections.Generic;
using System.Linq;

namespace StratlabX.Strategies
{
    public class MACrossover : Strategy
    {
        // Public properties so Optimizer can read them
        public int ShortPeriod { get; private set; }
        public int LongPeriod { get; private set; }

        private readonly Queue<decimal> _shortPrices;
        private readonly Queue<decimal> _longPrices;

        // Variables for crossover detection
        private decimal _previousShortMA = 0;
        private decimal _previousLongMA = 0;
        private bool _isFirstCalculation = true;

        // Variable to track position
        private bool _hasPosition = false;

        private string _assetTicker = "ASSET";

        public MACrossover(int shortPeriod, int longPeriod, Portfolio portfolio)
            : base("MA Crossover", portfolio)
        {
            ShortPeriod = shortPeriod;
            LongPeriod = longPeriod;
            _shortPrices = new Queue<decimal>();
            _longPrices = new Queue<decimal>();
        }

        public void SetAssetTicker(string ticker)
        {
            _assetTicker = ticker;
        }

        public override void OnData(PriceBar data)
        {
            // Queue management
            _shortPrices.Enqueue(data.Close);
            _longPrices.Enqueue(data.Close);

            // Use the public properties instead of private fields
            if (_shortPrices.Count > ShortPeriod) _shortPrices.Dequeue();
            if (_longPrices.Count > LongPeriod) _longPrices.Dequeue();

            if (_shortPrices.Count < ShortPeriod || _longPrices.Count < LongPeriod)
                return;

            decimal shortMA = _shortPrices.Average();
            decimal longMA = _longPrices.Average();

            if (_isFirstCalculation)
            {
                _previousShortMA = shortMA;
                _previousLongMA = longMA;
                _isFirstCalculation = false;
                return;
            }

            // --- CROSSOVER LOGIC ---

            // BUY: Short crosses ABOVE Long
            bool bullishCrossover = _previousShortMA <= _previousLongMA && shortMA > longMA;

            // SELL: Short crosses BELOW Long
            bool bearishCrossover = _previousShortMA >= _previousLongMA && shortMA < longMA;

            if (bullishCrossover && !_hasPosition)
            {
                decimal cashAvailable = Portfolio.Cash;
                int quantity = (int)(cashAvailable / data.Close * 0.95m);

                if (quantity > 0)
                {
                    PlaceOrder(new Order
                    {
                        Ticker = _assetTicker,
                        Quantity = quantity,
                        Date = data.Date,
                        Price = data.Close
                    });
                    _hasPosition = true;
                }
            }
            else if (bearishCrossover && _hasPosition)
            {
                if (Portfolio.HasPosition(_assetTicker))
                {
                    int positionSize = Portfolio.GetPosition(_assetTicker);

                    PlaceOrder(new Order
                    {
                        Ticker = _assetTicker,
                        Quantity = -positionSize,
                        Date = data.Date,
                        Price = data.Close
                    });
                    _hasPosition = false;
                }
            }

            _previousShortMA = shortMA;
            _previousLongMA = longMA;
        }
    }
}