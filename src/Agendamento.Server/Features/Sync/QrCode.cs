using System.Text.Json;
using AgendamentoLocal.Shared.Contratos.Sync;
using AgendamentoLocal.Shared.Sincronizacao;
using QRCoder;

namespace AgendamentoLocal.Server.Features.Sync;

public static class QrCode
{
    /// <summary>PNG em data URL, pronto para um &lt;img&gt; (sem depender de internet).</summary>
    public static string ParaImagem(ConvitePareamento convite)
    {
        using var gerador = new QRCodeGenerator();
        using var dados = gerador.CreateQrCode(JsonSerializer.Serialize(convite, JsonSync.Opcoes), QRCodeGenerator.ECCLevel.M);

        return $"data:image/png;base64,{Convert.ToBase64String(new PngByteQRCode(dados).GetGraphic(8))}";
    }
}
