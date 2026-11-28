using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using static Sp156.Ingest.Tests.PlanilhaDeTeste;

namespace Sp156.Ingest.Tests;

/// <summary>
/// O servidor como processo real, pelo cliente stdio do SDK (spec M2, §12b, teste funcional). Passa pelo
/// <c>Programa</c> de verdade, e não por <c>ServidorMcp.Registrar</c> como os testes em memória.
/// </summary>
public sealed class ProcessoRealTests : IDisposable
{
    private readonly string _pasta = Directory.CreateTempSubdirectory("sp156-processo-").FullName;

    public void Dispose() => Directory.Delete(_pasta, recursive: true);

    internal static string Dll()
    {
        var dll = Path.Combine(AppContext.BaseDirectory, "Sp156.Mcp.dll");
        Assert.True(File.Exists(dll), "Sp156.Mcp.dll não foi copiado para a saída dos testes");
        return dll;
    }

    internal static string GravarFixture(string pasta)
    {
        var db = Path.Combine(pasta, "pedidos.db");
        using var xlsx = AbrirFixture();
        GravadorSqlite.Gravar(LeitorSolicitacoes.Ler(xlsx), db);
        return db;
    }

    [Fact]
    public async Task Cliente_stdio_lista_as_tres_ferramentas_chama_e_recusa_parametro_desconhecido()
    {
        var db = GravarFixture(_pasta);
        var stderr = new List<string>();
        var transporte = new StdioClientTransport(new StdioClientTransportOptions
        {
            Name = "sp156-teste",
            Command = "dotnet",
            Arguments = [Dll(), "--db", db],
            StandardErrorLines = linha => { lock (stderr) stderr.Add(linha); },
        });

        await using var cliente = await McpClient.CreateAsync(transporte);

        var nomes = (await cliente.ListToolsAsync()).Select(f => f.Name).Order(StringComparer.Ordinal).ToArray();
        var descricao = await cliente.CallToolAsync("descrever_dataset", new Dictionary<string, object?>());
        var errado = await cliente.CallToolAsync("contar_pedidos", new Dictionary<string, object?> { ["orgão"] = "x" });
        var textoErrado = string.Join(" | ", errado.Content.OfType<TextContentBlock>().Select(b => b.Text));

        Assert.Multiple(
            () => Assert.Equal("sp156-mcp", cliente.ServerInfo?.Name),
            () => Assert.Equal(new[] { "contar_pedidos", "descrever_dataset", "tempo_ate_finalizar" }, nomes),
            () => Assert.NotEqual(true, descricao.IsError),
            () => Assert.Equal(30, ((JsonElement)descricao.StructuredContent!).GetProperty("total_linhas").GetInt64()),
            () => Assert.Equal(true, errado.IsError),
            () => Assert.Contains("Parâmetro desconhecido: 'orgão'.", textoErrado),
            () => { lock (stderr) Assert.Contains(stderr, linha => linha.Contains("Application started")); });
    }
}
