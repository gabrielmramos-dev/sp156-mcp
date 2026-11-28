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
    private const string Categoria = "Filtro opcional. Casa sem diferenciar maiúsculas, acentos e espaços extras.";
    private const int LimitePadrao = 20;

    [McpServerTool(Name = "contar_pedidos", UseStructuredContent = true)]
    [Description("Conta pedidos (linhas registradas) com filtros opcionais e, se pedido, agrupados por uma dimensão. Devolve só contagens, nunca pedidos individuais. Grupos com menos de 5 pedidos aparecem somados em 'outros (agrupados)'.")]
    public ContagemDePedidos ContarPedidos(
        [Description("Tema do pedido. " + Categoria)] string? tema = null,
        [Description("Assunto do pedido. " + Categoria)] string? assunto = null,
        [Description("Serviço pedido. " + Categoria)] string? servico = null,
        [Description("Status do pedido (por exemplo, Finalizada). " + Categoria)] string? status = null,
        [Description("Órgão responsável. " + Categoria)] string? orgao = null,
        [Description("Prefeitura operacional. " + Categoria + " Linhas sem prefeitura nunca casam.")] string? prefeitura_operacional = null,
        [Description("Distrito. " + Categoria + " Linhas sem distrito nunca casam.")] string? distrito = null,
        [Description("Meio de comunicação usado no pedido. " + Categoria + " Linhas sem meio nunca casam.")] string? meio_comunicacao = null,
        [Description("Data de abertura mínima, yyyy-MM-dd, inclusive.")] string? data_abertura_de = null,
        [Description("Data de abertura máxima, yyyy-MM-dd, inclusive.")] string? data_abertura_ate = null,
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
