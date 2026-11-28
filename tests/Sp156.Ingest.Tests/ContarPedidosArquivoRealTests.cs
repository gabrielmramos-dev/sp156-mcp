using Sp156.Mcp;

namespace Sp156.Ingest.Tests;

/// <summary>
/// <c>contar_pedidos</c> contra o arquivo real (opt-in, SP156_XLSX). Valores de referência da spec M2, §8 e §13:
/// "Lixo e limpeza" do pandas e conferido por SQL; meses e "outros (agrupados)" da verificação por SQL.
/// </summary>
[Collection(ColecaoDoArquivoReal.Nome)]
public sealed class ContarPedidosArquivoRealTests(BancoDoArquivoReal banco)
{
    private static Grupo G(string valor, long pedidos) => new(valor, pedidos);

    private FerramentaContarPedidos Ferramenta => new(banco.Configuracao, banco.Dados);

    [FactArquivoReal]
    public void Lixo_e_limpeza_total_e_por_mes()
    {
        var porMes = Ferramenta.ContarPedidos(tema: "lixo e limpeza", agrupar_por: "mes");
        var fevereiro = Ferramenta.ContarPedidos(tema: "Lixo e limpeza", data_abertura_de: "2025-02-01", data_abertura_ate: "2025-02-28");

        Assert.Multiple(
            () => Assert.Equal(79632, porMes.Total),
            () => Assert.Equal(new[] { G("2025-01", 26697), G("2025-02", 27920), G("2025-03", 25015) }, porMes.Grupos),
            () => Assert.Equal(3, porMes.TotalDeGrupos),
            () => Assert.Equal(0, porMes.SemValor),
            () => Assert.Equal(27920, fevereiro.Total));
    }

    [FactArquivoReal]
    public void Sem_filtros_outros_agrupados_por_coluna()
    {
        long Outros(string coluna)
        {
            var c = Ferramenta.ContarPedidos(agrupar_por: coluna, limite: 100);
            Assert.Equal(Supressao.RotuloOutros, c.Grupos![^1].Valor);
            return c.Grupos[^1].Pedidos;
        }

        Assert.Multiple(
            () => Assert.Equal(332, Outros("servico")),
            () => Assert.Equal(179, Outros("orgao")),
            () => Assert.Equal(57, Outros("assunto")),
            () => Assert.Equal(3, Outros("prefeitura_operacional")),
            () => Assert.Equal(2, Outros("tema")));
    }

    [FactArquivoReal]
    public void Sem_filtros_grupos_outros_e_sem_valor_somam_o_total()
    {
        // Com limite 100, distrito (96 valores, nenhum pequeno) lista todos os grupos.
        var c = Ferramenta.ContarPedidos(agrupar_por: "distrito", limite: 100);

        Assert.Multiple(
            () => Assert.Equal(742904, c.Total),
            () => Assert.Equal(96, c.TotalDeGrupos),
            () => Assert.Equal(374346, c.SemValor),
            () => Assert.Equal(c.Total, c.Grupos!.Sum(g => g.Pedidos) + c.SemValor));
    }
}
