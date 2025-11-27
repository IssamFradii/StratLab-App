using System;
using System.Collections.Generic;
using System.Linq;

namespace StratlabX.Analytics
{
    public class Performance : Metrics
    {
        public Performance(List<decimal> equityCurve) : base(equityCurve) { }

        // Calculates the total return of the strategy
        public decimal TotalReturn()
        {
            if (EquityCurve.Count == 0) return 0;
            return (EquityCurve[EquityCurve.Count - 1] - EquityCurve[0]) / EquityCurve[0];
        }

        // Calculates the annualized return
        public double AnnualizedReturn()
        {
            if (EquityCurve.Count < 2) return 0;
            double totalReturn = (double)TotalReturn();
            double years = (double)EquityCurve.Count / 252.0; // 252 trading days per year
            return Math.Pow(1.0 + totalReturn, 1.0 / years) - 1.0;
        }

        // Calculates the Sharpe Ratio
        public double SharpeRatio(double riskFreeRate = 0.0)
        {
            if (Returns.Count == 0) return 0;
            double annualizedReturn = AnnualizedReturn();

            // Annualized volatility
            double annualizedVolatility = CalculateVolatility() * Math.Sqrt(252);

            return annualizedVolatility == 0 ? 0 : (annualizedReturn - riskFreeRate) / annualizedVolatility;
        }

        // Calculates the Sortino Ratio
        public double SortinoRatio(double riskFreeRate = 0.0)
        {
            if (Returns.Count == 0) return 0;
            double annualizedReturn = AnnualizedReturn();

            // Calculate downside volatility
            var downsideReturns = Returns.Where(r => r < riskFreeRate / 252.0).ToList();

            if (downsideReturns.Count == 0) return double.MaxValue; 

            // Calculate the average of the downside returns 
            double meanDownside = downsideReturns.Average();

            // Calculate the Annualized Downside Deviation
            double downsideDeviation = Math.Sqrt(downsideReturns.Average(x => Math.Pow(x - meanDownside, 2))) * Math.Sqrt(252);

            return downsideDeviation == 0 ? 0 : (annualizedReturn - riskFreeRate) / downsideDeviation;
        }
    }
}