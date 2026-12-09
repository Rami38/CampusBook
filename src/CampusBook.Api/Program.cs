using System.Text;
using CampusBook.Api.Infrastructure;
using CampusBook.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("CampusBook")
    ?? throw new InvalidOperationException("Connection string 'CampusBook' not found. See README (user-secrets).");
builder.Services.AddCampusBook(connectionString);

// --- JWT: the MVC app signs tokens with the same key/issuer/audience ---
var jwt = builder.Configuration.GetSection("Jwt").Get<JwtSettings>() ?? new JwtSettings();
if (string.IsNullOrWhiteSpace(jwt.Key) || jwt.Key.Length < 32)
    throw new InvalidOperationException("Jwt:Key is missing or shorter than 32 chars. Set it with user-secrets / Key Vault.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false; // keep "sub" and "role" as-is
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            NameClaimType = "sub",
            RoleClaimType = "role"
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddControllers();
builder.Services.AddExceptionHandler<CampusBookExceptionHandler>();
builder.Services.AddProblemDetails();

// Application Insights: only on when Azure gives us a connection string.
if (!string.IsNullOrWhiteSpace(builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"]))
    builder.Services.AddApplicationInsightsTelemetry();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "CampusBook API",
        Version = "v1",
        Description = "Book study rooms, labs, meeting rooms and equipment (Team 3, 420-U54-LA). " +
                      "Every endpoint needs a JWT: the MVC app sends one for the logged-in user. " +
                      "Errors come back as ProblemDetails: 400 rule broken, 401 no/invalid token, " +
                      "403 wrong role, 404 not found, 409 slot already booked."
    });
    // /// comments on the controllers become the descriptions in Swagger.
    c.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "CampusBook.Api.xml"));
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Paste a JWT (in Development, get one from POST /api/dev/token)."
    });
    c.AddSecurityRequirement(doc => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", doc)] = []
    });
});

var app = builder.Build();

// Apply migrations on startup (handy for Docker and Azure). Set Database__MigrateOnStartup=false to skip.
if (app.Configuration.GetValue("Database:MigrateOnStartup", true))
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<CampusBookDbContext>().Database.Migrate();
}

app.UseExceptionHandler();

// Swagger stays on in Azure too: it's part of the demo.
app.UseSwagger();
app.UseSwaggerUI();

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", () => Results.Ok("ok")).AllowAnonymous();

app.Run();

public partial class Program; // lets integration tests use WebApplicationFactory<Program>
