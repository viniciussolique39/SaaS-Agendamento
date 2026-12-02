namespace AgendamentoLocal.Server.Dados;

public static class InicializadorBanco
{
    // Senha inicial conhecida, mas a troca é obrigatória no primeiro login.
    public const string LoginAdministrador = "admin";
    public const string SenhaInicialAdministrador = "admin";

    public static async Task InicializarBancoAsync(this WebApplication app)
    {
        await using var escopo = app.Services.CreateAsyncScope();
        var db = escopo.ServiceProvider.GetRequiredService<AgendamentoDbContext>();

        await db.Database.MigrateAsync();
        await CriarNegocioAsync(db);
        await CriarAdministradorAsync(db);
    }

    static async Task CriarNegocioAsync(AgendamentoDbContext db)
    {
        if (await db.Negocios.AnyAsync())
            return;

        db.Negocios.Add(new Negocio { Nome = "Meu Negócio" });
        await db.SaveChangesAsync();
    }

    static async Task CriarAdministradorAsync(AgendamentoDbContext db)
    {
        if (await db.Usuarios.IgnoreQueryFilters().AnyAsync())
            return;

        db.Usuarios.Add(new Usuario
        {
            Nome = "Administrador",
            Login = LoginAdministrador,
            SenhaHash = BCrypt.Net.BCrypt.HashPassword(SenhaInicialAdministrador),
            Perfil = PerfilUsuario.Administrador,
            TrocarSenha = true
        });
        await db.SaveChangesAsync();
    }
}
