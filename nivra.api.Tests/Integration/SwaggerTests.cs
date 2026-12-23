using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace nivra.api.Tests.Integration;

public class SwaggerTests
{
    [Fact]
    public async Task SwaggerUiAndSpecification_AreAvailableInDevelopment()
    {
        using var factory = new DevelopmentApiWebApplicationFactory();
        using var client = factory.CreateClient();

        var spec = await client.GetAsync("/swagger/v1/swagger.json");
        var ui = await client.GetAsync("/swagger/index.html");

        Assert.Equal(HttpStatusCode.OK, spec.StatusCode);
        Assert.Equal(HttpStatusCode.OK, ui.StatusCode);
    }

    private sealed class DevelopmentApiWebApplicationFactory : WebApplicationFactory<Program>
    {
        private readonly string _databaseName = $"nivra-swagger-{Guid.NewGuid()}";

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<AppDbContext>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.AddDbContext<AppDbContext>(options =>
                    options.UseInMemoryDatabase(_databaseName));
            });
        }
    }
}
