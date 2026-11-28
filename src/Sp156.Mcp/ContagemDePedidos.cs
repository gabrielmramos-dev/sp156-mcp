using System.Text.Json.Serialization;
using Microsoft.Data.Sqlite;

namespace Sp156.Mcp;

/// <summary>
/// Retorno de <c>contar_pedidos</c> (spec M2, §8). Só contagens, nunca pedidos individuais. Sem agrupamento,
/// <see cref="Grupos"/>, <see cref="TotalDeGrupos"/> e <see cref="SemValor"/> são nulos.
/// O SDK omite propriedades nulas do StructuredContent, mas o esquema de saída que ele publica marca todas
/// como obrigatórias; <c>JsonIgnoreCondition.Never</c> mantém os nulos na resposta (decisão da M2-4).
/// </summary>
public sealed record ContagemDePedidos(
    [property: JsonPropertyName("total")] long Total,
    [property: JsonPropertyName("agrupar_por"), JsonIgnore(Condition = JsonIgnoreCondition.Never)] string? AgruparPor,
    [property: JsonPropertyName("grupos"), JsonIgnore(Condition = JsonIgnoreCondition.Never)] IReadOnlyList<Grupo>? Grupos,
    [property: JsonPropertyName("total_de_grupos"), JsonIgnore(Condition = JsonIgnoreCondition.Never)] long? TotalDeGrupos,
    [property: JsonPropertyName("sem_valor"), JsonIgnore(Condition = JsonIgnoreCondition.Never)] long? SemValor,
    [property: JsonPropertyName("limitacoes")] IReadOnlyList<string> Limitacoes)
{
    /// <summary>
    /// Conta as linhas que passam nos filtros e, com <paramref name="agruparPor"/>, agrupa. Recebe valores já
    /// validados: <paramref name="agruparPor"/> canônico (<see cref="Validacao.AgruparPor"/>) e
    /// <paramref name="limite"/> de 1 a 100 (<see cref="Validacao.Limite"/>).
    /// </summary>
    public static ContagemDePedidos Contar(
        SqliteConnection conexao, Filtros filtros, string? agruparPor, int limite, IReadOnlyList<string> limitacoes)
    {
        ArgumentNullException.ThrowIfNull(conexao);
        ArgumentNullException.ThrowIfNull(filtros);
        ArgumentNullException.ThrowIfNull(limitacoes);

        long total;
        using (var comando = conexao.CreateCommand())
        {
            comando.CommandText = $"SELECT count(*) FROM pedidos {filtros.Clausula(comando)}";
            total = (long)comando.ExecuteScalar()!;
        }

        if (agruparPor is null) return new ContagemDePedidos(total, null, null, null, null, limitacoes);

        // A expressão vem da lista fixa de agrupamentos, nunca da entrada. "mes" é yyyy-MM de data_abertura.
        var expressao = agruparPor == "mes" ? "substr(data_abertura, 1, 7)"
            : Validacao.Agrupamentos.Contains(agruparPor) ? agruparPor
            : throw new ArgumentException($"'{agruparPor}' não é um agrupamento canônico.", nameof(agruparPor));

        var grupos = new List<Grupo>();
        long semValor = 0;
        using (var comando = conexao.CreateCommand())
        {
            comando.CommandText = $"SELECT {expressao}, count(*) FROM pedidos {filtros.Clausula(comando)} GROUP BY 1";
            using var leitor = comando.ExecuteReader();
            while (leitor.Read())
            {
                if (leitor.IsDBNull(0)) semValor += leitor.GetInt64(1);
                else grupos.Add(new Grupo(leitor.GetString(0), leitor.GetInt64(1)));
            }
        }

        IEnumerable<Grupo> ordenados = agruparPor == "mes"
            ? grupos.OrderBy(g => g.Valor, StringComparer.Ordinal)
            : grupos.OrderByDescending(g => g.Pedidos).ThenBy(g => g.Valor, StringComparer.Ordinal);

        // Supressão primeiro; o limite corta depois e não conta a linha "outros (agrupados)", que fica por último.
        // Supressao.Aplicar acrescenta "outros (agrupados)" no fim só se houver grupo pequeno; olhar o rótulo
        // confundiria um valor real com esse nome.
        var suprimidos = Supressao.Aplicar(ordenados);
        var haPequeno = grupos.Any(g => g.Pedidos < Supressao.MinimoDePedidos);
        var outros = haPequeno ? suprimidos[^1] : null;
        var mantidos = haPequeno ? suprimidos.Take(suprimidos.Count - 1).ToList() : suprimidos;

        var resultado = mantidos.Take(limite).ToList();
        if (outros is not null) resultado.Add(outros);

        return new ContagemDePedidos(total, agruparPor, resultado, mantidos.Count, semValor, limitacoes);
    }
}
