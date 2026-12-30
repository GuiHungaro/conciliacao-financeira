using Conciliacao.Infrastructure;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Conciliacao.Api;

public sealed class BancoDisponivel(ConciliacaoDbContext banco) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext contexto, CancellationToken ct = default) =>
        await banco.Database.CanConnectAsync(ct) ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy("Sem conexão com o banco de dados.");
}
