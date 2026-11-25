using backend.Models;
using Microsoft.AspNetCore.Mvc;

namespace backend.Interfaces;

public interface IOrderController
{
    Task<IActionResult> GetOrders();
    Task<IActionResult> GetOrderById(int id);
    Task<IActionResult> CreateOrder(Order order);
    Task<IActionResult> UpdateOrder(int id, Order order);
    Task<IActionResult> DeleteOrder(int id);
}
