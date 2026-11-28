using System.IO.Pipelines;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Sp156.Mcp;
using static Sp156.Ingest.Tests.PlanilhaDeTeste;

namespace Sp156.Ingest.Tests;

/// <summary><c>contar_pedidos</c> pelo transporte em memória, sobre o banco da fixture (spec M2, §8 e §12a).</summary>
public sealed class ContarPedidosFerramentaTests : IAsyncLifetime
{
    private readonly string _pasta = Directory.CreateTempSubdirectory("sp156-contar-").FullName;
    private McpClient _cliente = null!;
    private IHost _host = null!;

    private string Db => Path.Combine(_pasta, "pedidos.db");

    public async Task InitializeAsync()
    {
        using (var xlsx = AbrirFixture())
            GravadorSqlite.Gravar(LeitorSolicitacoes.Ler(xlsx), Db);

        Pipe clienteParaServidor = new(), servidorParaCliente = new();
        var builder = Host.CreateApplicationBuilder();
        builder.Logging.ClearProviders();
        ServidorMcp.Registrar(builder.Services, new ConfiguracaoDoServidor(Db))
            .ValidarArgumentos()
            .WithStreamServerTransport(clienteParaServidor.Reader.AsStream(), servidorParaCliente.Writer.AsStream());
        _host = builder.Build();
        await _host.StartAsync();
        _cliente = await McpClient.CreateAsync(
            new StreamClientTransport(clienteParaServidor.Writer.AsStream(), servidorParaCliente.Reader.AsStream()));
    }

    public async Task DisposeAsync()
    {
        await _cliente.DisposeAsync();
        await _host.StopAsync();
        _host.Dispose();
        Directory.Delete(_pasta, recursive: true);
    }

    private async Task<JsonElement> Chamar(Dictionary<string, object?> argumentos)
    {
        var resultado = await _cliente.CallToolAsync("contar_pedidos", argumentos);
        Assert.NotEqual(true, resultado.IsError);
        Assert.NotNull(resultado.StructuredContent);
        return resultado.StructuredContent.Value;
    }

    private async Task<string> Erro(Dictionary<string, object?> argumentos)
    {
        var resultado = await _cliente.CallToolAsync("contar_pedidos", argumentos);
        Assert.Equal(true, resultado.IsError);
        return string.Join(" | ", resultado.Content.OfType<TextContentBlock>().Select(b => b.Text));
    }

    private const string Prefixo = "An error occurred invoking 'contar_pedidos': ";

    private static (string, long)[] Grupos(JsonElement json) =>
        json.GetProperty("grupos").EnumerateArray().Select(g => (g.GetProperty("valor").GetString()!, g.GetProperty("pedidos").GetInt64())).ToArray();

    [Fact]
    public async Task Aparece_na_lista_com_a_descricao_da_spec_e_12_parametros_opcionais()
    {
        var ferramenta = Assert.Single(await _cliente.ListToolsAsync(), f => f.Name == "contar_pedidos");
        var esquema = ferramenta.JsonSchema;

        Assert.Multiple(
            () => Assert.Equal(
                "Conta pedidos (linhas registradas) com filtros opcionais e, se pedido, agrupados por uma dimensão. Devolve só contagens, nunca pedidos individuais. Grupos com menos de 5 pedidos aparecem somados em 'outros (agrupados)'.",
                ferramenta.Description),
            () => Assert.Equal(
                new[]
                {
                    "tema", "assunto", "servico", "status", "orgao", "prefeitura_operacional", "distrito", "meio_comunicacao",
                    "data_abertura_de", "data_abertura_ate", "agrupar_por", "limite",
                },
                esquema.GetProperty("properties").EnumerateObject().Select(p => p.Name)),
            () => Assert.False(esquema.TryGetProperty("required", out var obrigatorios) && obrigatorios.GetArrayLength() > 0,
                "nenhum parâmetro deve ser obrigatório"),
            () => Assert.All(esquema.GetProperty("properties").EnumerateObject(),
                p => Assert.False(string.IsNullOrWhiteSpace(p.Value.TryGetProperty("description", out var d) ? d.GetString() : null), p.Name)),
            () => Assert.NotNull(ferramenta.ProtocolTool.OutputSchema));
    }

    [Fact]
    public async Task Sem_argumentos_conta_tudo_e_os_campos_de_grupo_saem_nulos()
    {
        var json = await Chamar([]);

        Assert.Multiple(
            () => Assert.Equal(
                new[] { "agrupar_por", "grupos", "limitacoes", "sem_valor", "total", "total_de_grupos" },
                json.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal)),
            () => Assert.Equal(30, json.GetProperty("total").GetInt64()),
            () => Assert.Equal(JsonValueKind.Null, json.GetProperty("agrupar_por").ValueKind),
            () => Assert.Equal(JsonValueKind.Null, json.GetProperty("grupos").ValueKind),
            () => Assert.Equal(JsonValueKind.Null, json.GetProperty("total_de_grupos").ValueKind),
            () => Assert.Equal(JsonValueKind.Null, json.GetProperty("sem_valor").ValueKind),
            () => Assert.Equal(4, json.GetProperty("limitacoes").GetArrayLength()));
    }

    [Fact]
    public async Task Filtro_por_chave_e_agrupamento_pela_chave_do_nome()
    {
        var json = await Chamar(new() { ["status"] = "finalizada", ["agrupar_por"] = "Status" });

        Assert.Multiple(
            () => Assert.Equal(27, json.GetProperty("total").GetInt64()),
            () => Assert.Equal("status", json.GetProperty("agrupar_por").GetString()),
            () => Assert.Equal(new[] { ("Finalizada", 27L) }, Grupos(json)),
            () => Assert.Equal(1, json.GetProperty("total_de_grupos").GetInt64()),
            () => Assert.Equal(0, json.GetProperty("sem_valor").GetInt64()));
    }

    [Fact]
    public async Task Agrupar_por_distrito_traz_sem_valor_e_o_aviso_do_distrito()
    {
        var json = await Chamar(new() { ["agrupar_por"] = "distrito", ["limite"] = 100 });
        var limitacoes = json.GetProperty("limitacoes").EnumerateArray().Select(t => t.GetString()).ToArray();

        Assert.Multiple(
            () => Assert.Equal(11, json.GetProperty("sem_valor").GetInt64()),
            () => Assert.Equal(30, Grupos(json).Sum(g => g.Item2) + json.GetProperty("sem_valor").GetInt64()),
            () => Assert.Equal(5, limitacoes.Length),
            () => Assert.StartsWith("O distrito está ausente em 11 linhas", limitacoes.ElementAtOrDefault(4) ?? ""));
    }

    [Fact]
    public async Task Filtro_de_meio_de_comunicacao_traz_o_aviso_do_meio()
    {
        var json = await Chamar(new() { ["meio_comunicacao"] = "portal" });
        var limitacoes = json.GetProperty("limitacoes").EnumerateArray().Select(t => t.GetString()).ToArray();

        Assert.Multiple(
            () => Assert.Equal(19, json.GetProperty("total").GetInt64()),
            () => Assert.Equal(5, limitacoes.Length),
            () => Assert.StartsWith("O meio de comunicação está ausente em 1 linhas", limitacoes.ElementAtOrDefault(4) ?? ""));
    }

    [Theory]
    [InlineData("status", "xyz", "Valor desconhecido para 'status': 'xyz'. Valores válidos mais próximos: 'Finalizada'.")]
    [InlineData("tema", "   ", "'tema' não pode ser vazio.")]
    [InlineData("data_abertura_de", "2025-2-1", "data_abertura_de deve estar no formato yyyy-MM-dd (por exemplo, 2025-02-01).")]
    [InlineData("data_abertura_ate", "2025-02-30", "data_abertura_ate deve estar no formato yyyy-MM-dd (por exemplo, 2025-02-01).")]
    [InlineData("agrupar_por", "bairro", "agrupar_por deve ser um de: tema, assunto, servico, status, orgao, prefeitura_operacional, distrito, meio_comunicacao, mes.")]
    public async Task Entrada_invalida_vira_IsError_com_mensagem_clara(string parametro, string valor, string mensagem)
    {
        Assert.Equal(Prefixo + mensagem, await Erro(new() { [parametro] = valor }));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public async Task Limite_fora_de_1_a_100_e_recusado_mesmo_sem_agrupar(int limite)
    {
        Assert.Equal(Prefixo + "limite deve estar entre 1 e 100.", await Erro(new() { ["limite"] = limite }));
    }

    [Fact]
    public async Task Intervalo_invertido_e_recusado()
    {
        Assert.Equal(
            Prefixo + "data_abertura_de não pode ser posterior a data_abertura_ate.",
            await Erro(new() { ["data_abertura_de"] = "2025-03-01", ["data_abertura_ate"] = "2025-02-01" }));
    }

    [Fact]
    public async Task Parametro_com_nome_errado_e_recusado()
    {
        Assert.StartsWith(Prefixo + "Parâmetro desconhecido: 'orgão'.", await Erro(new() { ["orgão"] = "x" }));
    }
}
