namespace Sp156.Mcp;

/// <summary>Estatísticas de um histograma de dias. Com <see cref="N"/> = 0, as outras são nulas.</summary>
public sealed record EstatisticasDeDias(long N, decimal? Media, long? P50, long? P90, long? P99, long? Max);

/// <summary>
/// Média e percentis do tempo até finalizar (spec M2, §9), calculados sobre o histograma <c>(dias, quantidade)</c>
/// sem expandir as linhas. Só aritmética inteira e <c>decimal</c>: nada depende de ponto flutuante.
/// </summary>
public static class EstatisticaDeDias
{
    /// <summary>
    /// Posição nearest-rank (1 a <paramref name="n"/>) do percentil <paramref name="p"/>: <c>ceil(p * n / 100)</c>,
    /// calculado como <c>(p * n + 99) / 100</c> em divisão inteira.
    /// </summary>
    public static long Posicao(int p, long n) => (p * n + 99) / 100;

    public static EstatisticasDeDias Calcular(IEnumerable<(long Dias, long Quantidade)> histograma)
    {
        ArgumentNullException.ThrowIfNull(histograma);

        var ordenado = histograma.OrderBy(h => h.Dias).ToArray();
        var n = ordenado.Sum(h => h.Quantidade);
        if (n == 0) return new EstatisticasDeDias(0, null, null, null, null, null);

        decimal soma = 0;
        foreach (var (dias, quantidade) in ordenado) soma += (decimal)dias * quantidade;
        var media = Math.Round(soma / n, 1, MidpointRounding.AwayFromZero);

        return new EstatisticasDeDias(
            n, media, Percentil(ordenado, 50, n), Percentil(ordenado, 90, n), Percentil(ordenado, 99, n), ordenado[^1].Dias);
    }

    // x[k] da lista ordenada: o primeiro valor cuja contagem acumulada alcança k.
    private static long Percentil((long Dias, long Quantidade)[] ordenado, int p, long n)
    {
        var k = Posicao(p, n);
        long acumulado = 0;
        foreach (var (dias, quantidade) in ordenado)
        {
            acumulado += quantidade;
            if (acumulado >= k) return dias;
        }

        return ordenado[^1].Dias;
    }
}
