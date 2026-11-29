using System.Globalization;
using Microsoft.Data.Sqlite;

namespace Sp156.Mcp;

/// <summary>Números e datas do banco que entram nos textos de <see cref="Limitacoes"/>.</summary>
public sealed record MedidasDoBanco(
    DateOnly DataAberturaMinima,
    DateOnly DataAberturaMaxima,
    DateOnly DataFinalizacaoMaxima,
    long TotalLinhas,
    long LinhasDuplicadas);

/// <summary>
/// O campo <c>limitacoes</c> de todas as ferramentas (spec M2, §6.4, decisão 14): os textos são constantes
/// fixas; os números e as datas são calculados do banco.
/// </summary>
public static class Limitacoes
{
    public const string TextoCobertura =
        "Os dados do SP156 se referem exclusivamente às solicitações registradas pela população. A Prefeitura pode executar um serviço sem ter recebido a solicitação correspondente; por isso o volume de pedidos não mede a quantidade de serviços executados nem os problemas existentes na cidade.";

    /// <summary>{0}: menor <c>data_abertura</c>; {1}: maior <c>data_abertura</c>.</summary>
    public const string TextoPeriodo =
        "Este conjunto cobre apenas as solicitações abertas de {0} a {1}. Não permite concluir nada sobre outros períodos.";

    /// <summary>{0}: percentual com duas casas e vírgula; {1}: linhas duplicadas; {2}: total de linhas; {3}: combinações distintas.</summary>
    public const string TextoDuplicatas =
        "A unidade é a linha registrada. Os dados não têm ID de protocolo e {0}% das linhas ({1} de {2}) repetem outra linha idêntica em todas as colunas guardadas (só {3} combinações são distintas); as contagens são de linhas registradas, não de problemas ou de pessoas distintas.";

    /// <summary>{0}: maior <c>data_finalizacao</c>.</summary>
    public const string TextoStatus =
        "O status é um retrato de data desconhecida, não anterior a {0} (data da última finalização no arquivo); a data de extração não foi medida.";

    private const string FormatoData = "yyyy-MM-dd";

    // Duplicatas = total menos as combinações distintas das 10 colunas. DISTINCT trata nulos como iguais.
    private const string Consulta = """
        SELECT min(data_abertura), max(data_abertura), max(data_finalizacao), count(*),
               (SELECT count(*) FROM (SELECT DISTINCT data_abertura, data_finalizacao, meio_comunicacao, tema, assunto,
                                                      servico, status, orgao, prefeitura_operacional, distrito FROM pedidos))
        FROM pedidos
        """;

    /// <summary>Uma consulta sobre o banco inteiro, sem filtros.</summary>
    public static MedidasDoBanco Medir(SqliteConnection conexao)
    {
        ArgumentNullException.ThrowIfNull(conexao);

        using var comando = conexao.CreateCommand();
        comando.CommandText = Consulta;
        using var leitor = comando.ExecuteReader();
        leitor.Read();

        var total = leitor.GetInt64(3);
        return new MedidasDoBanco(
            Data(leitor.GetString(0)),
            Data(leitor.GetString(1)),
            Data(leitor.GetString(2)),
            total,
            total - leitor.GetInt64(4));
    }

    /// <summary>Os 4 textos comuns, na ordem da spec: cobertura, período, duplicatas e status.</summary>
    public static IReadOnlyList<string> Comuns(MedidasDoBanco medidas)
    {
        ArgumentNullException.ThrowIfNull(medidas);

        var invariante = CultureInfo.InvariantCulture;

        return
        [
            TextoCobertura,
            string.Format(invariante, TextoPeriodo, Texto(medidas.DataAberturaMinima), Texto(medidas.DataAberturaMaxima)),
            string.Format(invariante, TextoDuplicatas,
                Percentual(medidas.LinhasDuplicadas, medidas.TotalLinhas), medidas.LinhasDuplicadas, medidas.TotalLinhas,
                medidas.TotalLinhas - medidas.LinhasDuplicadas),
            string.Format(invariante, TextoStatus, Texto(medidas.DataFinalizacaoMaxima)),
        ];
    }

    /// <summary>Aviso de <c>contar_pedidos</c> quando a coluna é filtro ou agrupamento. {0}: linhas sem valor; {1}: percentual.</summary>
    public const string TextoSemPrefeitura =
        "A prefeitura operacional está ausente em {0} linhas ({1}% do total); essas linhas não entram em nenhuma prefeitura operacional.";

    /// <inheritdoc cref="TextoSemPrefeitura"/>
    public const string TextoSemDistrito =
        "O distrito está ausente em {0} linhas ({1}% do total); essas linhas não entram em nenhum distrito.";

    /// <inheritdoc cref="TextoSemPrefeitura"/>
    public const string TextoSemMeio =
        "O meio de comunicação está ausente em {0} linhas ({1}% do total); essas linhas não entram em nenhum meio de comunicação.";

    /// <summary>Linhas sem valor no banco inteiro, sem filtros, nas 3 colunas que admitem nulo.</summary>
    public static LinhasSemValor MedirSemValor(SqliteConnection conexao)
    {
        ArgumentNullException.ThrowIfNull(conexao);

        using var comando = conexao.CreateCommand();
        comando.CommandText = """
            SELECT count(*) - count(prefeitura_operacional), count(*) - count(distrito), count(*) - count(meio_comunicacao)
            FROM pedidos
            """;
        using var leitor = comando.ExecuteReader();
        leitor.Read();
        return new LinhasSemValor(leitor.GetInt64(0), leitor.GetInt64(1), leitor.GetInt64(2));
    }

    /// <summary>
    /// Os 4 textos comuns e, para cada coluna com nulo usada como filtro ou agrupamento, um aviso com os números
    /// do banco inteiro (decisão em aberto 8): o recorte filtrado por distrito nunca tem distrito nulo.
    /// Avisos na ordem prefeitura, distrito, meio, sem repetir.
    /// </summary>
    public static IReadOnlyList<string> ParaContagem(MedidasDoBanco medidas, LinhasSemValor semValor, IEnumerable<string> colunasUsadas)
    {
        ArgumentNullException.ThrowIfNull(medidas);
        ArgumentNullException.ThrowIfNull(semValor);
        ArgumentNullException.ThrowIfNull(colunasUsadas);

        return [.. Comuns(medidas), .. AvisosDeColuna(medidas, semValor, colunasUsadas)];
    }

    // Um aviso por coluna com nulo usada, na ordem prefeitura, distrito, meio, sem repetir.
    private static List<string> AvisosDeColuna(MedidasDoBanco medidas, LinhasSemValor semValor, IEnumerable<string> colunasUsadas)
    {
        var usadas = colunasUsadas.ToHashSet(StringComparer.Ordinal);
        var textos = new List<string>();
        foreach (var (coluna, texto, linhas) in new[]
        {
            ("prefeitura_operacional", TextoSemPrefeitura, semValor.PrefeituraOperacional),
            ("distrito", TextoSemDistrito, semValor.Distrito),
            ("meio_comunicacao", TextoSemMeio, semValor.MeioComunicacao),
        })
        {
            if (usadas.Contains(coluna))
                textos.Add(string.Format(CultureInfo.InvariantCulture, texto, linhas, Percentual(linhas, medidas.TotalLinhas)));
        }

        return textos;
    }

    /// <summary>Aviso fixo de <c>tempo_ate_finalizar</c> (spec M2, §9).</summary>
    public const string TextoCensura =
        "Censura: pedidos ainda abertos (Aberto ou Em Andamento) e pedidos Finalizada sem data de finalização não têm tempo medido e ficam fora da média e dos percentis; qualquer média de tempo até finalizar é viesada. Pedidos Cancelada não entram na conta.";

    /// <summary>Os 4 textos comuns, a censura e os avisos de coluna, nessa ordem (decisão da M2-5).</summary>
    public static IReadOnlyList<string> ParaTempo(MedidasDoBanco medidas, LinhasSemValor semValor, IEnumerable<string> colunasUsadas)
    {
        ArgumentNullException.ThrowIfNull(medidas);
        ArgumentNullException.ThrowIfNull(semValor);
        ArgumentNullException.ThrowIfNull(colunasUsadas);

        return [.. Comuns(medidas), TextoCensura, .. AvisosDeColuna(medidas, semValor, colunasUsadas)];
    }

    /// <summary>Percentual com 2 casas, vírgula decimal e arredondamento para longe de zero (decisão 18).</summary>
    private static string Percentual(long parte, long total) =>
        Math.Round(100m * parte / total, 2, MidpointRounding.AwayFromZero)
            .ToString("0.00", CultureInfo.InvariantCulture).Replace('.', ',');

    private static DateOnly Data(string texto) => DateOnly.ParseExact(texto, FormatoData, CultureInfo.InvariantCulture);

    private static string Texto(DateOnly data) => data.ToString(FormatoData, CultureInfo.InvariantCulture);
}
