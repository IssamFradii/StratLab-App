using System;
using System.Collections.Generic;
using System.Linq;

namespace StratlabX.Analytics
{
    public class Risk : Metrics
    {
        public Risk(List<decimal> equityCurve) : base(equityCurve) { }

        // Calculates the Max Drawdown
        public decimal MaxDrawdown()
        {
            if (EquityCurve.Count == 0) return 0;
            decimal maxPeak = EquityCurve[0];
            decimal maxDrawdown = 0;

            foreach (var value in EquityCurve)
            {
                if (value > maxPeak) maxPeak = value;
                // Calculate current drawdown relative to the maximum peak 
                decimal drawdown = (maxPeak - value) / maxPeak;
                if (drawdown > maxDrawdown) maxDrawdown = drawdown;
            }
            return maxDrawdown;
        }

        // Calculates the VaR
        public double ValueAtRisk(double confidenceLevel = 0.05)
        {
            if (Returns.Count == 0) return 0;
            // VaR is the lowest quantile of returns
            var sortedReturns = Returns.OrderBy(x => x).ToList();
            int index = (int)Math.Ceiling(sortedReturns.Count * confidenceLevel) - 1;
            return sortedReturns[index];
        }

        // Calculates the CVaR
        public double ConditionalValueAtRisk(double confidenceLevel = 0.05)
        {
            if (Returns.Count == 0) return 0;
            double var = ValueAtRisk(confidenceLevel);
            // CVaR is the average of returns worse than the VaR
            return Returns.Where(x => x <= var).Average();
        }
    }
}