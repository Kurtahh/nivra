using backend.Exceptions;
using backend.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class HealthTipController : ControllerBase, IHealthTipController
    {
        private readonly IHealthTipService _service;

        public HealthTipController(IHealthTipService service)
        {
            _service = service;
        }

        [HttpGet]
        public async Task<IActionResult> GetRandomTip()
        {
            try
            {
                var tip = await _service.GetRandomTipAsync();
                return Ok(tip);
            }
            catch (ArgumentException e)
            {
                return NotFound(e.Message);
            }
            catch (InvalidTipCategoryException e)
            {
                return StatusCode(500, new
                {
                    code = "invalid_tip_category",
                    message = e.Message,
                    invalidValue = e.InvalidValue
                });
            }
        }
    }
}
