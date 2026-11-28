using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Sp156.Ingest.Tests;

/// <summary>
/// O stdout do processo real só tem mensagens JSON-RPC (spec M2, §12b, pureza do stdout, e §15, verificação 1).
/// O cliente do SDK poderia ignorar lixo no stdout; aqui o stdout é lido cru, linha a linha.
/// </summary>
public sealed class PurezaDoStdoutTests : IDisposable
{
    private readonly string _pasta = Directory.CreateTempSubdirectory("sp156-stdout-").FullName;

    public void Dispose() => Directory.Delete(_pasta, recursive: true);

    /// <summary>Um servidor em processo próprio, falando JSON-RPC uma mensagem por linha.</summary>
    private sealed class Conversa : IDisposable
    {
        private readonly Process _processo;
        private readonly List<string> _stdout = [];
        private readonly List<string> _stderr = [];

        public Conversa(string db)
        {
            var inicio = new ProcessStartInfo("dotnet")
            {
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            };
            inicio.ArgumentList.Add(ProcessoRealTests.Dll());
            inicio.ArgumentList.Add("--db");
            inicio.ArgumentList.Add(db);
            inicio.Environment.Remove("SP156_DB");

            _processo = Process.Start(inicio)!;
            _processo.OutputDataReceived += (_, e) => { if (e.Data is not null) lock (_stdout) _stdout.Add(e.Data); };
            _processo.ErrorDataReceived += (_, e) => { if (e.Data is not null) lock (_stderr) _stderr.Add(e.Data); };
            _processo.BeginOutputReadLine();
            _processo.BeginErrorReadLine();
        }

        public void Enviar(string json) => _processo.StandardInput.WriteLine(json);

        public void Chamar(int id, string metodo, object parametros) =>
            Enviar(JsonSerializer.Serialize(new { jsonrpc = "2.0", id, method = metodo, @params = parametros }));

        /// <summary>Espera chegar no stdout uma linha com cada id; devolve false se o tempo acabar.</summary>
        public bool Esperar(params int[] ids)
        {
            var limite = DateTime.UtcNow.AddSeconds(30);
            while (DateTime.UtcNow < limite)
            {
                if (ids.All(id => Linhas().Any(l => l.Contains($"\"id\":{id}")))) return true;
                Thread.Sleep(50);
            }

            return false;
        }

        public IReadOnlyList<string> Linhas() { lock (_stdout) return [.. _stdout]; }

        public IReadOnlyList<string> Erros() { lock (_stderr) return [.. _stderr]; }

        /// <summary>Fecha o stdin e devolve o código de saída (ou null se o processo não encerrar).</summary>
        public int? Encerrar()
        {
            _processo.StandardInput.Close();
            if (!_processo.WaitForExit(30_000)) return null;
            _processo.WaitForExit(); // esvazia os eventos de saída
            return _processo.ExitCode;
        }

        public void Dispose()
        {
            if (!_processo.HasExited) _processo.Kill(entireProcessTree: true);
            _processo.Dispose();
        }
    }

    private static void Iniciar(Conversa conversa)
    {
        conversa.Chamar(1, "initialize", new
        {
            protocolVersion = "2025-11-25",
            capabilities = new { },
            clientInfo = new { name = "teste-pureza", version = "1.0" },
        });
        Assert.True(conversa.Esperar(1), "sem resposta ao initialize");
        conversa.Enviar("""{"jsonrpc":"2.0","method":"notifications/initialized"}""");
    }

    private static Dictionary<int, JsonObject> PorId(IEnumerable<JsonObject> mensagens) =>
        mensagens.Where(m => m["id"] is not null).ToDictionary(m => m["id"]!.GetValue<int>());

    /// <summary>Toda linha não vazia do stdout é um objeto JSON com "jsonrpc": "2.0", e não há mais nada.</summary>
    private static List<JsonObject> SoJsonRpc(IReadOnlyList<string> linhas)
    {
        var mensagens = new List<JsonObject>();
        foreach (var linha in linhas.Where(l => l.Trim().Length > 0))
        {
            JsonNode? no = null;
            var ehJson = true;
            try { no = JsonNode.Parse(linha); } catch (JsonException) { ehJson = false; }

            Assert.True(ehJson && no is JsonObject, $"linha do stdout que não é um objeto JSON: {linha}");
            var objeto = (JsonObject)no!;
            Assert.Equal("2.0", objeto["jsonrpc"]?.GetValue<string>());
            mensagens.Add(objeto);
        }

        return mensagens;
    }

    private static string Texto(JsonObject resposta) =>
        string.Join(" | ", resposta["result"]!["content"]!.AsArray().Select(b => b!["text"]?.GetValue<string>()));

    [Fact]
    public void Conversa_completa_so_escreve_json_rpc_no_stdout_e_sai_com_0()
    {
        var db = ProcessoRealTests.GravarFixture(_pasta);
        using var conversa = new Conversa(db);

        Iniciar(conversa);
        conversa.Chamar(2, "tools/list", new { });
        conversa.Chamar(3, "tools/call", new { name = "descrever_dataset", arguments = new { } });
        conversa.Chamar(4, "tools/call", new { name = "contar_pedidos", arguments = new { agrupar_por = "status" } });
        conversa.Chamar(5, "tools/call", new { name = "tempo_ate_finalizar", arguments = new { } });
        conversa.Chamar(6, "tools/call", new { name = "contar_pedidos", arguments = new { limite = 0 } });
        conversa.Chamar(7, "tools/call", new { name = "nao_existe", arguments = new { } });
        var responderam = conversa.Esperar(2, 3, 4, 5, 6, 7);
        var codigo = conversa.Encerrar();

        var mensagens = SoJsonRpc(conversa.Linhas());
        var respostas = PorId(mensagens);

        Assert.Multiple(
            () => Assert.True(responderam, "faltou resposta para algum id"),
            () => Assert.Equal(0, codigo),
            () => Assert.Equal(new[] { 1, 2, 3, 4, 5, 6, 7 }, respostas.Keys.Order()),
            () => Assert.Equal(3, respostas[2]["result"]!["tools"]!.AsArray().Count),
            () => Assert.Equal(30, respostas[3]["result"]!["structuredContent"]!["total_linhas"]!.GetValue<long>()),
            () => Assert.Equal(30, respostas[4]["result"]!["structuredContent"]!["total"]!.GetValue<long>()),
            () => Assert.Equal(26, respostas[5]["result"]!["structuredContent"]!["n_com_data"]!.GetValue<long>()),
            () => Assert.True(respostas[6]["result"]!["isError"]!.GetValue<bool>()),
            () => Assert.Contains("limite deve estar entre 1 e 100.", Texto(respostas[6])),
            () => Assert.NotNull(respostas[7]["error"]),
            () => Assert.Contains(conversa.Erros(), l => l.Contains("Application started")));
    }

    [Fact]
    public void Excecao_inesperada_no_sqlite_vira_erro_generico_e_o_stdout_continua_so_json_rpc()
    {
        // O banco só é aberto na primeira chamada de ferramenta: apagado depois da partida, a abertura falha no SQLite.
        var db = ProcessoRealTests.GravarFixture(_pasta);
        using var conversa = new Conversa(db);

        Iniciar(conversa);
        File.Delete(db);
        conversa.Chamar(2, "tools/call", new { name = "descrever_dataset", arguments = new { } });
        var respondeu = conversa.Esperar(2);
        var codigo = conversa.Encerrar();

        var respostas = PorId(SoJsonRpc(conversa.Linhas()));

        Assert.Multiple(
            () => Assert.True(respondeu, "sem resposta à chamada"),
            () => Assert.Equal(0, codigo),
            () => Assert.True(respostas[2]["result"]!["isError"]!.GetValue<bool>()),
            () => Assert.Equal("An error occurred invoking 'descrever_dataset'.", Texto(respostas[2])));
    }
}
