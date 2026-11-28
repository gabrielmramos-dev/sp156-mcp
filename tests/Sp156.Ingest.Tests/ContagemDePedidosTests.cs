using Sp156.Mcp;
using static Sp156.Ingest.Tests.PlanilhaDeTeste;

namespace Sp156.Ingest.Tests;

public sealed class ContagemDePedidosTests : IDisposable
{
    private readonly string _pasta = Directory.CreateTempSubdirectory("sp156-contagem-").FullName;

    private string Db => Path.Combine(_pasta, "pedidos.db");

    public void Dispose() => Directory.Delete(_pasta, recursive: true);

    private static readonly IReadOnlyList<string> SemLimitacoes = [];

    // Pedido sintético: só as colunas informadas variam; as outras têm um valor fixo.
    private static Pedido P(
        int mes = 1, int dia = 10, string tema = "Tema fixo", string servico = "Serviço fixo",
        string status = "Finalizada", string? distrito = "Distrito fixo") =>
        new(new DateOnly(2025, mes, dia), null, "Meio fixo", tema, "Assunto fixo", servico, status, "Órgão fixo", "Prefeitura fixa", distrito);

    private static IEnumerable<Pedido> Vezes(int n, Pedido pedido) => Enumerable.Repeat(pedido, n);

    private static Grupo G(string valor, long pedidos) => new(valor, pedidos);

    private ContagemDePedidos Contar(
        IReadOnlyDictionary<string, string?>? categoricos = null, string? de = null, string? ate = null,
        string? agruparPor = null, int limite = 20)
    {
        using var conexao = BancoSomenteLeitura.Abrir(Db);
        var filtros = Filtros.Criar(Catalogo.Carregar(conexao), categoricos ?? new Dictionary<string, string?>(), de, ate);
        return ContagemDePedidos.Contar(conexao, filtros, agruparPor, limite, SemLimitacoes);
    }

    private void Gravar(IEnumerable<Pedido> pedidos) => GravadorSqlite.Gravar(pedidos, Db);

    private void GravarFixture()
    {
        using var xlsx = AbrirFixture();
        GravadorSqlite.Gravar(LeitorSolicitacoes.Ler(xlsx), Db);
    }

    // 12 + 7 + 7 + 4 + 1 = 31 pedidos de serviço; D e E têm menos de 5.
    private static IEnumerable<Pedido> CincoServicos() =>
        Vezes(7, P(servico: "C")).Concat(Vezes(12, P(servico: "A"))).Concat(Vezes(4, P(servico: "D")))
            .Concat(Vezes(7, P(servico: "B"))).Concat(Vezes(1, P(servico: "E")));

    [Fact]
    public void Na_fixture_sem_filtro_e_sem_agrupar_conta_30_e_nao_tem_grupos()
    {
        GravarFixture();

        var c = Contar();

        Assert.Multiple(
            () => Assert.Equal(30, c.Total),
            () => Assert.Null(c.AgruparPor),
            () => Assert.Null(c.Grupos),
            () => Assert.Null(c.TotalDeGrupos),
            () => Assert.Null(c.SemValor));
    }

    [Fact]
    public void Na_fixture_filtro_por_chave_e_agrupar_por_status()
    {
        GravarFixture();

        Assert.Multiple(
            () => Assert.Equal(27, Contar(new Dictionary<string, string?> { ["status"] = " FINALIZADA " }).Total),
            () => Assert.Equal(new[] { G("Finalizada", 27), G("outros (agrupados)", 3) }, Contar(agruparPor: "status").Grupos));
    }

    [Fact]
    public void Agrupa_em_ordem_decrescente_com_empate_por_valor_e_suprime_grupos_pequenos()
    {
        Gravar(CincoServicos());

        var c = Contar(agruparPor: "servico");

        Assert.Multiple(
            () => Assert.Equal(31, c.Total),
            () => Assert.Equal("servico", c.AgruparPor),
            () => Assert.Equal(new[] { G("A", 12), G("B", 7), G("C", 7), G("outros (agrupados)", 5) }, c.Grupos),
            () => Assert.Equal(3, c.TotalDeGrupos),
            () => Assert.Equal(0, c.SemValor));
    }

    [Fact]
    public void Limite_corta_depois_da_supressao_e_outros_nao_conta_para_o_limite()
    {
        Gravar(CincoServicos());

        var c = Contar(agruparPor: "servico", limite: 2);

        Assert.Multiple(
            () => Assert.Equal(new[] { G("A", 12), G("B", 7), G("outros (agrupados)", 5) }, c.Grupos),
            () => Assert.Equal(3, c.TotalDeGrupos),
            () => Assert.Equal(31, c.Total));
    }

    [Fact]
    public void Mes_fica_em_ordem_cronologica()
    {
        Gravar(Vezes(6, P(mes: 3)).Concat(Vezes(2, P(mes: 2))).Concat(Vezes(9, P(mes: 1))));

        var c = Contar(agruparPor: "mes");

        Assert.Multiple(
            () => Assert.Equal(new[] { G("2025-01", 9), G("2025-03", 6), G("outros (agrupados)", 2) }, c.Grupos),
            () => Assert.Equal(2, c.TotalDeGrupos),
            () => Assert.Equal(0, c.SemValor));
    }

    [Fact]
    public void Linhas_sem_valor_na_coluna_de_agrupamento_vao_para_sem_valor_e_nao_viram_grupo()
    {
        Gravar(Vezes(6, P(distrito: "Sé")).Concat(Vezes(8, P(distrito: null))));

        var c = Contar(agruparPor: "distrito");

        Assert.Multiple(
            () => Assert.Equal(new[] { G("Sé", 6) }, c.Grupos),
            () => Assert.Equal(1, c.TotalDeGrupos),
            () => Assert.Equal(8, c.SemValor),
            () => Assert.Equal(14, c.Total));
    }

    [Fact]
    public void Filtros_e_agrupamento_se_combinam_e_o_intervalo_de_datas_e_fechado()
    {
        Gravar(
            Vezes(5, P(dia: 1, tema: "Lixo", servico: "A"))
                .Concat(Vezes(6, P(dia: 31, tema: "Lixo", servico: "B")))
                .Concat(Vezes(7, P(mes: 2, dia: 1, tema: "Lixo", servico: "A")))
                .Concat(Vezes(9, P(dia: 15, tema: "Outro", servico: "A"))));

        var c = Contar(new Dictionary<string, string?> { ["tema"] = "lixo" }, "2025-01-01", "2025-01-31", "servico");

        Assert.Multiple(
            () => Assert.Equal(11, c.Total),
            () => Assert.Equal(new[] { G("B", 6), G("A", 5) }, c.Grupos));
    }

    [Fact]
    public void Grupos_listados_outros_e_sem_valor_somam_o_total()
    {
        Gravar(CincoServicos().Concat(Vezes(3, P(servico: "F", distrito: null))).Concat(Vezes(9, P(servico: "G", distrito: null))));

        var c = Contar(agruparPor: "distrito", limite: 100);

        Assert.Equal(c.Total, c.Grupos!.Sum(g => g.Pedidos) + c.SemValor);
    }

    [Fact]
    public void Limitacoes_recebidas_saem_na_resposta()
    {
        Gravar(CincoServicos());
        using var conexao = BancoSomenteLeitura.Abrir(Db);
        var filtros = Filtros.Criar(Catalogo.Carregar(conexao), new Dictionary<string, string?>(), null, null);

        var c = ContagemDePedidos.Contar(conexao, filtros, null, 20, ["a", "b"]);

        Assert.Equal(new[] { "a", "b" }, c.Limitacoes);
    }
}
