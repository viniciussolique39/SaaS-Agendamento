namespace AgendamentoLocal.Server.Dados;

public static class InicializadorBanco
{
    public static async Task InicializarBancoAsync(this WebApplication app)
    {
        await using var escopo = app.Services.CreateAsyncScope();
        var db = escopo.ServiceProvider.GetRequiredService<AgendamentoDbContext>();

        await db.Database.MigrateAsync();
        await CriarNegocioAsync(db);
    }

    static async Task CriarNegocioAsync(AgendamentoDbContext db)
    {
        if (await db.Negocios.AnyAsync())
            return;

        db.Negocios.Add(new Negocio { Nome = "Meu Negócio" });
        await db.SaveChangesAsync();
    }
}
