using DeliveryHub.Models;

namespace DeliveryHub.Services
{
    public class CarrierProfile
    {
        public string Name { get; init; } = string.Empty;

        public double MinWeightKg { get; init; } = 0;
        public double MaxWeightKg { get; init; } = double.MaxValue;
        public double MaxLengthCm { get; init; } = double.MaxValue;
        public double MaxWidthCm { get; init; } = double.MaxValue;
        public double MaxHeightCm { get; init; } = double.MaxValue;
        public double MaxSumDimensionsCm { get; init; } = double.MaxValue;
        public decimal MaxDeclaredValue { get; init; } = decimal.MaxValue;
        public decimal MinDeclaredValue { get; init; } = 0;

        public HashSet<ShipmentPriority> SupportedPriorities { get; init; } = new()
        {
            ShipmentPriority.Express,
            ShipmentPriority.Standard,
            ShipmentPriority.Economy
        };

        public HashSet<string> SupportedCities { get; init; } = new(StringComparer.OrdinalIgnoreCase);

        public decimal BasePrice { get; init; }
        public decimal PerKg { get; init; }
        public decimal PerKm { get; init; }
        public decimal InsuranceRate { get; init; }
        public int BaseDays { get; init; }
        public double Reliability { get; init; }

        public decimal ExpressMultiplier { get; init; } = 1.5m;
        public decimal EconomyMultiplier { get; init; } = 0.8m;
        public int ExpressDaysDelta { get; init; } = -1;
        public int EconomyDaysDelta { get; init; } = 2;

        public double OverweightToleranceKg { get; init; } = 0;
    }
}