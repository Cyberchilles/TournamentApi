using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using TournamentApi.Data;
using TournamentApi.GraphQL;
using TournamentApi.Models;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("Tournament") ?? "Data Source=tournament.db";
builder.Services.AddDbContextFactory<TournamentContext>(options => options.UseSqlite(connectionString));
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddHttpContextAccessor();

var configuredKey = builder.Configuration["Jwt:Key"];
var keyBytes = string.IsNullOrEmpty(configuredKey)
    ? RandomNumberGenerator.GetBytes(32)
    : Encoding.UTF8.GetBytes(configuredKey);
if (keyBytes.Length < 32)
{
    throw new InvalidOperationException("Klucz JWT musi mieć co najmniej 32 bajty.");
}

var key = new SymmetricSecurityKey(keyBytes);
builder.Services.AddSingleton(new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = "TournamentApi",
            ValidateAudience = true,
            ValidAudience = "TournamentApi",
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = key,
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256]
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddGraphQLServer()
    .AddAuthorization()
    .DisableIntrospection(false)
    .AddQueryType<Query>()
    .AddMutationType<Mutation>();

var app = builder.Build();
using (var context = app.Services.GetRequiredService<IDbContextFactory<TournamentContext>>().CreateDbContext())
{
    context.Database.EnsureCreated();
}

app.UseAuthentication();
app.UseAuthorization();
app.MapGraphQL("/graphql");
app.Run();
