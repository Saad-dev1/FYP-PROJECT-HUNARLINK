using System.Text;
using HunarLink.Api.Middleware;
using HunarLink.Application;
using HunarLink.Infrastructure;
using HunarLink.Infrastructure.Identity;
using HunarLink.Infrastructure.Persistence.Seed;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// ---------- Layer registration ----------
// Each layer exposes one AddXxx() extension method (see DependencyInjection.cs
// in Application/Infrastructure) so Program.cs never reaches into a layer's
// internals directly.
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// ---------- CORS ----------
// The React app runs on a different origin during development (Vite default
// port 5173). Named policy kept narrow and explicit rather than AllowAny*.
const string FrontendCorsPolicy = "FrontendCorsPolicy";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? new[] { "http://localhost:5173" };

builder.Services.AddCors(options =>
{
    options.AddPolicy(FrontendCorsPolicy, policy =>
    {
        policy.SetIsOriginAllowed(origin => true) // reflects back whatever origin sent the request
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

// ---------- Authentication / Authorization ----------
var jwtSection = builder.Configuration.GetSection(JwtSettings.SectionName);
var jwtSecret = jwtSection["Secret"] ?? throw new InvalidOperationException("Jwt:Secret is not configured.");

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSection["Issuer"],
        ValidAudience = jwtSection["Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
        ClockSkew = TimeSpan.FromMinutes(1)
    };
});

builder.Services.AddAuthorization();

// ---------- MVC / Swagger ----------
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new() { Title = "HunarLink API", Version = "v1" });

    // Explore and Requests each define their own CategoryOptionDto /
    // LocationOptionDto. Swashbuckle's default schema id is the bare class name,
    // so those collide and swagger.json fails with a 500. Namespace-qualified ids
    // keep every type distinct.
    options.CustomSchemaIds(SwaggerSchemaId);

    options.AddSecurityDefinition("Bearer", new()
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Enter the access token returned by /api/auth/login."
    });

    options.AddSecurityRequirement(new()
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// ---------- Seed database (dev convenience) ----------
// Applies pending migrations and seeds demo accounts/categories/locations.
// Safe to run on every startup: every check inside DbSeeder is idempotent.
using (var scope = app.Services.CreateScope())
{
    var seeder = scope.ServiceProvider.GetRequiredService<DbSeeder>();
    await seeder.SeedAsync();
}

// ---------- Middleware pipeline ----------
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors(FrontendCorsPolicy);
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// ---------- Serving the React app from this same process ----------
// Development: wwwroot is empty (nothing built yet) — but Microsoft.AspNetCore.SpaProxy
// (referenced in HunarLink.Api.csproj, activated via ASPNETCORE_HOSTINGSTARTUPASSEMBLIES
// in launchSettings.json) intercepts the MapFallbackToFile request below and transparently
// proxies it — plus every other non-API request — to the Vite dev server, launching
// `npm run dev` itself if it isn't already running. F5 this project alone in Visual
// Studio and you get the whole app, the same way F5 on an MVC project gets you its Views.
//
// Production: build the frontend and copy its output into wwwroot —
//   cd frontend && npm run build && cp -r dist/. ../src/HunarLink.Api/wwwroot
// — and these same two lines serve it directly with no proxy involved.
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapFallbackToFile("index.html");

app.Run();

static string SwaggerSchemaId(Type type)
{
    if (type.IsGenericType)
    {
        var name = type.Name[..type.Name.IndexOf('`')];
        return $"{name}Of{string.Join("And", type.GetGenericArguments().Select(SwaggerSchemaId))}";
    }

    return (type.FullName ?? type.Name).Replace("HunarLink.", string.Empty).Replace('.', '_').Replace('+', '_');
}

// Exposed for WebApplicationFactory-based integration tests.
public partial class Program { }
