using Sp156.Mcp;

namespace Sp156.Ingest.Tests;

/// <summary>
/// O .db gerado do arquivo real (SP156_XLSX), compartilhado pelos testes opt-in do Marco 2 (spec M2, §12c): a
/// geração leva de 10 a 17 s e é feita uma vez por execução. É preguiçosa: o xUnit cria a fixture mesmo quando
/// todos os testes da coleção são ignorados, e sem a variável nada é lido.
/// </summary>
public sealed class BancoDoArquivoReal : IDisposable
{
    private readonly string _pasta = Directory.CreateTempSubdirectory("sp156-real-").FullName;
    private readonly Lazy<(ConfiguracaoDoServidor, DadosDoBanco)> _banco;

    public BancoDoArquivoReal() => _banco = new(() =>
    {
        var db = Path.Combine(_pasta, "pedidos.db");
        using (var xlsx = File.OpenRead(FactArquivoRealAttribute.Caminho!))
            GravadorSqlite.Gravar(LeitorSolicitacoes.Ler(xlsx), db);
        var configuracao = new ConfiguracaoDoServidor(db);
        return (configuracao, new DadosDoBanco(configuracao));
    });

    public ConfiguracaoDoServidor Configuracao => _banco.Value.Item1;

    /// <summary>Um só <see cref="DadosDoBanco"/>: o catálogo e as medidas também são lidos uma vez.</summary>
    public DadosDoBanco Dados => _banco.Value.Item2;

    public void Dispose() => Directory.Delete(_pasta, recursive: true);
}

[CollectionDefinition(Nome)]
public sealed class ColecaoDoArquivoReal : ICollectionFixture<BancoDoArquivoReal>
{
    public const string Nome = "Arquivo real (Marco 2)";
}
