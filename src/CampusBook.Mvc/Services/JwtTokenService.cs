using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace CampusBook.Mvc.Services;

public class JwtSettings
{
    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = "CampusBook";
    public string Audience { get; set; } = "CampusBook.Api";
    public int ExpiryMinutes { get; set; } = 60;
}

/// <summary>Creates the JWT the MVC app sends to the API: user id ("sub"), email and role(s).</summary>
public class JwtTokenService(IOptions<JwtSettings> options, UserManager<IdentityUser> users)
{
    private readonly JwtSettings _jwt = options.Value;

    public async Task<string?> CreateTokenAsync(ClaimsPrincipal principal)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null) return null;

        var claims = new List<Claim>
        {
            new("sub", user.Id),
            new("email", user.Email ?? string.Empty),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        claims.AddRange((await users.GetRolesAsync(user)).Select(r => new Claim("role", r)));

        var token = new JwtSecurityToken(
            issuer: _jwt.Issuer,
            audience: _jwt.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(_jwt.ExpiryMinutes),
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Key)), SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

/// <summary>Adds "Authorization: Bearer ..." to every call made through CampusBookApiClient.</summary>
public class ApiTokenHandler(IHttpContextAccessor http, JwtTokenService tokens) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var user = http.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated == true)
        {
            var token = await tokens.CreateTokenAsync(user);
            if (token is not null)
                request.Headers.Authorization = new("Bearer", token);
        }
        return await base.SendAsync(request, ct);
    }
}
