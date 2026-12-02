using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CampusBook.Api.Infrastructure;
using CampusBook.Core;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

namespace CampusBook.Api.Controllers;

/// <summary>
/// DEVELOPMENT ONLY: issues a token for a seeded user so you can test the API in Swagger
/// without running the MVC app. Returns 404 outside Development.
/// </summary>
[ApiController]
[Route("api/dev/token")]
[ApiExplorerSettings(GroupName = null)]
public class DevTokenController(IWebHostEnvironment env, IConfiguration config) : ControllerBase
{
    /// <param name="role">"Admin" or "Member"</param>
    [HttpPost]
    public IActionResult Create([FromQuery] string role = Roles.Member)
    {
        if (!env.IsDevelopment()) return NotFound();

        var jwt = config.GetSection("Jwt").Get<JwtSettings>()!;
        var userId = role == Roles.Admin ? SeedIds.AdminUserId : SeedIds.Member1UserId;
        var token = new JwtSecurityToken(
            issuer: jwt.Issuer,
            audience: jwt.Audience,
            claims: [new Claim("sub", userId), new Claim("role", role)],
            expires: DateTime.UtcNow.AddMinutes(jwt.ExpiryMinutes),
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)), SecurityAlgorithms.HmacSha256));
        return Ok(new { token = new JwtSecurityTokenHandler().WriteToken(token) });
    }
}
