using backend.Models;
using Microsoft.AspNetCore.Mvc;

namespace backend.Interfaces;

public interface ISkinController
{
    Task<IActionResult> GetSkins();
    Task<IActionResult> GetSkinById(int id);
    Task<IActionResult> CreateSkin(Skin skin);
    Task<IActionResult> UpdateSkin(int id, Skin skin);
    Task<IActionResult> DeleteSkin(int id);
}
