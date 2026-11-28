using Sp156.Mcp;
using static Sp156.Ingest.Tests.PlanilhaDeTeste;

namespace Sp156.Ingest.Tests;

/// <summary>Avisos de <c>contar_pedidos</c> para colunas com nulos (spec M2, §8, decisão em aberto 8).</summary>
public sealed class AvisosDeColunaTests : IDisposable
{
    private readonly string _pasta = Directory.CreateTempSubdirectory("sp156-avisos-").FullName;

    public void Dispose() => Directory.Delete(_pasta, recursive: true);

    private (MedidasDoBanco Medidas, LinhasSemValor SemValor) MedirFixture()
    {
        var db = Path.Combine(_pasta, "pedidos.db");
        using (var xlsx = AbrirFixture())
            GravadorSqlite.Gravar(LeitorSolicitacoes.Ler(xlsx), db);
        using var conexao = BancoSomenteLeitura.Abrir(db);
        return (Limitacoes.Medir(conexao), Limitacoes.MedirSemValor(conexao));
    }

    private const string AvisoPrefeitura =
        "A prefeitura operacional está ausente em 11 linhas (36,67% do total); essas linhas não entram em nenhuma prefeitura operacional.";
    private const string AvisoDistrito =
        "O distrito está ausente em 11 linhas (36,67% do total); essas linhas não entram em nenhum distrito.";
    private const string AvisoMeio =
        "O meio de comunicação está ausente em 1 linhas (3,33% do total); essas linhas não entram em nenhum meio de comunicação.";

    [Fact]
    public void Os_textos_fixos_sao_os_da_spec()
    {
        Assert.Multiple(
            () => Assert.Equal(
                "A prefeitura operacional está ausente em {0} linhas ({1}% do total); essas linhas não entram em nenhuma prefeitura operacional.",
                Limitacoes.TextoSemPrefeitura),
            () => Assert.Equal(
                "O distrito está ausente em {0} linhas ({1}% do total); essas linhas não entram em nenhum distrito.",
                Limitacoes.TextoSemDistrito),
            () => Assert.Equal(
                "O meio de comunicação está ausente em {0} linhas ({1}% do total); essas linhas não entram em nenhum meio de comunicação.",
                Limitacoes.TextoSemMeio));
    }

    [Fact]
    public void Na_fixture_as_linhas_sem_valor_vem_do_banco()
    {
        Assert.Equal(new LinhasSemValor(11, 11, 1), MedirFixture().SemValor);
    }

    [Fact]
    public void Sem_coluna_com_nulo_em_uso_ficam_so_os_quatro_textos_comuns()
    {
        var (medidas, semValor) = MedirFixture();

        Assert.Equal(Limitacoes.Comuns(medidas), Limitacoes.ParaContagem(medidas, semValor, ["tema", "status", "mes"]));
    }

    [Fact]
    public void Distrito_em_uso_acrescenta_o_aviso_uma_vez_mesmo_como_filtro_e_agrupamento()
    {
        var (medidas, semValor) = MedirFixture();

        Assert.Equal(
            [.. Limitacoes.Comuns(medidas), AvisoDistrito],
            Limitacoes.ParaContagem(medidas, semValor, ["distrito", "tema", "distrito"]));
    }

    [Fact]
    public void As_tres_colunas_em_uso_dao_tres_avisos_na_ordem_das_colunas()
    {
        var (medidas, semValor) = MedirFixture();

        Assert.Equal(
            [.. Limitacoes.Comuns(medidas), AvisoPrefeitura, AvisoDistrito, AvisoMeio],
            Limitacoes.ParaContagem(medidas, semValor, ["meio_comunicacao", "distrito", "prefeitura_operacional"]));
    }
}
