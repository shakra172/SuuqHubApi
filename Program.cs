using SuuqHubAPI.Data;

var builder = WebApplication.CreateBuilder(args);

// ── Services ────────────────────────────────────────────────────────────────
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title   = "SuuqHub API",
        Version = "v1",
        Description = "E-Commerce API for SuuqHub — C# ASP.NET Core + ADO.NET"
    });
});

// Register DatabaseHelper for dependency injection
builder.Services.AddSingleton<DatabaseHelper>();

// Allow React frontend to call this API
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowReact", policy =>
    {
        policy.WithOrigins("http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// ── App Pipeline ─────────────────────────────────────────────────────────────
var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "SuuqHub API v1");
    c.RoutePrefix = string.Empty; // Swagger opens at root URL
});

app.UseCors("AllowReact");
app.UseAuthorization();
app.MapControllers();

app.Run();
