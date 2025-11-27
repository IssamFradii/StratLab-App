using System;

namespace StratlabX.Models
{
    public struct PriceBar
    {
        public DateTime Date { get; set; }
        public decimal Close { get; set; }

        public PriceBar(DateTime date, decimal close) : this()
        {
            Date = date;
            Close = close;
        }
    }
}