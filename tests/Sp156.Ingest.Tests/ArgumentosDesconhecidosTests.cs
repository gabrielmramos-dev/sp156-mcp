using System.IO.Pipelines;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Sp156.Mcp;

namespace Sp156.Ingest.Tests;

/// <summary>
/// Parâmetro fora do esquema da ferramenta vira erro claro (spec M2, §15, decisão em aberto 0). Sem isso, o
/// SDK 2.4.0 ignora o parâmetro em silêncio (ver <see cref="ErrosDoSdkTests"/>) e a chamada roda sem o filtro.
/// </summary>
public class ArgumentosDesconhecidosTests
{
    private static async Task<(string Tipo, string Texto)> Chamar(string ferramenta, Dictionary<string, object?> argumentos)
    {
        Pipe clienteParaServidor = new(), servidorParaCliente = new();
        var builder = Host.CreateApplicationBuilder();
        builder.Logging.ClearProviders();
        ServidorMcp.Registrar(builder.Services, new ConfiguracaoDoServidor("/caminho/qualquer.db"))
            .WithTools<FerramentasDeTeste>()
            .ValidarArgumentos()
            .WithStreamServerTransport(clienteParaServidor.Reader.AsStream(), servidorParaCliente.Writer.AsStream());
        using var host = builder.Build();
        await host.StartAsync();
        var cliente = await McpClient.CreateAsync(
            new StreamClientTransport(clienteParaServidor.Writer.AsStream(), servidorParaCliente.Reader.AsStream()));
        try
        {
            var resultado = await cliente.CallToolAsync(ferramenta, argumentos);
            var texto = string.Join(" | ", resultado.Content.OfType<TextContentBlock>().Select(b => b.Text));
            return (resultado.IsError == true ? "IsError" : "ok", texto);
        }
        finally
        {
            await cliente.DisposeAsync();
            await host.StopAsync();
        }
    }

    [Fact]
    public async Task Parametro_desconhecido_vira_erro_que_cita_o_nome_e_os_validos()
    {
        var (tipo, texto) = await Chamar("eco", new() { ["obrigatorio"] = "a", ["orgão"] = "x" });

        Assert.Equal("IsError", tipo);
        Assert.Contains("Parâmetro desconhecido: 'orgão'. Parâmetros válidos: obrigatorio, limite.", texto);
    }

    [Fact]
    public async Task Varios_desconhecidos_aparecem_todos_em_ordem_ordinal()
    {
        var (tipo, texto) = await Chamar("eco", new() { ["obrigatorio"] = "a", ["zeta"] = 1, ["alfa"] = 2 });

        Assert.Equal("IsError", tipo);
        Assert.Contains("Parâmetros desconhecidos: 'alfa', 'zeta'. Parâmetros válidos: obrigatorio, limite.", texto);
    }

    [Fact]
    public async Task Ferramenta_sem_parametros_diz_que_nao_ha_validos()
    {
        var (tipo, texto) = await Chamar("descrever_dataset", new() { ["tema"] = "Lixo" });

        Assert.Equal("IsError", tipo);
        Assert.Contains("Parâmetro desconhecido: 'tema'. Parâmetros válidos: nenhum.", texto);
    }

    [Fact]
    public async Task Nome_longo_e_cortado_em_100_caracteres()
    {
        var nome = new string('x', 150);
        var (_, texto) = await Chamar("eco", new() { ["obrigatorio"] = "a", [nome] = 1 });

        Assert.Contains($"'{new string('x', 100)}'.", texto);
        Assert.DoesNotContain(new string('x', 101), texto);
    }

    [Fact]
    public async Task So_parametros_validos_continua_funcionando()
    {
        Assert.Equal(("ok", "a|3"), await Chamar("eco", new() { ["obrigatorio"] = "a", ["limite"] = 3 }));
    }
}
