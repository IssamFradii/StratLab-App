using System;

namespace StratlabX.Models
{
    public class Order
    {
        public string Ticker { get; set; }
        public int Quantity { get; set; } 
        public DateTime Date { get; set; }
        public decimal Price { get; set; }
        public bool IsBuy
        {
            get { return Quantity > 0; }
        }
    }
}