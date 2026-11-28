namespace Sp156.Mcp;

/// <summary>Descrições dos filtros comuns a <c>contar_pedidos</c> e <c>tempo_ate_finalizar</c> (spec M2, §6.2).</summary>
internal static class DescricoesDosFiltros
{
    private const string Categoria = "Filtro opcional. Casa sem diferenciar maiúsculas, acentos e espaços extras.";

    public const string Tema = "Tema do pedido. " + Categoria;
    public const string Assunto = "Assunto do pedido. " + Categoria;
    public const string Servico = "Serviço pedido. " + Categoria;
    public const string Status = "Status do pedido (por exemplo, Finalizada). " + Categoria;
    public const string Orgao = "Órgão responsável. " + Categoria;
    public const string PrefeituraOperacional = "Prefeitura operacional. " + Categoria + " Linhas sem prefeitura nunca casam.";
    public const string Distrito = "Distrito. " + Categoria + " Linhas sem distrito nunca casam.";
    public const string MeioComunicacao = "Meio de comunicação usado no pedido. " + Categoria + " Linhas sem meio nunca casam.";
    public const string DataAberturaDe = "Data de abertura mínima, yyyy-MM-dd, inclusive.";
    public const string DataAberturaAte = "Data de abertura máxima, yyyy-MM-dd, inclusive.";
}
