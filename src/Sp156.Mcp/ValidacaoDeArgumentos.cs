using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace Sp156.Mcp;

/// <summary>
/// Recusa parâmetros fora do esquema de entrada da ferramenta (spec M2, §15, decisão em aberto 0). O SDK 2.4.0
/// os ignora em silêncio: um filtro com o nome errado (<c>orgão</c>) faria a chamada rodar sem o filtro e devolver
/// uma contagem que parece correta. É um passo separado de <see cref="ServidorMcp.Registrar"/> para os testes
/// que medem o SDK cru continuarem valendo.
/// </summary>
public static class ValidacaoDeArgumentos
{
    public static IMcpServerBuilder ValidarArgumentos(this IMcpServerBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        return builder.WithRequestFilters(filtros => filtros.AddCallToolFilter(proximo => async (contexto, cancelamento) =>
        {
            if (contexto.MatchedPrimitive is McpServerTool ferramenta && contexto.Params?.Arguments is { Count: > 0 } argumentos)
            {
                var validos = Parametros(ferramenta.ProtocolTool.InputSchema);
                var desconhecidos = argumentos.Keys.Where(nome => !validos.Contains(nome)).Order(StringComparer.Ordinal).ToArray();
                if (desconhecidos.Length > 0) throw new McpException(Mensagem(desconhecidos, validos));
            }

            return await proximo(contexto, cancelamento);
        }));
    }

    /// <summary>Nomes das propriedades do esquema de entrada, na ordem em que aparecem.</summary>
    private static List<string> Parametros(JsonElement esquema) =>
        esquema.ValueKind == JsonValueKind.Object && esquema.TryGetProperty("properties", out var propriedades)
            && propriedades.ValueKind == JsonValueKind.Object
            ? propriedades.EnumerateObject().Select(p => p.Name).ToList()
            : [];

    private static string Mensagem(string[] desconhecidos, List<string> validos)
    {
        var rotulo = desconhecidos.Length == 1 ? "Parâmetro desconhecido" : "Parâmetros desconhecidos";
        var nomes = string.Join(", ", desconhecidos.Select(nome => $"'{Catalogo.Cortar(nome)}'"));
        var lista = validos.Count == 0 ? "nenhum" : string.Join(", ", validos);
        return $"{rotulo}: {nomes}. Parâmetros válidos: {lista}.";
    }
}
