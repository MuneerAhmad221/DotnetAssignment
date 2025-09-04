using DotNetAssignment.Controllers;
using DotNetAssignment.Data;
using DotNetAssignment.Models;
using DotNetAssignment.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Moq;
using Xunit;

namespace DotNetAssignment.Tests;

public class UsersControllerTests
{
    private AppDbContext CreateDb()
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(opts);
    }

    private IStringLocalizer CreateLocalizer()
    {
        var mock = new Mock<IStringLocalizer>();
        mock.Setup(l => l[It.IsAny<string>()]).Returns((string key) => new LocalizedString(key, key));
        return mock.Object;
    }

    [Fact]
    public async Task Create_Then_Get_User_Works()
    {
        using var db = CreateDb();
        var ctrl = new UsersController(db, Mock.Of<Microsoft.Extensions.Logging.ILogger<UsersController>>(), CreateLocalizer(), new ConfigurationBuilder().AddInMemoryCollection().Build());

        var user = new User { Username = "u1", Email = "u1@ex.com", PasswordHash = "hash" };
        var created = await ctrl.Create(user);
        Assert.IsType<CreatedAtActionResult>(created.Result);

        var all = await ctrl.GetAll();
        var ok = Assert.IsType<OkObjectResult>(all.Result);
        var list = Assert.IsAssignableFrom<IEnumerable<User>>(ok.Value);
        Assert.Single(list);
    }
}
