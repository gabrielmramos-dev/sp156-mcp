using Sp156.Mcp;

namespace Sp156.Ingest.Tests;

/// <summary>
/// <c>tempo_ate_finalizar</c> contra o arquivo real (opt-in, SP156_XLSX). Valores de referência da spec M2, §13:
/// do pandas e conferidos por SQL, exceto média, p99 e máximo de "Lixo e limpeza", que vieram só da verificação por SQL.
/// </summary>
[Collection(ColecaoDoArquivoReal.Nome)]
public sealed class TempoAteFinalizarArquivoRealTests(BancoDoArquivoReal banco)
{
    private FerramentaTempoAteFinalizar Ferramenta => new(banco.Configuracao, banco.Dados);

    [FactArquivoReal]
    public void Sem_filtros_bate_com_os_valores_de_referencia()
    {
        var t = Ferramenta.TempoAteFinalizarDias();

        Assert.Multiple(
            () => Assert.Equal(714648, t.NComData),
            () => Assert.Equal(0, t.NDuracaoNegativa),
            () => Assert.Equal(491, t.NFinalizadaSemData),
            () => Assert.Equal(23817, t.NAbertasOuEmAndamento),
            () => Assert.Equal(3948, t.NCanceladas),
            () => Assert.Equal(295672, t.NMesmoDia),
            () => Assert.Equal(18.6m, t.MediaDias),
            () => Assert.Equal(1, t.P50Dias),
            () => Assert.Equal(44, t.P90Dias),
            () => Assert.Equal(336, t.P99Dias),
            () => Assert.Equal(576, t.MaxDias),
            () => Assert.Equal(742904, t.NComData + t.NDuracaoNegativa + t.NFinalizadaSemData + t.NAbertasOuEmAndamento + t.NCanceladas));
    }

    [FactArquivoReal]
    public void Lixo_e_limpeza_bate_com_os_valores_de_referencia()
    {
        var t = Ferramenta.TempoAteFinalizarDias(tema: "Lixo e limpeza");

        Assert.Multiple(
            () => Assert.Equal(78434, t.NComData),
            () => Assert.Equal(19834, t.NMesmoDia),
            () => Assert.Equal(2, t.P50Dias),
            () => Assert.Equal(5, t.P90Dias),
            () => Assert.Equal(3.7m, t.MediaDias),
            () => Assert.Equal(30, t.P99Dias),
            () => Assert.Equal(555, t.MaxDias));
    }
}
