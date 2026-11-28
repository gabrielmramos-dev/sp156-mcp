using Sp156.Mcp;
using static Sp156.Ingest.Tests.PlanilhaDeTeste;

namespace Sp156.Ingest.Tests;

public sealed class TempoAteFinalizarTests : IDisposable
{
    private readonly string _pasta = Directory.CreateTempSubdirectory("sp156-tempo-").FullName;

    private string Db => Path.Combine(_pasta, "pedidos.db");

    public void Dispose() => Directory.Delete(_pasta, recursive: true);

    private static readonly DateOnly Abertura = new(2025, 1, 10);

    // Pedido sintético aberto em 2025-01-10; "dias" define a finalização (null = sem data).
    private static Pedido P(int? dias, string status = "Finalizada", string tema = "Tema fixo") =>
        new(Abertura, dias is { } d ? Abertura.AddDays(d) : null, "Meio fixo", tema, "Assunto fixo", "Serviço fixo", status, "Órgão fixo", "Prefeitura fixa", "Distrito fixo");

    private static IEnumerable<Pedido> Vezes(int n, Pedido pedido) => Enumerable.Repeat(pedido, n);

    private TempoAteFinalizar Calcular(IReadOnlyDictionary<string, string?>? categoricos = null)
    {
        using var conexao = BancoSomenteLeitura.Abrir(Db);
        var filtros = Filtros.Criar(Catalogo.Carregar(conexao), categoricos ?? new Dictionary<string, string?>(), null, null);
        return TempoAteFinalizar.Calcular(conexao, filtros, ["x"]);
    }

    private void GravarFixture()
    {
        using var xlsx = AbrirFixture();
        GravadorSqlite.Gravar(LeitorSolicitacoes.Ler(xlsx), Db);
    }

    [Fact]
    public void Na_fixture_as_contagens_e_as_estatisticas_vem_do_banco()
    {
        GravarFixture();

        Assert.Equal(new TempoAteFinalizar(26, 0, 1, 2, 1, 3, 9.7m, 2, 31, 31, 31, ["x"]), Calcular(), new ComparadorDeTempo());
    }

    [Fact]
    public void As_categorias_somam_o_total_filtrado()
    {
        GravarFixture();

        var t = Calcular();

        Assert.Equal(30, t.NComData + t.NDuracaoNegativa + t.NFinalizadaSemData + t.NAbertasOuEmAndamento + t.NCanceladas);
    }

    [Fact]
    public void Duracao_negativa_fica_fora_das_estatisticas_e_de_n_com_data()
    {
        GravadorSqlite.Gravar(Vezes(5, P(4)).Concat(Vezes(2, P(-3))), Db);

        var t = Calcular();

        Assert.Multiple(
            () => Assert.Equal(5, t.NComData),
            () => Assert.Equal(2, t.NDuracaoNegativa),
            () => Assert.Equal(4.0m, t.MediaDias),
            () => Assert.Equal(4, t.MaxDias));
    }

    [Fact]
    public void Mesmo_dia_conta_as_duracoes_zero()
    {
        GravadorSqlite.Gravar(Vezes(3, P(0)).Concat(Vezes(4, P(1))), Db);

        Assert.Equal(3, Calcular().NMesmoDia);
    }

    [Fact]
    public void Com_menos_de_5_medidos_as_estatisticas_sao_suprimidas_e_as_contagens_ficam_exatas()
    {
        GravadorSqlite.Gravar(Vezes(4, P(7)).Concat(Vezes(6, P(null, "Aberto"))), Db);

        var t = Calcular();

        Assert.Multiple(
            () => Assert.Equal(4, t.NComData),
            () => Assert.Equal(6, t.NAbertasOuEmAndamento),
            () => Assert.Equal(0, t.NMesmoDia),
            () => Assert.Null(t.MediaDias),
            () => Assert.Null(t.P50Dias),
            () => Assert.Null(t.P90Dias),
            () => Assert.Null(t.P99Dias),
            () => Assert.Null(t.MaxDias));
    }

    [Fact]
    public void Com_5_medidos_as_estatisticas_aparecem()
    {
        GravadorSqlite.Gravar(Vezes(5, P(7)), Db);

        Assert.Equal(7, Calcular().P50Dias);
    }

    [Fact]
    public void Filtro_de_status_Finalizada_deixa_fora_abertas_e_canceladas()
    {
        GravarFixture();

        var t = Calcular(new Dictionary<string, string?> { ["status"] = "finalizada" });

        Assert.Multiple(
            () => Assert.Equal(26, t.NComData),
            () => Assert.Equal(1, t.NFinalizadaSemData),
            () => Assert.Equal(0, t.NAbertasOuEmAndamento),
            () => Assert.Equal(0, t.NCanceladas));
    }

    [Fact]
    public void Sem_nenhuma_finalizada_tudo_de_medida_e_zero_ou_nulo()
    {
        GravadorSqlite.Gravar(Vezes(5, P(null, "Aberto")).Concat(Vezes(5, P(3, "Cancelada"))), Db);

        var t = Calcular(new Dictionary<string, string?> { ["status"] = "aberto" });

        Assert.Multiple(
            () => Assert.Equal(0, t.NComData),
            () => Assert.Equal(0, t.NFinalizadaSemData),
            () => Assert.Equal(5, t.NAbertasOuEmAndamento),
            () => Assert.Equal(0, t.NCanceladas),
            () => Assert.Null(t.MediaDias));
    }

    [Fact]
    public void Cancelada_com_data_nao_entra_nas_estatisticas()
    {
        GravadorSqlite.Gravar(Vezes(5, P(2)).Concat(Vezes(5, P(100, "Cancelada"))), Db);

        var t = Calcular();

        Assert.Multiple(
            () => Assert.Equal(5, t.NCanceladas),
            () => Assert.Equal(2, t.MaxDias));
    }

    [Fact]
    public void Filtros_categoricos_se_aplicam()
    {
        GravadorSqlite.Gravar(Vezes(5, P(1, tema: "Lixo")).Concat(Vezes(6, P(9, tema: "Outro"))), Db);

        var t = Calcular(new Dictionary<string, string?> { ["tema"] = "lixo" });

        Assert.Multiple(
            () => Assert.Equal(5, t.NComData),
            () => Assert.Equal(1, t.MaxDias));
    }

    // TempoAteFinalizar tem uma lista; a igualdade de record compararia a referência.
    private sealed class ComparadorDeTempo : IEqualityComparer<TempoAteFinalizar>
    {
        private static readonly string[] Vazio = [];

        public bool Equals(TempoAteFinalizar? a, TempoAteFinalizar? b) =>
            a! with { Limitacoes = Vazio } == b! with { Limitacoes = Vazio } && a.Limitacoes.SequenceEqual(b.Limitacoes);

        public int GetHashCode(TempoAteFinalizar t) => 0;
    }
}
