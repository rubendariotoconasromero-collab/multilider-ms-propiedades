namespace MSMultilider.Propiedades.Services;
public sealed class CatalogMaintenance(IServiceScopeFactory scopes,ILogger<CatalogMaintenance> logger):BackgroundService {
    protected override async Task ExecuteAsync(CancellationToken ct) {
        using var timer=new PeriodicTimer(TimeSpan.FromMinutes(1));
        while(await timer.WaitForNextTickAsync(ct)) {
            try {await using var scope=scopes.CreateAsyncScope();await scope.ServiceProvider.GetRequiredService<ReservationService>().Expire(ct);await scope.ServiceProvider.GetRequiredService<CatalogMedia>().Cleanup(scope.ServiceProvider.GetRequiredService<Data.ContextDatabase>(),ct);}
            catch(Exception e) when(e is not OperationCanceledException){logger.LogError("Catalog maintenance deferred: {ErrorType}",e.GetType().Name);}
        }
    }
}
