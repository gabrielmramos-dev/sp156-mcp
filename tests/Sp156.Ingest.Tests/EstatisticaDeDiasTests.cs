using Sp156.Mcp;

namespace Sp156.Ingest.Tests;

/// <summary>Média e percentis nearest-rank a partir de um histograma de dias (spec M2, §9).</summary>
public class EstatisticaDeDiasTests
{
    // Cada valor com quantidade 1.
    private static (long Dias, long Quantidade)[] Lista(params long[] dias) => dias.Select(d => (d, 1L)).ToArray();

    [Theory]
    [InlineData(50, 714648, 357324)]
    [InlineData(99, 714648, 707502)] // exemplo da spec
    [InlineData(90, 10, 9)]
    [InlineData(99, 10, 10)]
    [InlineData(50, 1, 1)]
    [InlineData(50, 4, 2)]
    public void Posicao_e_o_teto_de_p_vezes_n_em_inteiros(int p, long n, long k)
    {
        Assert.Equal(k, EstatisticaDeDias.Posicao(p, n));
    }

    [Fact]
    public void Sem_valores_tudo_e_nulo()
    {
        Assert.Equal(new EstatisticasDeDias(0, null, null, null, null, null), EstatisticaDeDias.Calcular([]));
    }

    [Fact]
    public void Um_valor_so_e_a_media_e_todos_os_percentis()
    {
        Assert.Equal(new EstatisticasDeDias(1, 7.0m, 7, 7, 7, 7), EstatisticaDeDias.Calcular(Lista(7)));
    }

    [Fact]
    public void De_1_a_10()
    {
        Assert.Equal(new EstatisticasDeDias(10, 5.5m, 5, 9, 10, 10), EstatisticaDeDias.Calcular(Lista(1, 2, 3, 4, 5, 6, 7, 8, 9, 10)));
    }

    [Fact]
    public void Percentil_e_um_valor_da_lista_e_nao_uma_interpolacao()
    {
        // Com 1, 2, 3, 4 a mediana interpolada seria 2,5; nearest-rank dá x[2] = 2.
        Assert.Equal(2, EstatisticaDeDias.Calcular(Lista(4, 1, 3, 2)).P50);
    }

    [Fact]
    public void Usa_as_quantidades_do_histograma_e_aceita_fora_de_ordem()
    {
        // 0 aparece 3 vezes e 10 uma vez: n = 4, média 2,5, p50 = x[2] = 0, p90 = x[4] = 10.
        Assert.Equal(new EstatisticasDeDias(4, 2.5m, 0, 10, 10, 10), EstatisticaDeDias.Calcular([(10, 1), (0, 3)]));
    }

    [Fact]
    public void Media_tem_uma_casa_arredondada_para_longe_de_zero()
    {
        // 0, 0, 0, 1: média 0,25; para longe de zero dá 0,3 (para o par daria 0,2).
        Assert.Equal(0.3m, EstatisticaDeDias.Calcular(Lista(0, 0, 0, 1)).Media);
    }

    [Fact]
    public void Media_de_valores_grandes_nao_perde_precisao()
    {
        // 3 linhas: 18, 18 e 19 dias, repetidas 1 milhão de vezes: média 18,333... vira 18,3.
        Assert.Equal(18.3m, EstatisticaDeDias.Calcular([(18, 2_000_000), (19, 1_000_000)]).Media);
    }
}
