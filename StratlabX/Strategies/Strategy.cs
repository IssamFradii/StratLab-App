using StratlabX.Core;
using StratlabX.Models;

namespace StratlabX.Strategies
{
    public abstract class Strategy
    {
        public string Name { get; set; }
        public Portfolio Portfolio { get; set; }

        public Strategy(string name, Portfolio portfolio)
        {
            Name = name;
            Portfolio = portfolio;
        }

        // For Moving Average (1 asset)
        public virtual void OnData(PriceBar data)
        {
            // Pass
        }

        // For Pairs Trading (2 assets)
        public virtual void OnData(PriceBar data1, PriceBar data2)
        {
            // Pass
        }

        // Place Order
        protected void PlaceOrder(Order order)
        {
            Portfolio.ExecuteOrder(order, order.Price);
        }
    }
}