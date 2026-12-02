namespace AgendamentoLocal.Server.Demonstracao;

public static class DemonstracaoExtensions
{
    public const string Argumento = "--popular-demo";

    public static async Task PopularDemonstracaoAsync(this WebApplication app)
    {
        await using var escopo = app.Services.CreateAsyncScope();

        await ActivatorUtilities.CreateInstance<GeradorDemonstracao>(escopo.ServiceProvider).PopularAsync();
    }
}
