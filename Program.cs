using backend.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Database
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlite("Data Source=jobs.db"));

// Identity
builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
    .AddEntityFrameworkStores<AppDbContext>();

// JWT
var jwtKey = builder.Configuration["Jwt:Key"] ?? "STRICTLY_32_CHARACTER_LONG_KEY_HERE!!";
var key = Encoding.ASCII.GetBytes(jwtKey);

builder.Services.AddAuthentication(x => {
    x.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    x.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer(x => {
    x.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(key),
        ValidateIssuer = false,
        ValidateAudience = false
    };
});

// CORS - Allow React frontend
builder.Services.AddCors(opt => opt.AddPolicy("AllowReact", p =>
    p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

// Middleware pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// ✅ CORRECT ORDER — CORS must come BEFORE Auth
app.UseCors("AllowReact");      // ← FIRST (allows frontend to connect)
app.UseAuthentication();         // ← SECOND (reads JWT token)
app.UseAuthorization();          // ← THIRD (checks [Authorize] roles)
app.MapControllers();            // ← LAST (maps routes)



// Auto-create database and seed
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

    db.Database.EnsureCreated();

    // Seed roles
    string[] roles = [ "Candidate", "Company" ];
    foreach (string role in roles)
    {
        if (!await roleManager.RoleExistsAsync(role))
            await roleManager.CreateAsync(new IdentityRole(role));
    }

    // Seed demo company
    if (await userManager.FindByEmailAsync("demo@company.com") == null)
    {
        var company = new ApplicationUser
        {
            UserName = "demo@company.com",
            Email = "demo@company.com",
            UserType = "Company"
        };
        await userManager.CreateAsync(company, "Password123!");
        await userManager.AddToRoleAsync(company, "Company");
    }

    // Seed demo jobs
    if (!db.Jobs.Any())
    {
        db.Jobs.AddRange(
            new Job { Title = "Senior React Developer", Category = "IT", CompanyName = "Tech Balkans", Description = "Join our team to build next-gen job platforms using React, TypeScript, and modern tooling.", PostedByUserId = "demo", CreatedAt = DateTime.UtcNow },
            new Job { Title = "Programues i Sistemeve", Category = "IT", CompanyName = "Albania Tech", Description = "Kërkojmë programues me përvojë në .NET dhe React për projekte ndërkombëtare.", PostedByUserId = "demo", CreatedAt = DateTime.UtcNow },
            new Job { Title = "Сениор Програмер", Category = "IT", CompanyName = "Skopje IT Solutions", Description = "Бараме професионалци за работа на меѓународни проекти со модерни технологии.", PostedByUserId = "demo", CreatedAt = DateTime.UtcNow },
            new Job { Title = "Inxhinier Ndërtimi", Category = "Construction", CompanyName = "Build Prishtina", Description = "Eksperiencë në menaxhim të projekteve ndërtimore dhe koordinim të ekipeve.", PostedByUserId = "demo", CreatedAt = DateTime.UtcNow },
            new Job { Title = "Медицинска Сестра", Category = "Healthcare", CompanyName = "Skopje General Hospital", Description = "Бараме искусни медицински сестри за работа во одделот за итна помош.", PostedByUserId = "demo", CreatedAt = DateTime.UtcNow },
            new Job { Title = "Menaxher Financiar", Category = "Finance", CompanyName = "Tirana Bank", Description = "Përvojë në analizë financiare, raportim, dhe menaxhim të buxhetit korporativ.", PostedByUserId = "demo", CreatedAt = DateTime.UtcNow }
        );
        await db.SaveChangesAsync();
    }
}

app.Run();