using Consumer.Clients;
using Consumer.Config;
using Consumer.Consumers;

var builder = WebApplication.CreateBuilder(args);

// Добавляем Swagger сервисы
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.Configure<RabbitMqSettings>(builder.Configuration.GetSection(nameof(RabbitMqSettings)));
builder.Services.AddHostedService<OmsOrderCreatedConsumer>();

var baseAddress = builder.Configuration["HttpClient:Oms:BaseAddress"] ?? "http://localhost:5000";
builder.Services.AddHttpClient<OmsClient>(c => c.BaseAddress = new Uri(baseAddress));

var app = builder.Build();

// Добавляем Swagger middleware
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Добавляем health check endpoint для проверки
app.MapGet("/", () => "Consumer is running!");
app.MapGet("/health", () => new { status = "Healthy", timestamp = DateTime.UtcNow });

await app.RunAsync();