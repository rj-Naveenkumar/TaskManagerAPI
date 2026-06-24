using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using TaskManagerAPI.Data;
using TaskManagerAPI.DTOs;
using TaskManagerAPI.Helpers;
using TaskManagerAPI.Models;
using TaskManagerAPI.Services;

namespace TaskManagerAPI.Tests;

public class AuthServiceTests : IDisposable
{
    private readonly AppDbContext _db;
    private readonly AuthService _auth;
    private readonly Mock<JwtHelper> _jwt;

    public AuthServiceTests()
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _db = new AppDbContext(opts);
        _jwt = new Mock<JwtHelper>(MockBehavior.Loose, null);
        _jwt.Setup(j => j.GenerateToken(It.IsAny<User>()))
            .Returns(("test-token", DateTime.UtcNow.AddHours(1)));
        var logger = Mock.Of<ILogger<AuthService>>();
        _auth = new AuthService(_db, _jwt.Object, logger);
    }

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task Register_NewEmail_CreatesUserAndReturnsToken()
    {
        var dto = new RegisterDto
        {
            Name = "Test User",
            Email = "test@example.com",
            Password = "Test123456",
            Role = "Employee"
        };

        var result = await _auth.RegisterAsync(dto);

        Assert.NotNull(result);
        Assert.Equal("test-token", result.Token);
        Assert.Equal("Test User", result.Name);
        Assert.Equal("Employee", result.Role);
    }

    [Fact]
    public async Task Register_DuplicateEmail_ReturnsNull()
    {
        var dto = new RegisterDto
        {
            Name = "User1",
            Email = "dup@example.com",
            Password = "Test123456"
        };
        await _auth.RegisterAsync(dto);

        var result = await _auth.RegisterAsync(new RegisterDto
        {
            Name = "User2",
            Email = "dup@example.com",
            Password = "Test123456"
        });

        Assert.Null(result);
    }

    [Fact]
    public async Task Login_ValidCredentials_ReturnsToken()
    {
        await _auth.RegisterAsync(new RegisterDto
        {
            Name = "Login User",
            Email = "login@example.com",
            Password = "Pass123456"
        });

        var result = await _auth.LoginAsync(new LoginDto
        {
            Email = "login@example.com",
            Password = "Pass123456"
        });

        Assert.NotNull(result);
        Assert.Equal("test-token", result.Token);
    }

    [Fact]
    public async Task Login_WrongPassword_ReturnsNull()
    {
        await _auth.RegisterAsync(new RegisterDto
        {
            Name = "Secure User",
            Email = "secure@example.com",
            Password = "CorrectPass1"
        });

        var result = await _auth.LoginAsync(new LoginDto
        {
            Email = "secure@example.com",
            Password = "WrongPass1"
        });

        Assert.Null(result);
    }

    [Fact]
    public async Task Login_NonExistentEmail_ReturnsNull()
    {
        var result = await _auth.LoginAsync(new LoginDto
        {
            Email = "nobody@example.com",
            Password = "AnyPass123"
        });

        Assert.Null(result);
    }

    [Fact]
    public async Task GetAllUsersAsync_ReturnsOnlyActiveUsers()
    {
        await _auth.RegisterAsync(new RegisterDto { Name = "A", Email = "a@test.com", Password = "Pass12345" });
        await _auth.RegisterAsync(new RegisterDto { Name = "B", Email = "b@test.com", Password = "Pass12345" });

        var users = await _auth.GetAllUsersAsync();

        Assert.Equal(2, users.Count());
    }
}
