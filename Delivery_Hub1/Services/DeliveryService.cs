using DeliveryHub.Models;
using System;
using System.Collections.Generic;
using System.Linq;
namespace DeliveryHub.Services
{
    public interface IDeliveryService
    {
        CostResult CalculateCost(ShipmentRequest request);
        BatchResult OptimizeBatch(BatchRequest request);
    }
    public class DeliveryService : IDeliveryService
    {
        private static readonly Dictionary<string, int> CityDistanceKm = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Москва"] = 0,
            ["Казань"] = 820,
            ["Санкт-Петербург"] = 700,
            ["Новосибирск"] = 3300,
            ["Екатеринбург"] = 1800,
            ["Краснодар"] = 1350,
            ["Владивосток"] = 9000
        };
        private const int DefaultDistanceKm = 1000;
        private static readonly List<CarrierProfile> Carriers = new()
        {
            new CarrierProfile
            {
                Name = "СДЭК",
                MinWeightKg = 0.1, MaxWeightKg = 50,
                MaxLengthCm = 200, MaxWidthCm = 120, MaxHeightCm = 120,
                MaxSumDimensionsCm = 350,
                MaxDeclaredValue = 500_000m,
                SupportedPriorities = new() { ShipmentPriority.Express, ShipmentPriority.Standard, ShipmentPriority.Economy },
                BasePrice = 450m, PerKg = 50m, PerKm = 0.02m, InsuranceRate = 0.005m,
                BaseDays = 3, Reliability = 0.92,
                ExpressMultiplier = 1.5m, EconomyMultiplier = 0.8m,
                ExpressDaysDelta = -1, EconomyDaysDelta = 2,
                OverweightToleranceKg = 5
            },
            new CarrierProfile
            {
                Name = "Boxberry",
                MinWeightKg = 0.1, MaxWeightKg = 30,
                MaxLengthCm = 150, MaxWidthCm = 100, MaxHeightCm = 100,
                MaxSumDimensionsCm = 250,
                MaxDeclaredValue = 100_000m,
                SupportedPriorities = new() { ShipmentPriority.Standard, ShipmentPriority.Economy },
                BasePrice = 380m, PerKg = 45m, PerKm = 0.015m, InsuranceRate = 0.004m,
                BaseDays = 4, Reliability = 0.88,
                EconomyMultiplier = 0.85m, EconomyDaysDelta = 1
            },
            new CarrierProfile
            {
                Name = "Почта России",
                MinWeightKg = 0.01, MaxWeightKg = 20,
                MaxLengthCm = 120, MaxWidthCm = 80, MaxHeightCm = 80,
                MaxSumDimensionsCm = 200,
                MaxDeclaredValue = 30_000m,
                SupportedPriorities = new() { ShipmentPriority.Standard, ShipmentPriority.Economy },
                BasePrice = 250m, PerKg = 30m, PerKm = 0.01m, InsuranceRate = 0.003m,
                BaseDays = 7, Reliability = 0.75,
                EconomyMultiplier = 0.9m, EconomyDaysDelta = 3
            },
            new CarrierProfile
            {
                Name = "DPD",
                MinWeightKg = 1, MaxWeightKg = 200,
                MaxLengthCm = 300, MaxWidthCm = 200, MaxHeightCm = 200,
                MaxSumDimensionsCm = 600,
                MaxDeclaredValue = 1_000_000m,
                SupportedPriorities = new() { ShipmentPriority.Express, ShipmentPriority.Standard },
                BasePrice = 700m, PerKg = 40m, PerKm = 0.03m, InsuranceRate = 0.006m,
                BaseDays = 2, Reliability = 0.95,
                ExpressMultiplier = 1.3m, ExpressDaysDelta = 0,
                OverweightToleranceKg = 10
            },
            new CarrierProfile
            {
                Name = "Курьер-Экспресс",
                MinWeightKg = 0.1, MaxWeightKg = 15,
                MaxLengthCm = 100, MaxWidthCm = 80, MaxHeightCm = 80,
                MaxSumDimensionsCm = 200,
                MaxDeclaredValue = 200_000m,
                SupportedPriorities = new() { ShipmentPriority.Express },
                SupportedCities = new(StringComparer.OrdinalIgnoreCase)
                {
                    "Москва", "Санкт-Петербург", "Казань", "Екатеринбург", "Новосибирск"
                },
                BasePrice = 900m, PerKg = 80m, PerKm = 0.05m, InsuranceRate = 0.008m,
                BaseDays = 1, Reliability = 0.97,
                ExpressMultiplier = 1.2m, ExpressDaysDelta = 0
            }
        };
        public CostResult CalculateCost(ShipmentRequest req)
        {
            if (req.WeightKg <= 0) throw new ArgumentException("Вес должен быть больше нуля.");
            if (string.IsNullOrWhiteSpace(req.SenderCity)) throw new ArgumentException("Укажите город отправки.");
            if (string.IsNullOrWhiteSpace(req.ReceiverCity)) throw new ArgumentException("Укажите город прибытия.");

            double volumeWeight = (req.LengthCm * req.WidthCm * req.HeightCm) / 5000.0;
            double billableWeight = Math.Max(req.WeightKg, volumeWeight);
            double sumDimensions = req.LengthCm + req.WidthCm + req.HeightCm;
            int distanceKm = GetDistanceKm(req.SenderCity, req.ReceiverCity);

            var variants = new List<CarrierVariant>();
            var rejected = new List<string>();

            foreach (var c in Carriers)
            {
                if (!c.SupportedPriorities.Contains(req.Priority))
                {
                    rejected.Add($"{c.Name}: не поддерживает приоритет {req.Priority}");
                    continue;
                }

                if (c.SupportedCities.Count > 0 && !c.SupportedCities.Contains(req.ReceiverCity))
                {
                    rejected.Add($"{c.Name}: не доставляет в {req.ReceiverCity}");
                    continue;
                }

                if (billableWeight < c.MinWeightKg || billableWeight > c.MaxWeightKg + c.OverweightToleranceKg)
                {
                    rejected.Add($"{c.Name}: вес {billableWeight:F1} кг вне диапазона [{c.MinWeightKg}; {c.MaxWeightKg}]");
                    continue;
                }

                if (req.LengthCm > c.MaxLengthCm || req.WidthCm > c.MaxWidthCm || req.HeightCm > c.MaxHeightCm)
                {
                    rejected.Add($"{c.Name}: габариты превышают допустимые");
                    continue;
                }
                if (sumDimensions > c.MaxSumDimensionsCm)
                {
                    rejected.Add($"{c.Name}: сумма габаритов {sumDimensions:F0} см > {c.MaxSumDimensionsCm} см");
                    continue;
                }

                if (req.DeclaredValue < c.MinDeclaredValue || req.DeclaredValue > c.MaxDeclaredValue)
                {
                    rejected.Add($"{c.Name}: ценность {req.DeclaredValue} ₽ вне диапазона");
                    continue;
                }

                decimal price = c.BasePrice
                              + (decimal)billableWeight * c.PerKg
                              + distanceKm * c.PerKm
                              + req.DeclaredValue * c.InsuranceRate;

                int days = c.BaseDays;

                if (billableWeight > c.MaxWeightKg)
                    price *= 1.25m;

                switch (req.Priority)
                {
                    case ShipmentPriority.Express:
                        price *= c.ExpressMultiplier;
                        days = Math.Max(1, days + c.ExpressDaysDelta);
                        break;
                    case ShipmentPriority.Economy:
                        price *= c.EconomyMultiplier;
                        days += c.EconomyDaysDelta;
                        break;
                }

                (double w1, double w2) = req.Priority switch
                {
                    ShipmentPriority.Express => (0.2, 0.6),
                    ShipmentPriority.Economy => (0.7, 0.1),
                    _ => (0.4, 0.3)
                };
                double w3 = 1.0 - w1 - w2;

                double score = w1 * (1.0 / (double)price)
                             + w2 * (1.0 / days)
                             + w3 * c.Reliability;

                variants.Add(new CarrierVariant
                {
                    CarrierName = c.Name,
                    Price = Math.Round(price, 2),
                    Days = days,
                    Reliability = c.Reliability,
                    Score = score
                });
            }

            if (variants.Count == 0)
            {
                throw new InvalidOperationException(
                    "Ни один перевозчик не подходит под данные заказа:\n" +
                    string.Join("\n", rejected));
            }

            var best = variants.OrderByDescending(v => v.Score).First();
            variants.Remove(best);

            return new CostResult
            {
                CarrierName = best.CarrierName,
                Price = best.Price,
                Days = best.Days,
                Reliability = best.Reliability,
                Score = best.Score,
                Alternatives = variants,
                Explanation = $"Выбран {best.CarrierName} (балл {best.Score:F4}) для приоритета {req.Priority}, " +
                              $"веса {billableWeight:F1} кг, расстояния ~{distanceKm} км. " +
                              $"Отсеяно перевозчиков: {rejected.Count}."
            };
        }

        public BatchResult OptimizeBatch(BatchRequest req)
        {
            if (req.Orders == null || !req.Orders.Any())
                throw new ArgumentException("Список заказов пуст.");

            var grouped = req.Orders.GroupBy(o => o.DestinationCity);
            var result = new BatchResult();

            foreach (var group in grouped)
            {
                if (group.Count() > 1)
                {
                    decimal saved = (group.Count() - 1) * 150m;
                    result.Batches.Add(new Batch
                    {
                        OrderIds = group.Select(o => o.OrderId).ToList(),
                        DestinationCity = group.Key,
                        SavedAmount = saved,
                        Explanation = $"Объединены заказы в город {group.Key} (разница во времени не более {req.MaxWaitHours} ч)."
                    });
                    result.TotalSavings += saved;
                }
                else
                {
                    result.Batches.Add(new Batch
                    {
                        OrderIds = new List<string> { group.First().OrderId },
                        DestinationCity = group.Key,
                        SavedAmount = 0,
                        Explanation = "Единственный заказ в городе."
                    });
                }
            }

            result.Explanation = $"Сформировано {result.Batches.Count} партий. Общая экономия: {result.TotalSavings} руб.";
            return result;
        }

        private static int GetDistanceKm(string from, string to)
        {
            int dFrom = CityDistanceKm.TryGetValue(from, out var a) ? a : DefaultDistanceKm;
            int dTo = CityDistanceKm.TryGetValue(to, out var b) ? b : DefaultDistanceKm;
            return Math.Abs(dTo - dFrom);
        }
    }
}