namespace DeliveryHub.Models
{
    public enum ShipmentPriority
    {
        Express,
        Standard,
        Economy
    }
    public class ShipmentRequest
    {
        public string SenderCity { get; set; } = string.Empty;
        public string ReceiverCity { get; set; } = string.Empty;
        public double WeightKg { get; set; }
        public double LengthCm { get; set; }
        public double WidthCm { get; set; }
        public double HeightCm { get; set; }
        public decimal DeclaredValue { get; set; }

        public ShipmentPriority Priority { get; set; } = ShipmentPriority.Standard;
    }
    public class CarrierVariant
    {
        public string CarrierName { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int Days { get; set; }
        public double Reliability { get; set; }
        public double Score { get; set; }
    }
    public class CostResult
    {
        public string CarrierName { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int Days { get; set; }
        public double Reliability { get; set; }
        public double Score { get; set; }
        public List<CarrierVariant> Alternatives { get; set; } = new();
        public string Explanation { get; set; } = string.Empty;
    }
    public class OrderItem
    {
        public string OrderId { get; set; } = string.Empty;
        public string DestinationCity { get; set; } = string.Empty;
        public double WeightKg { get; set; }
        public DateTime ReadyAt { get; set; }
    }
    public class BatchRequest
    {
        public List<OrderItem> Orders { get; set; } = new();
        public int MaxWaitHours { get; set; } = 24;
    }
    public class Batch
    {
        public string BatchId { get; set; } = Guid.NewGuid().ToString();
        public List<string> OrderIds { get; set; } = new();
        public string DestinationCity { get; set; } = string.Empty;
        public decimal SavedAmount { get; set; }
        public string Explanation { get; set; } = string.Empty;
    }
    public class BatchResult
    {
        public List<Batch> Batches { get; set; } = new();
        public decimal TotalSavings { get; set; }
        public string Explanation { get; set; } = string.Empty;
    }
}