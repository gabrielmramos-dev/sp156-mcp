using System.ComponentModel;
using ModelContextProtocol.Server;

namespace Sp156.Mcp;

/// <summary>
/// <c>contar_pedidos</c> (spec M2, §8). Todos os parâmetros são opcionais e anuláveis: assim um valor ausente
/// nunca cai no erro genérico do SDK, e a validação é nossa, com mensagem clara (§15).
/// </summary>
[McpServerToolType]
public sealed class FerramentaContarPedidos(ConfiguracaoDoServidor configuracao, DadosDoBanco dados)
{
    private const int LimitePadrao = 20;

    [McpServerTool(Name = "contar_pedidos", UseStructuredContent = true)]
    [Description("Conta pedidos (linhas registradas) com filtros opcionais e, se pedido, agrupados por uma dimensão. Devolve só contagens, nunca pedidos individuais. Grupos com menos de 5 pedidos aparecem somados em 'outros (agrupados)'.")]
    public ContagemDePedidos ContarPedidos(
        [Description(DescricoesDosFiltros.Tema)] string? tema = null,
        [Description(DescricoesDosFiltros.Assunto)] string? assunto = null,
        [Description(DescricoesDosFiltros.Servico)] string? servico = null,
        [Description(DescricoesDosFiltros.Status)] string? status = null,
        [Description(DescricoesDosFiltros.Orgao)] string? orgao = null,
        [Description(DescricoesDosFiltros.PrefeituraOperacional)] string? prefeitura_operacional = null,
        [Description(DescricoesDosFiltros.Distrito)] string? distrito = null,
        [Description(DescricoesDosFiltros.MeioComunicacao)] string? meio_comunicacao = null,
        [Description(DescricoesDosFiltros.DataAberturaDe)] string? data_abertura_de = null,
        [Description(DescricoesDosFiltros.DataAberturaAte)] string? data_abertura_ate = null,
        [Description("Agrupa por: tema, assunto, servico, status, orgao, prefeitura_operacional, distrito, meio_comunicacao ou mes (yyyy-MM da abertura).")] string? agrupar_por = null,
        [Description("Máximo de grupos devolvidos, de 1 a 100 (padrão 20), sem contar 'outros (agrupados)'.")] int? limite = null)
    {
        // Validados mesmo sem agrupamento (§8): limite inválido é erro mesmo quando seria ignorado.
        var limiteValido = Validacao.Limite(limite ?? LimitePadrao);
        var agrupamento = Validacao.AgruparPor(agrupar_por);

        var categoricos = new Dictionary<string, string?>
        {
            ["tema"] = tema, ["assunto"] = assunto, ["servico"] = servico, ["status"] = status, ["orgao"] = orgao,
            ["prefeitura_operacional"] = prefeitura_operacional, ["distrito"] = distrito, ["meio_comunicacao"] = meio_comunicacao,
        };
        var filtros = Filtros.Criar(dados.Catalogo, categoricos, data_abertura_de, data_abertura_ate);

        var colunasUsadas = categoricos.Where(par => par.Value is not null).Select(par => par.Key);
        if (agrupamento is not null) colunasUsadas = colunasUsadas.Append(agrupamento);
        var limitacoes = Limitacoes.ParaContagem(dados.Medidas, dados.LinhasSemValor, colunasUsadas);

        using var conexao = BancoSomenteLeitura.Abrir(configuracao.CaminhoDoBanco);
        return ContagemDePedidos.Contar(conexao, filtros, agrupamento, limiteValido, limitacoes);
    }
}
