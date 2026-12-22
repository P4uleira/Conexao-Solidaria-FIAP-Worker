using ConexaoSolidaria.Contracts;
using ConexaoSolidaria.Worker;
using ConexaoSolidaria.Worker.Dados;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Prometheus;

var builder = WebApplication.CreateBuilder(args);

var conexaoDoacoes = builder.Configuration.GetConnectionString("Doacoes") is { Length: > 0 } valor
    ? valor
    : throw new InvalidOperationException("Configure ConnectionStrings__Doacoes.");

builder.Services.AddSingleton(_ => new BancoDeDoacoes(conexaoDoacoes));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ProcessadorDeDoacao>();
builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection(RabbitMqOptions.Secao));
builder.Services.AddSingleton<ConsumidorDeDoacoes>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<ConsumidorDeDoacoes>());
builder.Services.AddHealthChecks()
    .AddCheck<WorkerHealthCheck>("worker", timeout: TimeSpan.FromSeconds(5));

var app = builder.Build();

app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready");
app.MapHealthChecks("/health");
app.MapMetrics();

app.Run();
