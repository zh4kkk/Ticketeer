using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using Ticketeer.Data;
using Ticketeer.DTOs;
using Ticketeer.Models;
using Xunit;

namespace Ticketeer.Tests;

public sealed class AuthorizationApiTests
{
    private const string JwtKey = "test-jwt-key-with-at-least-thirty-two-bytes";
    private const string Issuer = "ticketeer-tests";
    private const string Audience = "ticketeer-tests-client";
    private const string AdminPassword = "Admin-test-password-1";
    private const string CashierPassword = "Cashier-test-password-1";

    [Fact]
    public async Task HttpApi_EnforcesAuthenticationRolesOwnershipAndAccountState()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var database = await PostgresTestDatabase.CreateAsync(cancellationToken);
        var seed = await SeedAsync(database, cancellationToken);
        await using var factory = new TestApplicationFactory(database.ConnectionString);

        var anonymous = factory.CreateClient();
        var adminLogin = await LoginAsync(anonymous, "admin", AdminPassword, HttpStatusCode.OK, cancellationToken);
        var cashierLogin = await LoginAsync(anonymous, "cashier", CashierPassword, HttpStatusCode.OK, cancellationToken);
        Assert.NotNull(adminLogin);
        Assert.NotNull(cashierLogin);
        await LoginAsync(anonymous, "cashier", "wrong-password", HttpStatusCode.Unauthorized, cancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized,
            (await anonymous.GetAsync("/api/groups", cancellationToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await SendAuthorizedAsync(anonymous, HttpMethod.Get, "/api/groups", "not-a-jwt", null, cancellationToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await SendAuthorizedAsync(anonymous, HttpMethod.Get, "/api/groups",
                CreateToken(seed.AdminId, UserRole.Admin, DateTime.UtcNow.AddMinutes(-1)), null, cancellationToken)).StatusCode);

        Assert.Equal(HttpStatusCode.Forbidden,
            (await SendAuthorizedAsync(anonymous, HttpMethod.Get, "/api/groups", cashierLogin!.Token, null, cancellationToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await SendAuthorizedAsync(anonymous, HttpMethod.Post, "/api/attempts/1/questions/1/answer",
                adminLogin!.Token, new SubmitAttemptAnswerRequest(1), cancellationToken)).StatusCode);

        Assert.Equal(HttpStatusCode.NotFound,
            (await SendAuthorizedAsync(anonymous, HttpMethod.Get, $"/api/attempts/{seed.OtherAttemptId}",
                cashierLogin.Token, null, cancellationToken)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await SendAuthorizedAsync(anonymous, HttpMethod.Post,
                $"/api/attempts/{seed.OtherAttemptId}/questions/1/answer", cashierLogin.Token,
                new SubmitAttemptAnswerRequest(1), cancellationToken)).StatusCode);

        await SetActiveAsync(database, seed.CashierId, false, cancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await SendAuthorizedAsync(anonymous, HttpMethod.Get, "/api/auth/me", cashierLogin.Token, null, cancellationToken)).StatusCode);
        await SetActiveAsync(database, seed.CashierId, true, cancellationToken);
        Assert.Equal(HttpStatusCode.OK,
            (await SendAuthorizedAsync(anonymous, HttpMethod.Get, "/api/auth/me", cashierLogin.Token, null, cancellationToken)).StatusCode);

        const string newPassword = "Cashier-new-password-2";
        Assert.Equal(HttpStatusCode.NoContent,
            (await SendAuthorizedAsync(anonymous, HttpMethod.Post, $"/api/users/{seed.CashierId}/reset-password",
                adminLogin.Token, new ResetPasswordRequest { Password = newPassword }, cancellationToken)).StatusCode);
        await LoginAsync(anonymous, "cashier", CashierPassword, HttpStatusCode.Unauthorized, cancellationToken);
        await LoginAsync(anonymous, "cashier", newPassword, HttpStatusCode.OK, cancellationToken);

        // Password reset does not revoke an already issued JWT in the current stateless session model.
        Assert.Equal(HttpStatusCode.OK,
            (await SendAuthorizedAsync(anonymous, HttpMethod.Get, "/api/auth/me", cashierLogin.Token, null, cancellationToken)).StatusCode);
    }

    [Theory]
    [InlineData("", "")]
    [InlineData("cashier", "")]
    public async Task Login_InvalidEmptyInput_DoesNotCauseServerError(string login, string password)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var database = await PostgresTestDatabase.CreateAsync(cancellationToken);
        await SeedAsync(database, cancellationToken);
        await using var factory = new TestApplicationFactory(database.ConnectionString);
        var response = await factory.CreateClient().PostAsJsonAsync(
            "/api/auth/login", new LoginRequest { Login = login, Password = password }, cancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_ExcessivelyLongPassword_ReturnsBadRequest()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var database = await PostgresTestDatabase.CreateAsync(cancellationToken);
        await SeedAsync(database, cancellationToken);
        await using var factory = new TestApplicationFactory(database.ConnectionString);
        var response = await factory.CreateClient().PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest { Login = "cashier", Password = new string('x', 10_000) },
            cancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_PasswordOverBcryptByteLimit_DoesNotCauseServerError()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var database = await PostgresTestDatabase.CreateAsync(cancellationToken);
        await SeedAsync(database, cancellationToken);
        await using var factory = new TestApplicationFactory(database.ConnectionString);
        var client = factory.CreateClient();

        foreach (var password in new[] { new string('x', 73), new string('я', 40) })
        {
            var response = await client.PostAsJsonAsync(
                "/api/auth/login", new LoginRequest { Login = "cashier", Password = password }, cancellationToken);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
    }

    private static async Task<LoginResponse?> LoginAsync(
        HttpClient client,
        string login,
        string password,
        HttpStatusCode expected,
        CancellationToken cancellationToken)
    {
        var response = await client.PostAsJsonAsync(
            "/api/auth/login", new LoginRequest { Login = login, Password = password }, cancellationToken);
        Assert.Equal(expected, response.StatusCode);
        return response.IsSuccessStatusCode
            ? await response.Content.ReadFromJsonAsync<LoginResponse>(cancellationToken)
            : null;
    }

    private static async Task<HttpResponseMessage> SendAuthorizedAsync(
        HttpClient client,
        HttpMethod method,
        string path,
        string token,
        object? body,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null) request.Content = JsonContent.Create(body);
        return await client.SendAsync(request, cancellationToken);
    }

    private static string CreateToken(int userId, UserRole role, DateTime expires)
    {
        var token = new JwtSecurityToken(
            Issuer,
            Audience,
            [
                new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(ClaimTypes.Role, role.ToString())
            ],
            DateTime.UtcNow.AddMinutes(-10),
            expires,
            new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JwtKey)), SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static async Task SetActiveAsync(
        PostgresTestDatabase database,
        int userId,
        bool active,
        CancellationToken cancellationToken)
    {
        await using var db = database.CreateContext();
        await db.Users.Where(user => user.Id == userId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(user => user.IsActive, active), cancellationToken);
    }

    private static async Task<SeedResult> SeedAsync(
        PostgresTestDatabase database,
        CancellationToken cancellationToken)
    {
        await using var db = database.CreateContext();
        var admin = CreateUser("admin", AdminPassword, UserRole.Admin);
        var cashier = CreateUser("cashier", CashierPassword, UserRole.Cashier);
        var other = CreateUser("other", CashierPassword, UserRole.Cashier);
        var otherAttempt = new Attempt
        {
            User = other,
            Kind = AttemptKind.Training,
            Source = AttemptSource.Random,
            StartedAt = DateTimeOffset.UtcNow,
            Status = AttemptStatus.InProgress,
            QuestionCount = 1
        };
        otherAttempt.AttemptQuestions.Add(new AttemptQuestion
        {
            Position = 1,
            QuestionText = "Ownership test question",
            OptionsSnapshot =
            [
                new AnswerOptionSnapshot { Position = 1, Text = "Yes", IsCorrect = true },
                new AnswerOptionSnapshot { Position = 2, Text = "No", IsCorrect = false }
            ]
        });
        db.AddRange(admin, cashier, otherAttempt);
        await db.SaveChangesAsync(cancellationToken);
        return new SeedResult(admin.Id, cashier.Id, otherAttempt.Id);
    }

    private static User CreateUser(string login, string password, UserRole role) => new()
    {
        Login = login,
        NormalizedLogin = login.ToUpperInvariant(),
        PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
        FullName = $"Test {login}",
        Role = role,
        IsActive = true,
        CreatedAt = DateTimeOffset.UtcNow
    };

    private sealed record SeedResult(int AdminId, int CashierId, int OtherAttemptId);

    private sealed class TestApplicationFactory(string connectionString) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:Default", connectionString);
            builder.UseSetting("Jwt:Key", JwtKey);
            builder.UseSetting("Jwt:Issuer", Issuer);
            builder.UseSetting("Jwt:Audience", Audience);
            builder.UseSetting("Jwt:ExpiresMinutes", "60");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<AppDbContext>();
                services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
            });
        }
    }
}
