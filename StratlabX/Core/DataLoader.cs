using StratlabX.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace StratlabX.Core
{
    public static class DataLoader
    {
        public static List<PriceBar> LoadData(string filePath)
        {
            var priceBars = new List<PriceBar>();
            try
            {
                var lines = File.ReadAllLines(filePath);
                bool isHeader = true;
                foreach (var line in lines)
                {
                    if (isHeader)
                    {
                        isHeader = false;
                        continue;
                    }
                    var parts = line.Split(',');
                    if (parts.Length >= 2)
                    {
                        // Assuming format
                        DateTime date = DateTime.Parse(parts[0]);
                        decimal close = decimal.Parse(parts[1]);
                        priceBars.Add(new PriceBar(date, close));
                    }
                }
            }
            catch (Exception ex)
            {
                // Handle file reading errors
                Console.WriteLine(string.Format("Error loading file {0}: {1}", filePath, ex.Message));
            }
            // Ensure data is sorted chronologically
            return priceBars.OrderBy(p => p.Date).ToList();
        }
    }
}