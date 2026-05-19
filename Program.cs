using GestionnaireAPI;
using GestionnaireAPI.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// PostgreSQL
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// JWT
var jwtKey = builder.Configuration["Jwt:Key"]!;
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = false,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

app.UseAuthentication();
app.UseCors();
app.UseAuthorization();

// ──────────────── REGISTER ────────────────
app.MapPost("/register", async (AppDbContext db, RegisterRequest req) =>
{
    if (await db.Users.AnyAsync(u => u.Email == req.Email))
        return Results.BadRequest("Email déjà utilisé");

    var user = new GestionnaireAPI.Models.User
    {
        Email = req.Email,
        MasterPassword = BCrypt.Net.BCrypt.HashPassword(req.Password)
    };

    db.Users.Add(user);
    await db.SaveChangesAsync();
    return Results.Ok("Compte créé !");
});

// ──────────────── LOGIN ────────────────
app.MapPost("/login", async (AppDbContext db, LoginRequest req, IConfiguration config) =>
{
    var user = await db.Users.FirstOrDefaultAsync(u => u.Email == req.Email);
    if (user == null || !BCrypt.Net.BCrypt.Verify(req.Password, user.MasterPassword))
        return Results.Unauthorized();

    var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!));
    var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
    var token = new System.IdentityModel.Tokens.Jwt.JwtSecurityToken(
        issuer: config["Jwt:Issuer"],
        claims: [new System.Security.Claims.Claim("userId", user.Id.ToString())],
        expires: DateTime.UtcNow.AddDays(7),
        signingCredentials: creds
    );

    return Results.Ok(new { token = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().WriteToken(token) });
});

// ──────────────── GET PASSWORDS ────────────────
app.MapGet("/passwords", async (AppDbContext db, HttpContext http) =>
{
    var userId = int.Parse(http.User.FindFirst("userId")!.Value);
    var passwords = await db.Passwords
        .Where(p => p.UserId == userId)
        .ToListAsync();

    var decrypted = passwords.Select(p => new {
        p.Id,
        p.SiteName,
        p.Login,
        Password = CryptoHelper.Decrypt(p.PasswordEncrypted),
        p.CreatedAt
    });

    return Results.Ok(decrypted);
}).RequireAuthorization();

// ──────────────── ADD PASSWORD ────────────────
app.MapPost("/passwords", async (AppDbContext db, HttpContext http, AddPasswordRequest req) =>
{
    var userId = int.Parse(http.User.FindFirst("userId")!.Value);
    var password = new GestionnaireAPI.Models.Password
    {
        UserId = userId,
        SiteName = req.SiteName,
        Login = req.Login,
        PasswordEncrypted = CryptoHelper.Encrypt(req.Password)
    };
    db.Passwords.Add(password);
    await db.SaveChangesAsync();
    return Results.Ok("Mot de passe ajouté !");
}).RequireAuthorization();

// ──────────────── DELETE PASSWORD ────────────────
app.MapDelete("/passwords/{id}", async (AppDbContext db, HttpContext http, int id) =>
{
    var userId = int.Parse(http.User.FindFirst("userId")!.Value);
    var password = await db.Passwords.FirstOrDefaultAsync(p => p.Id == id && p.UserId == userId);
    if (password == null) return Results.NotFound();
    db.Passwords.Remove(password);
    await db.SaveChangesAsync();
    return Results.Ok("Supprimé !");
}).RequireAuthorization();

// ──────────────── GENERATE PASSWORD ────────────────
app.MapGet("/generate", (string type = "classic", int length = 16, int words = 4) =>
{
    if (type == "words")
    {
        var wordList = new[] { "cheval", "soleil", "montagne", "rapide", "bleu", "clé", "forêt", "nuage", "rivière", "étoile", "ombre", "lumière", "pierre", "feuille", "vent" };
        var rnd = new Random();
        var selected = Enumerable.Range(0, words).Select(_ => wordList[rnd.Next(wordList.Length)]);
        return Results.Ok(new { password = string.Join("-", selected) });
    }
    else
    {
        var chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789!@#$%^&*";
        var rnd = new Random();
        var password = new string(Enumerable.Range(0, length).Select(_ => chars[rnd.Next(chars.Length)]).ToArray());
        return Results.Ok(new { password });
    }
});

app.Run();

// ──────────────── MODELS ────────────────
record RegisterRequest(string Email, string Password);
record LoginRequest(string Email, string Password);
record AddPasswordRequest(string SiteName, string Login, string Password);