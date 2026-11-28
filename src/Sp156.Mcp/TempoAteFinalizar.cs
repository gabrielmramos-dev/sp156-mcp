using System.Text.Json.Serialization;
using Microsoft.Data.Sqlite;

namespace Sp156.Mcp;

/// <summary>
/// Retorno de <c>tempo_ate_finalizar</c> (spec M2, §9). Só agregados. As estatísticas são nulas quando há menos
/// de <see cref="MinimoDeMedidos"/> pedidos medidos (decisão em aberto 7); as contagens ficam exatas.
/// <c>JsonIgnoreCondition.Never</c> mantém os nulos na resposta (o SDK os omitiria; ver §4).
/// </summary>
public sealed record TempoAteFinalizar(
    [property: JsonPropertyName("n_com_data")] long NComData,
    [property: JsonPropertyName("n_duracao_negativa")] long NDuracaoNegativa,
    [property: JsonPropertyName("n_finalizada_sem_data")] long NFinalizadaSemData,
    [property: JsonPropertyName("n_abertas_ou_em_andamento")] long NAbertasOuEmAndamento,
    [property: JsonPropertyName("n_canceladas")] long NCanceladas,
    [property: JsonPropertyName("n_mesmo_dia")] long NMesmoDia,
    [property: JsonPropertyName("media_dias"), JsonIgnore(Condition = JsonIgnoreCondition.Never)] decimal? MediaDias,
    [property: JsonPropertyName("p50_dias"), JsonIgnore(Condition = JsonIgnoreCondition.Never)] long? P50Dias,
    [property: JsonPropertyName("p90_dias"), JsonIgnore(Condition = JsonIgnoreCondition.Never)] long? P90Dias,
    [property: JsonPropertyName("p99_dias"), JsonIgnore(Condition = JsonIgnoreCondition.Never)] long? P99Dias,
    [property: JsonPropertyName("max_dias"), JsonIgnore(Condition = JsonIgnoreCondition.Never)] long? MaxDias,
    [property: JsonPropertyName("limitacoes")] IReadOnlyList<string> Limitacoes)
{
    public const int MinimoDeMedidos = Supressao.MinimoDePedidos;

    // Os quatro valores de status do conjunto de dados, exatos (vêm do banco, não da entrada).
    private const string Finalizada = "Finalizada";
    private const string Aberto = "Aberto";
    private const string EmAndamento = "Em Andamento";
    private const string Cancelada = "Cancelada";

    public static TempoAteFinalizar Calcular(SqliteConnection conexao, Filtros filtros, IReadOnlyList<string> limitacoes)
    {
        ArgumentNullException.ThrowIfNull(conexao);
        ArgumentNullException.ThrowIfNull(filtros);
        ArgumentNullException.ThrowIfNull(limitacoes);

        long semData, abertas, canceladas;
        using (var comando = Comando(conexao))
        {
            comando.CommandText = $"""
                SELECT coalesce(sum(status = $finalizada AND data_finalizacao IS NULL), 0),
                       coalesce(sum(status IN ($aberto, $em_andamento)), 0),
                       coalesce(sum(status = $cancelada), 0)
                FROM pedidos {filtros.Clausula(comando)}
                """;
            using var leitor = comando.ExecuteReader();
            leitor.Read();
            (semData, abertas, canceladas) = (leitor.GetInt64(0), leitor.GetInt64(1), leitor.GetInt64(2));
        }

        // Histograma das durações das Finalizada com data. As duas datas são texto yyyy-MM-dd; a diferença de
        // julianday é arredondada antes de virar inteiro, para não depender de ponto flutuante (§9).
        var histograma = new List<(long Dias, long Quantidade)>();
        using (var comando = Comando(conexao))
        {
            var clausula = filtros.Clausula(comando);
            var condicao = "status = $finalizada AND data_finalizacao IS NOT NULL";
            comando.CommandText = $"""
                SELECT CAST(round(julianday(data_finalizacao) - julianday(data_abertura)) AS INTEGER), count(*)
                FROM pedidos {(clausula.Length == 0 ? "WHERE " + condicao : clausula + " AND " + condicao)}
                GROUP BY 1
                """;
            using var leitor = comando.ExecuteReader();
            while (leitor.Read()) histograma.Add((leitor.GetInt64(0), leitor.GetInt64(1)));
        }

        var negativas = histograma.Where(h => h.Dias < 0).Sum(h => h.Quantidade);
        var medidas = histograma.Where(h => h.Dias >= 0).ToList();
        var mesmoDia = medidas.Where(h => h.Dias == 0).Sum(h => h.Quantidade);
        var e = EstatisticaDeDias.Calcular(medidas);
        var suprimir = e.N < MinimoDeMedidos;

        return new TempoAteFinalizar(
            e.N, negativas, semData, abertas, canceladas, mesmoDia,
            suprimir ? null : e.Media, suprimir ? null : e.P50, suprimir ? null : e.P90, suprimir ? null : e.P99,
            suprimir ? null : e.Max, limitacoes);
    }

    private static SqliteCommand Comando(SqliteConnection conexao)
    {
        var comando = conexao.CreateCommand();
        comando.Parameters.AddWithValue("$finalizada", Finalizada);
        comando.Parameters.AddWithValue("$aberto", Aberto);
        comando.Parameters.AddWithValue("$em_andamento", EmAndamento);
        comando.Parameters.AddWithValue("$cancelada", Cancelada);
        return comando;
    }
}
