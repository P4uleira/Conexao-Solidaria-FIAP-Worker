using ConexaoSolidaria.Worker.Dados;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using MongoDB.Bson;
using MongoDB.Driver;

namespace ConexaoSolidaria.Worker;

public class WorkerHealthCheck(ConsumidorDeDoacoes consumidor, BancoDeDoacoes banco) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        if (!consumidor.Consumindo)
            return HealthCheckResult.Unhealthy("Ainda não está consumindo a fila.");
        try
        {
            await banco.Banco.RunCommandAsync<BsonDocument>(new BsonDocument("ping", 1), cancellationToken: ct);
            return HealthCheckResult.Healthy();
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Banco de doações indisponível.", ex);
        }
    }
}
