using DeliveryHub.Models;
using DeliveryHub.Services;
using Microsoft.AspNetCore.Mvc;

namespace DeliveryHub.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DeliveryController : ControllerBase
    {
        private readonly IDeliveryService _service;
        public DeliveryController(IDeliveryService service) => _service = service;

        [HttpPost("calculate")]
        [ProducesResponseType(typeof(CostResult), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public IActionResult Calculate([FromBody] ShipmentRequest request)
        {
            try
            {
                return Ok(_service.CalculateCost(request));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        [HttpGet("carriers")]
        public IActionResult GetCarriers([FromQuery] int periodDays = 30)
        {
            return Ok(new[] {
                new { CarrierName = "СДЭК", Orders = 120, AvgPrice = 480, OnTimeRate = 0.94 },
                new { CarrierName = "Boxberry", Orders = 95, AvgPrice = 410, OnTimeRate = 0.85 },
                new { CarrierName = "Почта России", Orders = 210, AvgPrice = 350, OnTimeRate = 0.75 },
                new { CarrierName = "DPD", Orders = 80, AvgPrice = 520, OnTimeRate = 0.95 }
            });
        }
    }
}
