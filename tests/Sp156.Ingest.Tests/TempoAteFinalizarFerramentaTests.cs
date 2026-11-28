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

/// <summary><c>tempo_ate_finalizar</c> pelo transporte em memória, sobre o banco da fixture (spec M2, §9 e §12a).</summary>
public sealed class TempoAteFinalizarFerramentaTests : IAsyncLifetime
{
    private readonly string _pasta = Directory.CreateTempSubdirectory("sp156-tempo-mcp-").FullName;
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
        var resultado = await _cliente.CallToolAsync("tempo_ate_finalizar", argumentos);
        Assert.NotEqual(true, resultado.IsError);
        Assert.NotNull(resultado.StructuredContent);
        return resultado.StructuredContent.Value;
    }

    private async Task<string> Erro(Dictionary<string, object?> argumentos)
    {
        var resultado = await _cliente.CallToolAsync("tempo_ate_finalizar", argumentos);
        Assert.Equal(true, resultado.IsError);
        return string.Join(" | ", resultado.Content.OfType<TextContentBlock>().Select(b => b.Text));
    }

    private const string Prefixo = "An error occurred invoking 'tempo_ate_finalizar': ";

    private static long L(JsonElement e, string nome) => e.GetProperty(nome).GetInt64();

    private static string?[] Limitacoes(JsonElement e) => e.GetProperty("limitacoes").EnumerateArray().Select(t => t.GetString()).ToArray();

    [Fact]
    public async Task Aparece_na_lista_com_a_descricao_e_os_10_filtros_opcionais()
    {
        var ferramenta = Assert.Single(await _cliente.ListToolsAsync(), f => f.Name == "tempo_ate_finalizar");
        var esquema = ferramenta.JsonSchema;

        Assert.Multiple(
            () => Assert.Equal(
                "Estatísticas do tempo, em dias, entre a abertura e a finalização, só para pedidos com status Finalizada e data de finalização. Pedidos Cancelada, abertos ou em andamento não entram. Aceita os mesmos filtros de contar_pedidos. Com menos de 5 pedidos medidos, média, percentis e máximo vêm nulos.",
                ferramenta.Description),
            () => Assert.Equal(
                new[]
                {
                    "tema", "assunto", "servico", "status", "orgao", "prefeitura_operacional", "distrito", "meio_comunicacao",
                    "data_abertura_de", "data_abertura_ate",
                },
                esquema.GetProperty("properties").EnumerateObject().Select(p => p.Name)),
            () => Assert.False(esquema.TryGetProperty("required", out var obrigatorios) && obrigatorios.GetArrayLength() > 0,
                "nenhum parâmetro deve ser obrigatório"),
            () => Assert.All(esquema.GetProperty("properties").EnumerateObject(),
                p => Assert.False(string.IsNullOrWhiteSpace(p.Value.TryGetProperty("description", out var d) ? d.GetString() : null), p.Name)),
            () => Assert.NotNull(ferramenta.ProtocolTool.OutputSchema));
    }

    [Fact]
    public async Task Sem_filtros_devolve_os_numeros_da_fixture()
    {
        var json = await Chamar([]);

        Assert.Multiple(
            () => Assert.Equal(
                new[]
                {
                    "limitacoes", "max_dias", "media_dias", "n_abertas_ou_em_andamento", "n_canceladas", "n_com_data",
                    "n_duracao_negativa", "n_finalizada_sem_data", "n_mesmo_dia", "p50_dias", "p90_dias", "p99_dias",
                },
                json.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal)),
            () => Assert.Equal(26, L(json, "n_com_data")),
            () => Assert.Equal(0, L(json, "n_duracao_negativa")),
            () => Assert.Equal(1, L(json, "n_finalizada_sem_data")),
            () => Assert.Equal(2, L(json, "n_abertas_ou_em_andamento")),
            () => Assert.Equal(1, L(json, "n_canceladas")),
            () => Assert.Equal(3, L(json, "n_mesmo_dia")),
            () => Assert.Equal(9.7m, json.GetProperty("media_dias").GetDecimal()),
            () => Assert.Equal(2, L(json, "p50_dias")),
            () => Assert.Equal(31, L(json, "p90_dias")),
            () => Assert.Equal(31, L(json, "p99_dias")),
            () => Assert.Equal(31, L(json, "max_dias")),
            () => Assert.Equal(5, Limitacoes(json).Length),
            () => Assert.StartsWith("Censura: ", Limitacoes(json).ElementAtOrDefault(4) ?? ""));
    }

    [Fact]
    public async Task Distrito_com_3_medidos_suprime_as_estatisticas_e_traz_o_aviso()
    {
        var json = await Chamar(new() { ["distrito"] = "vila sonia" });

        Assert.Multiple(
            () => Assert.Equal(3, L(json, "n_com_data")),
            () => Assert.Equal(1, L(json, "n_finalizada_sem_data")),
            () => Assert.Equal(2, L(json, "n_abertas_ou_em_andamento")),
            () => Assert.Equal(1, L(json, "n_canceladas")),
            () => Assert.All(new[] { "media_dias", "p50_dias", "p90_dias", "p99_dias", "max_dias" },
                nome => Assert.Equal(JsonValueKind.Null, json.GetProperty(nome).ValueKind)),
            () => Assert.Equal(6, Limitacoes(json).Length),
            () => Assert.StartsWith("O distrito está ausente em 11 linhas", Limitacoes(json).ElementAtOrDefault(5) ?? ""));
    }

    [Theory]
    [InlineData("status", "xyz", "Valor desconhecido para 'status': 'xyz'. Valores válidos mais próximos: 'Finalizada'.")]
    [InlineData("orgao", "", "'orgao' não pode ser vazio.")]
    [InlineData("data_abertura_de", "01/02/2025", "data_abertura_de deve estar no formato yyyy-MM-dd (por exemplo, 2025-02-01).")]
    public async Task Entrada_invalida_vira_IsError_com_mensagem_clara(string parametro, string valor, string mensagem)
    {
        Assert.Equal(Prefixo + mensagem, await Erro(new() { [parametro] = valor }));
    }

    [Fact]
    public async Task Intervalo_invertido_e_recusado()
    {
        Assert.Equal(
            Prefixo + "data_abertura_de não pode ser posterior a data_abertura_ate.",
            await Erro(new() { ["data_abertura_de"] = "2025-03-01", ["data_abertura_ate"] = "2025-02-01" }));
    }

    [Theory]
    [InlineData("agrupar_por")]
    [InlineData("limite")]
    public async Task Parametros_de_contar_pedidos_sao_desconhecidos_aqui(string parametro)
    {
        Assert.StartsWith(Prefixo + $"Parâmetro desconhecido: '{parametro}'.", await Erro(new() { [parametro] = "mes" }));
    }
}
