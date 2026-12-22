using backend.Controllers;
using backend.Interfaces;
using backend.Models;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace nivra.api.Tests.Shop;

public class OrderTests
{
    private static Order NewOrder(int id = 0, string name = "Shoes", int price = 50)
    {
        return new Order { Id = id, Name = name, Price = price };
    }

    [Fact]
    public async Task GetOrders_ReturnsAllOrders()
    {
        var service = new Mock<IOrderService>();
        service
            .Setup(item => item.GetOrdersAsync())
            .ReturnsAsync(new[] { NewOrder(name: "First"), NewOrder(name: "Second") });
        var controller = new OrderController(service.Object);

        var result = await controller.GetOrders();

        var ok = Assert.IsType<OkObjectResult>(result);
        var orders = Assert.IsAssignableFrom<IEnumerable<Order>>(ok.Value);
        Assert.Equal(new[] { "First", "Second" }, orders.Select(order => order.Name));
        service.Verify(item => item.GetOrdersAsync(), Times.Once);
    }

    [Fact]
    public async Task GetOrderById_ReturnsOrder_WhenItExists()
    {
        var service = new Mock<IOrderService>();
        service
            .Setup(item => item.GetOrderByIdAsync(7))
            .ReturnsAsync(NewOrder(id: 7, name: "Hat", price: 20));
        var controller = new OrderController(service.Object);

        var result = await controller.GetOrderById(7);

        var ok = Assert.IsType<OkObjectResult>(result);
        var order = Assert.IsType<Order>(ok.Value);
        Assert.Equal("Hat", order.Name);
        Assert.Equal(20, order.Price);
    }

    [Fact]
    public async Task GetOrderById_ReturnsNotFound_WhenItDoesNotExist()
    {
        var service = new Mock<IOrderService>();
        service.Setup(item => item.GetOrderByIdAsync(404)).ReturnsAsync((Order?)null);
        var controller = new OrderController(service.Object);

        var result = await controller.GetOrderById(404);

        var notFound = Assert.IsType<NotFoundObjectResult>(result);
        Assert.Equal(404, notFound.StatusCode);
    }

    [Fact]
    public async Task CreateOrder_ReturnsCreatedWithTheServiceResult()
    {
        var service = new Mock<IOrderService>();
        service
            .Setup(item => item.CreateOrderAsync(It.IsAny<Order>()))
            .ReturnsAsync((Order order) =>
            {
                order.Id = 99;
                return order;
            });
        var controller = new OrderController(service.Object);

        var result = await controller.CreateOrder(NewOrder(name: "New", price: 10));

        var created = Assert.IsType<CreatedAtActionResult>(result);
        var order = Assert.IsType<Order>(created.Value);
        Assert.Equal(99, order.Id);
        Assert.Equal("New", order.Name);
        Assert.Equal(10, order.Price);
        service.Verify(item => item.CreateOrderAsync(It.IsAny<Order>()), Times.Once);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateOrder_ReturnsBadRequest_WhenTheServiceRejectsTheName(string name)
    {
        var service = new Mock<IOrderService>();
        service
            .Setup(item => item.CreateOrderAsync(It.IsAny<Order>()))
            .ThrowsAsync(new ArgumentException("Order name cannot be empty."));
        var controller = new OrderController(service.Object);

        var result = await controller.CreateOrder(NewOrder(name: name));

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task CreateOrder_ReturnsBadRequest_WhenTheServiceRejectsThePrice()
    {
        var service = new Mock<IOrderService>();
        service
            .Setup(item => item.CreateOrderAsync(It.IsAny<Order>()))
            .ThrowsAsync(new ArgumentException("Order price cannot be negative."));
        var controller = new OrderController(service.Object);

        var result = await controller.CreateOrder(NewOrder(price: -1));

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task UpdateOrder_ReturnsOkWithTheServiceResult()
    {
        var service = new Mock<IOrderService>();
        service
            .Setup(item => item.UpdateOrderAsync(3, It.IsAny<Order>()))
            .ReturnsAsync(NewOrder(id: 3, name: "Updated", price: 50));
        var controller = new OrderController(service.Object);

        var result = await controller.UpdateOrder(3, NewOrder(name: "Updated", price: 50));

        var ok = Assert.IsType<OkObjectResult>(result);
        var order = Assert.IsType<Order>(ok.Value);
        Assert.Equal("Updated", order.Name);
        Assert.Equal(50, order.Price);
        service.Verify(item => item.UpdateOrderAsync(3, It.IsAny<Order>()), Times.Once);
    }

    [Fact]
    public async Task UpdateOrder_ReturnsNotFound_WhenItDoesNotExist()
    {
        var service = new Mock<IOrderService>();
        service
            .Setup(item => item.UpdateOrderAsync(404, It.IsAny<Order>()))
            .ReturnsAsync((Order?)null);
        var controller = new OrderController(service.Object);

        var result = await controller.UpdateOrder(404, NewOrder());

        Assert.IsType<NotFoundObjectResult>(result);
    }

    [Fact]
    public async Task UpdateOrder_ReturnsBadRequest_WhenTheServiceRejectsTheNewValues()
    {
        var service = new Mock<IOrderService>();
        service
            .Setup(item => item.UpdateOrderAsync(1, It.IsAny<Order>()))
            .ThrowsAsync(new ArgumentException("Order name cannot be empty."));
        var controller = new OrderController(service.Object);

        var result = await controller.UpdateOrder(1, NewOrder(name: " "));

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task DeleteOrder_ReturnsNoContent_WhenTheServiceDeletesTheOrder()
    {
        var service = new Mock<IOrderService>();
        service.Setup(item => item.DeleteOrderAsync(8)).ReturnsAsync(true);
        var controller = new OrderController(service.Object);

        var result = await controller.DeleteOrder(8);

        Assert.IsType<NoContentResult>(result);
        service.Verify(item => item.DeleteOrderAsync(8), Times.Once);
    }

    [Fact]
    public async Task DeleteOrder_ReturnsNotFound_WhenItDoesNotExist()
    {
        var service = new Mock<IOrderService>();
        service.Setup(item => item.DeleteOrderAsync(404)).ReturnsAsync(false);
        var controller = new OrderController(service.Object);

        var result = await controller.DeleteOrder(404);

        Assert.IsType<NotFoundObjectResult>(result);
    }
}
