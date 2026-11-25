using Microsoft.AspNetCore.Mvc;

namespace backend.Interfaces;

public interface IHealthTipController
{
    Task<IActionResult> GetRandomTip();
}
