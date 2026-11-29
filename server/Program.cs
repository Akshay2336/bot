using PdfAiAssistant.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.Configure<MongoOptions>(
    builder.Configuration.GetSection("MongoDB"));
builder.Services.Configure<JinaOptions>(
    builder.Configuration.GetSection("Jina"));
builder.Services.Configure<GeminiOptions>(
    builder.Configuration.GetSection("Gemini"));
builder.Services.AddHttpClient<JinaService>(
    client => client.Timeout = TimeSpan.FromSeconds(120));
builder.Services.AddHttpClient<GeminiService>(
    client => client.Timeout = TimeSpan.FromSeconds(30));
builder.Services.AddSingleton<MongoChunkStore>();
builder.Services.AddScoped<DocumentService>();
builder.Services.AddScoped<ChatService>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
        policy.WithOrigins(
                "http://localhost:5173",
                "http://127.0.0.1:5173")
            .AllowAnyHeader()
            .AllowAnyMethod());
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseCors("Frontend");
app.UseAuthorization();

app.MapControllers();

app.Run();
