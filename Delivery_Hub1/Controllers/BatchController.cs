using DeliveryHub.Models;
using DeliveryHub.Services;
using Microsoft.AspNetCore.Mvc;
namespace DeliveryHub.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class BatchController : ControllerBase
    {
        private readonly IDeliveryService _service;

        public BatchController(IDeliveryService service)
        {
            _service = service;
        }
        [HttpPost("optimize")]
        [ProducesResponseType(typeof(BatchResult), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public IActionResult Optimize([FromBody] BatchRequest? request)
        {
            if (request is null)
                return BadRequest("Тело запроса пустое или неверного формата.");

            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);

            if (request.Orders is null || request.Orders.Count == 0)
                return BadRequest("Список заказов пуст. Передайте хотя бы один заказ.");

            if (request.MaxWaitHours < 0)
                return BadRequest("MaxWaitHours не может быть отрицательным.");

            try
            {
                var result = _service.OptimizeBatch(request);
                return Ok(result);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return UnprocessableEntity(ex.Message);
            }
        }
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public IActionResult GetBatches()
        {
            return Ok(new List<Batch>());
        }
    }
}
