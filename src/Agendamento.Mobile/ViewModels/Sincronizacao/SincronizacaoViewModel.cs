using AgendamentoLocal.Mobile.Dados;
using AgendamentoLocal.Mobile.Sincronizacao;
using AgendamentoLocal.Mobile.ViewModels.Infra;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AgendamentoLocal.Mobile.ViewModels.Sincronizacao;

public sealed partial class SincronizacaoViewModel(
    MotorSincronizacao motor, PareamentoApp pareamento, FabricaBanco fabrica, EstadoSincronizacao estado, INavegacao navegacao, IDialogos dialogos)
    : ObservableObject
{
    public EstadoSincronizacao Estado => estado;

    [ObservableProperty] public partial string Servidor { get; set; } = "—";
    [ObservableProperty] public partial string Usuario { get; set; } = "—";

    // Preenchidos pela tela com DeviceInfo (o ViewModel não depende do MAUI).
    public string NomeAparelho { get; set; } = "Celular";
    public string? ModeloAparelho { get; set; }

    [RelayCommand]
    async Task CarregarAsync()
    {
        var config = await ConfiguracaoSync.LerAsync(fabrica);
        Servidor = config.Pareado ? $"{config.Negocio} · {config.Url}" : "Não pareado";
        Usuario = config.UsuarioNome is { } nome ? $"{nome} ({config.Perfil})" : "—";
        await motor.AtualizarContagemAsync();
    }

    [RelayCommand]
    async Task SincronizarAgoraAsync()
    {
        var resultado = await motor.SincronizarAsync();

        await dialogos.AvisarAsync(resultado.Sucesso
            ? $"Sincronizado: {resultado.Valor.Enviados} enviado(s), {resultado.Valor.Recebidos} recebido(s), {resultado.Valor.Conflitos} conflito(s)."
            : resultado.Erro.Mensagem);
        await CarregarAsync();
    }

    [RelayCommand]
    Task LerQrCodeAsync() => navegacao.IrParaAsync(Rotas.LeitorQrCode);

    [RelayCommand]
    async Task DigitarCodigoAsync()
    {
        var endereco = await dialogos.PerguntarAsync("Parear", "Endereço do servidor (ex.: 192.168.0.10)");

        if (string.IsNullOrWhiteSpace(endereco))
            return;

        var codigo = await dialogos.PerguntarAsync("Parear", "Código mostrado no portal (ex.: K7P2-9XQM)");

        if (!string.IsNullOrWhiteSpace(codigo))
            await ParearAsync(PareamentoApp.NormalizarEndereco(endereco), codigo);
    }

    public async Task ParearComQrCodeAsync(string conteudo)
    {
        if (PareamentoApp.LerQrCode(conteudo) is { } convite)
            await ParearAsync(convite.Url, convite.Codigo);
        else
            await dialogos.AvisarAsync("Este QR Code não é de pareamento do Agendamento.");
    }

    async Task ParearAsync(string url, string codigo)
    {
        var resultado = await pareamento.ParearAsync(url, codigo, NomeAparelho, ModeloAparelho);

        await dialogos.AvisarAsync(resultado.Sucesso ? $"Pareado! {resultado.Valor.Recebidos} registro(s) recebido(s)." : resultado.Erro.Mensagem);
        await CarregarAsync();
    }
}
