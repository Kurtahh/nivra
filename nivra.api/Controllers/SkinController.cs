using backend.Interfaces;
using backend.Models;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[Route("api/[controller]")]
[ApiController]
public class SkinController : ControllerBase, ISkinController
{
    private readonly ISkinService _service;

    public SkinController(ISkinService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> GetSkins()
    {
        return Ok(await _service.GetSkinsAsync());
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetSkinById(int id)
    {
        var skin = await _service.GetSkinByIdAsync(id);
        if (skin == null)
        {
            return NotFound(new { message = "Skin not found." });
        }

        return Ok(skin);
    }

    [HttpPost]
    public async Task<IActionResult> CreateSkin([FromBody] Skin skin)
    {
        try
        {
            var createdSkin = await _service.CreateSkinAsync(skin);
            return CreatedAtAction(nameof(GetSkinById), new { id = createdSkin.Id }, createdSkin);
        }
        catch (ArgumentException e)
        {
            return BadRequest(e.Message);
        }
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateSkin(int id, [FromBody] Skin skin)
    {
        try
        {
            var updatedSkin = await _service.UpdateSkinAsync(id, skin);
            if (updatedSkin == null)
            {
                return NotFound(new { message = "Skin not found." });
            }

            return Ok(updatedSkin);
        }
        catch (ArgumentException e)
        {
            return BadRequest(e.Message);
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteSkin(int id)
    {
        if (!await _service.DeleteSkinAsync(id))
        {
            return NotFound(new { message = "Skin not found." });
        }

        return NoContent();
    }
}
