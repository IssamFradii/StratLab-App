using StratlabX.Models;
using System;
using System.Collections.Generic;

namespace StratlabX.Core
{
    public class Portfolio
    {
        private decimal _cash;
        private readonly Dictionary<string, int> _positions;

        public List<Order> OrderHistory { get; private set; }

        public decimal Cash
        {
            get { return _cash; }
        }

        public decimal TotalValue { get; private set; }

        public Portfolio(decimal initialCash)
        {
            _cash = initialCash;
            _positions = new Dictionary<string, int>();
            OrderHistory = new List<Order>();
            TotalValue = initialCash;
        }

        public bool HasPosition(string ticker)
        {
            // Check if the portfolio holds a positive quantity of the asset
            return _positions.ContainsKey(ticker) && _positions[ticker] > 0;
        }

        public int GetPosition(string ticker)
        {
            // Retrieve the current quantity held for a ticker
            if (_positions.ContainsKey(ticker))
                return _positions[ticker];
            return 0;
        }

        public void ExecuteOrder(Order order, decimal currentPrice)
        {
            decimal orderValue = Math.Abs(order.Quantity) * currentPrice;

            if (order.IsBuy)
            {
                // Buy order
                if (_cash >= orderValue)
                {
                    _cash -= orderValue;

                    if (_positions.ContainsKey(order.Ticker))
                        _positions[order.Ticker] += order.Quantity;
                    else
                        _positions[order.Ticker] = order.Quantity;

                    OrderHistory.Add(order);
                }
            }
            else // Sell order
            {
                int currentPosition = GetPosition(order.Ticker);
                int quantityToSell = Math.Abs(order.Quantity);

                // Ensure there is enough quantity to sell (no short selling)
                if (currentPosition >= quantityToSell)
                {
                    _cash += orderValue;
                    _positions[order.Ticker] -= quantityToSell;

                    OrderHistory.Add(order);
                }
            }
        }

        public void UpdateTotalValue(Dictionary<string, decimal> currentPrices)
        {
            decimal positionsValue = 0;

            // Calculate the market value of all holdings
            foreach (var position in _positions)
            {
                if (currentPrices.ContainsKey(position.Key))
                {
                    positionsValue += position.Value * currentPrices[position.Key];
                }
            }

            // Total Value = Cash + Market Value of Positions
            TotalValue = _cash + positionsValue;
        }
    }
}