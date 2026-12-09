using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using CampusBook.Core;
using CampusBook.Core.Dtos;
using CampusBook.Core.Interfaces;
using CampusBook.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;

namespace CampusBook.Tests;

// end-to-end api integration tests for auth and conflict rules
public class ApiIntegrationTests
{
    private const string TestJwtKey = "test-only-signing-key-for-campusbook-integration-tests-32";
    private static readonly DateTime FixedNow = new(2026, 12, 1, 8, 0, 0);
    private static readonly DateTime Day = new(2026, 12, 12);

    private class FixedClock(DateTime now) : IClock
    {
        public DateTime Now { get; } = now;
    }

    private class TestApiFactory : WebApplicationFactory<Program>
    {
        private readonly string _dbName = Guid.NewGuid().ToString();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("Jwt:Key", TestJwtKey);
            builder.UseSetting("Jwt:Issuer", "CampusBook");
            builder.UseSetting("Jwt:Audience", "CampusBook.Api");
            builder.UseSetting("Database:MigrateOnStartup", "false");

            builder.ConfigureServices(services =>
            {
                // swap sql server for ef in-memory
                services.RemoveAll<DbContextOptions<CampusBookDbContext>>();
                services.RemoveAll<DbContextOptions>();
                services.RemoveAll<IDbContextOptionsConfiguration<CampusBookDbContext>>();
                services.RemoveAll<CampusBookDbContext>();

                services.AddDbContext<CampusBookDbContext>(o => o.UseInMemoryDatabase(_dbName));

                // use fixed clock so test slots are always in the future
                services.RemoveAll<IClock>();
                services.AddSingleton<IClock>(new FixedClock(FixedNow));

                using var sp = services.BuildServiceProvider();
                using var scope = sp.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<CampusBookDbContext>();
                db.Database.EnsureCreated();
            });
        }
    }

    private static string CreateJwt(string userId, string role)
    {
        var token = new JwtSecurityToken(
            issuer: "CampusBook",
            audience: "CampusBook.Api",
            claims: [new Claim("sub", userId), new Claim("role", role)],
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestJwtKey)),
                SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static HttpClient CreateClient(TestApiFactory factory, string? userId = null, string? role = null)
    {
        var client = factory.CreateClient();
        if (userId is not null && role is not null)
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(userId, role));
        return client;
    }

    private static DateTime At(int hour, int minute = 0) => Day.AddHours(hour).AddMinutes(minute);

    [Fact]
    public async Task BookingApproval_RequiresAdmin_AndUpdatesStatus()
    {
        await using var factory = new TestApiFactory();
        var member = CreateClient(factory, SeedIds.Member1UserId, Roles.Member);
        var admin = CreateClient(factory, SeedIds.AdminUserId, Roles.Admin);
        var response = await member.PostAsJsonAsync("/api/reservations", new CreateReservationRequest
        {
            ResourceId = 1, Start = At(9), End = At(10)
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var booking = await response.Content.ReadFromJsonAsync<ReservationDto>();
        Assert.NotNull(booking);
        Assert.Equal("Pending", booking.Status);
        var forbidden = await member.PostAsync($"/api/reservations/{booking.Id}/approve", null);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        var approved = await admin.PostAsync($"/api/reservations/{booking.Id}/approve", null);
        Assert.Equal(HttpStatusCode.NoContent, approved.StatusCode);
        var mine = await member.GetFromJsonAsync<List<ReservationDto>>("/api/reservations/mine");
        Assert.Contains(mine!, r => r.Id == booking.Id && r.Status == "Approved");
    }

    [Fact]
    public async Task GetResources_WithoutToken_Returns401()
    {
        await using var factory = new TestApiFactory();
        var client = CreateClient(factory);

        var res = await client.GetAsync("/api/resources");

        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task CreateResource_WithMemberToken_Returns403()
    {
        await using var factory = new TestApiFactory();
        var member = CreateClient(factory, SeedIds.Member1UserId, Roles.Member);

        var res = await member.PostAsJsonAsync("/api/resources", new UpsertResourceRequest
        {
            Name = "Unauthorized Room",
            Capacity = 4,
            CategoryId = 1,
            BuildingId = 1
        });

        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task CreateResource_WithAdminToken_Returns201()
    {
        await using var factory = new TestApiFactory();
        var admin = CreateClient(factory, SeedIds.AdminUserId, Roles.Admin);

        var res = await admin.PostAsJsonAsync("/api/resources", new UpsertResourceRequest
        {
            Name = "A-305",
            Description = "new study room",
            Capacity = 8,
            CategoryId = 1,
            BuildingId = 1
        });

        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var created = await res.Content.ReadFromJsonAsync<ResourceDto>();
        Assert.NotNull(created);
        Assert.Equal("A-305", created.Name);
    }

    [Fact]
    public async Task CreateReservation_OverlappingReturns409_AndBackToBackReturns201()
    {
        await using var factory = new TestApiFactory();
        var member1 = CreateClient(factory, SeedIds.Member1UserId, Roles.Member);
        var member2 = CreateClient(factory, SeedIds.Member2UserId, Roles.Member);

        // first booking succeeds
        var first = await member1.PostAsJsonAsync("/api/reservations", new CreateReservationRequest
        {
            ResourceId = 1,
            Start = At(9),
            End = At(10),
            Purpose = "study"
        });
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        // overlapping booking gets 409 conflict
        var overlap = await member2.PostAsJsonAsync("/api/reservations", new CreateReservationRequest
        {
            ResourceId = 1,
            Start = At(9, 30),
            End = At(10, 30),
            Purpose = "overlap"
        });
        Assert.Equal(HttpStatusCode.Conflict, overlap.StatusCode);

        // back-to-back booking right after gets 201 created
        var backToBack = await member2.PostAsJsonAsync("/api/reservations", new CreateReservationRequest
        {
            ResourceId = 1,
            Start = At(10),
            End = At(11),
            Purpose = "next slot"
        });
        Assert.Equal(HttpStatusCode.Created, backToBack.StatusCode);
    }

    [Fact]
    public async Task CancelReservation_SomeoneElsesAsMember_Returns403()
    {
        await using var factory = new TestApiFactory();
        var member1 = CreateClient(factory, SeedIds.Member1UserId, Roles.Member);
        var member2 = CreateClient(factory, SeedIds.Member2UserId, Roles.Member);

        var createRes = await member1.PostAsJsonAsync("/api/reservations", new CreateReservationRequest
        {
            ResourceId = 2,
            Start = At(13),
            End = At(14),
            Purpose = "solo study"
        });
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        var created = (await createRes.Content.ReadFromJsonAsync<ReservationDto>())!;

        var cancelRes = await member2.PostAsync($"/api/reservations/{created.Id}/cancel", null);

        Assert.Equal(HttpStatusCode.Forbidden, cancelRes.StatusCode);
    }

    [Fact]
    public async Task CancelReservation_SomeoneElsesAsAdmin_Returns204()
    {
        await using var factory = new TestApiFactory();
        var member1 = CreateClient(factory, SeedIds.Member1UserId, Roles.Member);
        var admin = CreateClient(factory, SeedIds.AdminUserId, Roles.Admin);

        var createRes = await member1.PostAsJsonAsync("/api/reservations", new CreateReservationRequest
        {
            ResourceId = 2,
            Start = At(14),
            End = At(15),
            Purpose = "group work"
        });
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        var created = (await createRes.Content.ReadFromJsonAsync<ReservationDto>())!;

        var cancelRes = await admin.PostAsync($"/api/reservations/{created.Id}/cancel", null);

        Assert.Equal(HttpStatusCode.NoContent, cancelRes.StatusCode);
    }

    [Fact]
    public async Task GetAllReservations_WithMemberToken_Returns403()
    {
        await using var factory = new TestApiFactory();
        var member = CreateClient(factory, SeedIds.Member1UserId, Roles.Member);

        var res = await member.GetAsync("/api/reservations");

        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }
}
