using backend.Interfaces;
using backend.Models;

namespace backend.Services;

public class OrderService : IOrderService
{
    private readonly IShopRepository<Order> _repository;

    public OrderService(IShopRepository<Order> repository)
    {
        _repository = repository;
    }

    public async Task<IEnumerable<Order>> GetOrdersAsync()
    {
        return await _repository.GetAllItemsAsync();
    }

    public async Task<Order?> GetOrderByIdAsync(int id)
    {
        return await _repository.GetByIdNullableAsync(id);
    }

    public async Task<Order> CreateOrderAsync(Order order)
    {
        ValidateOrder(order);

        order.Id = 0;
        await _repository.AddAsync(order);

        return order;
    }

    public async Task<Order?> UpdateOrderAsync(int id, Order order)
    {
        ValidateOrder(order);

        var existingOrder = await _repository.GetByIdNullableAsync(id);
        if (existingOrder == null)
        {
            return null;
        }

        existingOrder.Name = order.Name;
        existingOrder.Price = order.Price;

        await _repository.UpdateAsync(existingOrder);

        return existingOrder;
    }

    public async Task<bool> DeleteOrderAsync(int id)
    {
        var existingOrder = await _repository.GetByIdNullableAsync(id);
        if (existingOrder == null)
        {
            return false;
        }

        await _repository.DeleteAsync(existingOrder);

        return true;
    }

    private static void ValidateOrder(Order order)
    {
        if (string.IsNullOrWhiteSpace(order.Name))
        {
            throw new ArgumentException("Order name cannot be empty.");
        }

        if (order.Price < 0)
        {
            throw new ArgumentException("Order price cannot be negative.");
        }
    }
}
