using App.Controllers;
using Infrastructure.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Tests;

public sealed class HealthControllerTests
{
    [Fact]
    public async Task GetHealth_WhenSqliteIsAccessible_Returns200Ok()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<DataContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new DataContext(options);
        var controller = new HealthController(context, NullLogger<HealthController>.Instance);

        var result = await controller.GetHealth(CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);
    }

    [Fact]
    public async Task GetHealth_WhenDatabaseQueryFails_Returns503ServiceUnavailable()
    {
        var invalidPath = Path.Combine(Path.GetTempPath(), $"missing-dir-{Guid.NewGuid():N}", "db.sqlite");
        var options = new DbContextOptionsBuilder<DataContext>()
            .UseSqlite($"Data Source={invalidPath};Mode=ReadOnly")
            .Options;

        await using var context = new DataContext(options);
        var controller = new HealthController(context, NullLogger<HealthController>.Instance);

        var result = await controller.GetHealth(CancellationToken.None);

        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status503ServiceUnavailable, objectResult.StatusCode);
    }
}
