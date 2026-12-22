using backend.Exceptions;
using backend.Interfaces;
using backend.Models.Requests;
using Microsoft.AspNetCore.Mvc;
using backend.Exceptions;

namespace backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class StepsController : ControllerBase, IStepsController
    {
        private readonly IStepsService _service;

        public StepsController(IStepsService service)
        {
            _service = service;
        }

        [HttpPost]
        public async Task<IActionResult> CreateStepEntry([FromBody] CreateStepEntryRequest body)
        {
            try
            {
                await _service.LogStepsAsync(body.StepCount, body.UserId);
                return Ok();
            }
            catch (StepCountNotIncreasedException e)
            {
                return Conflict(new
                {
                    code = "step_count_not_increased",
                    message = e.Message,
                    currentSteps = e.CurrentSteps,
                    submittedSteps = e.SubmittedSteps
                });
            }
            catch (ArgumentException e)
            catch(InvalidStepCountException e)
            {
                return BadRequest(e.Message );
            }
        }
    }
}
