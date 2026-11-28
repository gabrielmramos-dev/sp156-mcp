using System.ComponentModel;
using ModelContextProtocol.Server;

namespace Sp156.Mcp;

/// <summary>
/// <c>tempo_ate_finalizar</c> (spec M2, §9). Os mesmos filtros de <c>contar_pedidos</c>, todos opcionais e
/// anuláveis; sem <c>agrupar_por</c> nem <c>limite</c>.
/// </summary>
[McpServerToolType]
public sealed class FerramentaTempoAteFinalizar(ConfiguracaoDoServidor configuracao, DadosDoBanco dados)
{
    [McpServerTool(Name = "tempo_ate_finalizar", UseStructuredContent = true)]
    [Description("Estatísticas do tempo, em dias, entre a abertura e a finalização, só para pedidos com status Finalizada e data de finalização. Pedidos Cancelada, abertos ou em andamento não entram. Aceita os mesmos filtros de contar_pedidos. Com menos de 5 pedidos medidos, média, percentis e máximo vêm nulos.")]
    public TempoAteFinalizar TempoAteFinalizarDias(
        [Description(DescricoesDosFiltros.Tema)] string? tema = null,
        [Description(DescricoesDosFiltros.Assunto)] string? assunto = null,
        [Description(DescricoesDosFiltros.Servico)] string? servico = null,
        [Description(DescricoesDosFiltros.Status)] string? status = null,
        [Description(DescricoesDosFiltros.Orgao)] string? orgao = null,
        [Description(DescricoesDosFiltros.PrefeituraOperacional)] string? prefeitura_operacional = null,
        [Description(DescricoesDosFiltros.Distrito)] string? distrito = null,
        [Description(DescricoesDosFiltros.MeioComunicacao)] string? meio_comunicacao = null,
        [Description(DescricoesDosFiltros.DataAberturaDe)] string? data_abertura_de = null,
        [Description(DescricoesDosFiltros.DataAberturaAte)] string? data_abertura_ate = null)
    {
        var categoricos = new Dictionary<string, string?>
        {
            ["tema"] = tema, ["assunto"] = assunto, ["servico"] = servico, ["status"] = status, ["orgao"] = orgao,
            ["prefeitura_operacional"] = prefeitura_operacional, ["distrito"] = distrito, ["meio_comunicacao"] = meio_comunicacao,
        };
        var filtros = Filtros.Criar(dados.Catalogo, categoricos, data_abertura_de, data_abertura_ate);

        var colunasUsadas = categoricos.Where(par => par.Value is not null).Select(par => par.Key);
        var limitacoes = Limitacoes.ParaTempo(dados.Medidas, dados.LinhasSemValor, colunasUsadas);

        using var conexao = BancoSomenteLeitura.Abrir(configuracao.CaminhoDoBanco);
        return TempoAteFinalizar.Calcular(conexao, filtros, limitacoes);
    }
}
