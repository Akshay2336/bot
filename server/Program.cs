
using PdfAiAssistant.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Configure application settings.
builder.Services.Configure<MongoOptions>(
    builder.Configuration.GetSection("MongoDB"));

builder.Services.Configure<JinaOptions>(
    builder.Configuration.GetSection("Jina"));

builder.Services.Configure<GeminiOptions>(
    builder.Configuration.GetSection("Gemini"));

// Register HTTP clients.
builder.Services.AddHttpClient<JinaService>(
    client => client.Timeout = TimeSpan.FromSeconds(120));

builder.Services.AddHttpClient<GeminiService>(
    client => client.Timeout = TimeSpan.FromSeconds(30));

// Register application services.
builder.Services.AddSingleton<MongoChunkStore>();
builder.Services.AddScoped<DocumentService>();
builder.Services.AddScoped<ChatService>();

// Configure CORS.
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
        policy.WithOrigins(
                "http://localhost:5173",
                "http://127.0.0.1:5173",
                "https://bot-seven-wine.vercel.app",
                "https://bot-git-main-akshay2336s-projects.vercel.app",
                "https://bot-g0mwkabtc-akshay2336s-projects.vercel.app")
            .AllowAnyHeader()
            .AllowAnyMethod());
});

var app = builder.Build();

// Configure the HTTP request pipeline.

// Enable OpenAPI in all environments.
app.MapOpenApi();

// Simple health-check endpoint.
app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy",
    service = "PDF AI Assistant API"
}));

app.UseHttpsRedirection();

app.UseCors("Frontend");

app.UseAuthorization();

app.MapControllers();

app.Run();
