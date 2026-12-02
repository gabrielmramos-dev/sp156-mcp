<p align="center">
  <img src="docs/assets/capa.png" alt="sp156-mcp: pergunte aos dados abertos do SP156 em linguagem natural, com as ressalvas junto" width="100%">
</p>

<p align="center">
  <a href="https://github.com/gabrielmramos-dev/sp156-mcp/actions/workflows/ci.yml"><img src="https://github.com/gabrielmramos-dev/sp156-mcp/actions/workflows/ci.yml/badge.svg" alt="CI"></a>
  <a href="https://github.com/gabrielmramos-dev/sp156-mcp/tags"><img src="https://img.shields.io/github/v/tag/gabrielmramos-dev/sp156-mcp?label=vers%C3%A3o&color=ff7a45" alt="Versão"></a>
  <img src="https://img.shields.io/badge/.NET-10-512bd4" alt=".NET 10">
  <a href="https://modelcontextprotocol.io"><img src="https://img.shields.io/badge/MCP-stdio-2ec4b6" alt="MCP stdio"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/c%C3%B3digo-MIT-blue" alt="Licença MIT"></a>
  <img src="https://img.shields.io/badge/dados-CC0-lightgrey" alt="Dados CC0">
</p>

<p align="center">
  <a href="#usar-com-um-cliente-mcp">Usar</a> ·
  <a href="#ferramentas">Ferramentas</a> ·
  <a href="#demonstração">Demonstração</a> ·
  <a href="#limitações-dos-dados">Limitações</a> ·
  <a href="docs/DATA.md">Sobre os dados</a> ·
  <a href="README.en.md">English</a>
</p>

# sp156-mcp

Servidor [MCP](https://modelcontextprotocol.io) **não oficial**, em C#, sobre os dados abertos do SP156 (Central de Atendimento da Prefeitura de São Paulo). Um assistente de IA, como o Claude, passa a responder perguntas sobre os pedidos da população e recebe junto os limites dos dados.

> **Este projeto não é oficial.** Não tem vínculo, afiliação nem endosso da Prefeitura de São Paulo nem da Prodam.

<p align="center">
  <img src="docs/assets/demo.gif" alt="Demonstração: perguntas sobre temas, meses, serviços e tempo até finalizar, com respostas reais do servidor" width="100%">
</p>

<p align="center"><sub>Respostas reais do servidor sobre o 1º trimestre de 2025. <a href="docs/assets/demo.mp4">Vídeo em alta resolução (MP4, 58 s)</a>.</sub></p>

## Estado

- **Marco 1: ingestão concluída.** Lê o XLSX do SP156 e grava os pedidos em um banco SQLite, sem nenhuma coluna de endereço ou coordenada. Há um comando de linha de comando (`ingerir`) para isso.
- **Marco 2: servidor MCP, concluído.** O servidor roda **localmente, por stdio**, abre o banco só para leitura e tem três ferramentas: `descrever_dataset`, `contar_pedidos` e `tempo_ate_finalizar`.
- **Não há servidor hospedado.** Cada pessoa gera o próprio `.db` e aponta o próprio cliente MCP para ele. Um servidor público (HTTP, controle de acesso, privacidade diante de consultas automatizadas) seria um marco futuro, com spec própria.

## O que faz

Permite que um assistente de IA responda perguntas agregadas sobre os pedidos feitos ao SP156 (quantos, de que tema, em que mês, quanto tempo até finalizar). Toda resposta traz as ressalvas dos dados no campo `limitacoes`. O servidor só devolve contagens e estatísticas, nunca linhas individuais.

## Requisitos

SDK do .NET na versão indicada em [`global.json`](global.json) (hoje 10.0.115, com `rollForward: latestFeature`). Ver o [ADR 0006](docs/decisions/0006-migrar-para-dotnet-10.md).

## Como obter o dado

Os dados vêm do portal de dados abertos da Prefeitura de São Paulo, no conjunto de dados do SP156: <https://dados.prefeitura.sp.gov.br/dataset/dados-do-sp156>. A página de [Dados Abertos – SP156](https://transparencia.prefeitura.sp.gov.br/dados-abertos-sp156/), do Portal da Transparência, descreve o conjunto e traz notas de esclarecimento. O arquivo usado para desenvolver e verificar este projeto é `arquivo-final-1-trim-25.xlsx` (1º trimestre de 2025). Estrutura, limitações e divergências em relação à documentação oficial: [docs/DATA.md](docs/DATA.md).

Dados reais **nunca** entram no git (`.gitignore`). A única planilha versionada é a fixture fictícia em `tests/.../Fixtures/`.

## Ingerir um arquivo

Lê a aba `Solicitações` (ou as variantes `Solicitação` e `Slicitações`, vistas em arquivos do portal) de um XLSX do SP156 e grava os pedidos em um banco SQLite:

```bash
dotnet run --project src/Sp156.Cli -- ingerir <arquivo.xlsx> <saida.db>
```

- O arquivo de saída **não pode existir**: o comando nunca sobrescreve nada. A gravação vai para `<saida.db>.tmp` e é renomeada só no fim, então uma falha não deixa um banco pela metade.
- Em caso de sucesso imprime `<N> pedidos gravados em <saida.db>` e termina com código `0`.
- Erro esperado (arquivo inexistente, destino já existente, coluna ou aba ausente, linha inválida, `.tmp` de uma gravação anterior): mensagem na saída de erro e código `1`.
- Arquivo corrompido ou que não é um XLSX: `Erro inesperado ao processar '<caminho>' (<TipoDaExceção>). O arquivo pode estar corrompido ou não ser um XLSX.` e código `1`, sem a mensagem da biblioteca e sem stack trace.
- O destino é checado antes de abrir o XLSX, então um destino já existente é o primeiro erro apontado.
- Argumentos errados: texto de uso na saída de erro e código `2`.
- As mensagens trazem só caminhos, nomes de coluna e número de linha, nunca o conteúdo das células. O esquema do banco está na [spec](docs/spec-m1-ingestao.md).

## Usar com um cliente MCP

1. Compile em Release:

   ```bash
   dotnet build -c Release
   ```

2. Gere o banco fora do repositório, por exemplo em `~/sp156/pedidos.db`. A ingestão do 1º trimestre de 2025 levou 8,19 s nesta máquina:

   ```bash
   mkdir -p ~/sp156
   dotnet src/Sp156.Cli/bin/Release/net10.0/Sp156.Cli.dll ingerir <arquivo.xlsx> ~/sp156/pedidos.db
   ```

   A pasta de destino precisa existir: o `ingerir` não a cria.

3. Configure o cliente para iniciar o servidor com **caminhos absolutos**. O banco vem de `--db` ou da variável `SP156_DB`; o argumento vence. Sem banco válido, o servidor termina com código `1` e a mensagem vai para o stderr.

   No Claude Code (o `--` separa as opções do `claude` das do servidor):

   ```bash
   claude mcp add sp156 -- dotnet /caminho/absoluto/sp156-mcp/src/Sp156.Mcp/bin/Release/net10.0/Sp156.Mcp.dll --db /caminho/absoluto/pedidos.db
   ```

   Em clientes configurados por JSON (por exemplo, o `claude_desktop_config.json` do Claude Desktop):

   ```json
   {
     "mcpServers": {
       "sp156": {
         "command": "dotnet",
         "args": [
           "/caminho/absoluto/sp156-mcp/src/Sp156.Mcp/bin/Release/net10.0/Sp156.Mcp.dll",
           "--db",
           "/caminho/absoluto/pedidos.db"
         ]
       }
     }
   }
   ```

Prefira iniciar pela DLL a usar `dotnet run`: a DLL não recompila a cada partida. Nos testes, `dotnet run` também manteve o stdout limpo, mesmo quando precisou recompilar.

O stdout é só do protocolo (JSON-RPC, uma mensagem por linha); os logs vão para o stderr. A primeira chamada de ferramenta lê o catálogo de valores do banco e levou cerca de 4,5 s no arquivo real; as seguintes levaram de 1 a 380 ms.

## Ferramentas

| Ferramenta | O que devolve |
|---|---|
| `descrever_dataset` | Total de linhas, período, contagem por status e por mês, valores distintos por coluna, linhas sem valor e as limitações dos dados. Sem parâmetros. |
| `contar_pedidos` | Total de pedidos com os filtros e, opcionalmente, os grupos de `agrupar_por` (uma das 8 colunas categóricas ou `mes`), até `limite` grupos (padrão 20, de 1 a 100). |
| `tempo_ate_finalizar` | Dias da abertura à finalização dos pedidos `Finalizada` com data: média, p50, p90, p99 e máximo, mais as contagens do que ficou de fora (abertas, canceladas, finalizadas sem data, duração negativa). |

- **Filtros** (`contar_pedidos` e `tempo_ate_finalizar`): `tema`, `assunto`, `servico`, `status`, `orgao`, `prefeitura_operacional`, `distrito`, `meio_comunicacao`, `data_abertura_de` e `data_abertura_ate` (`yyyy-MM-dd`, inclusive). Todos são opcionais e combinados com E. Os de texto casam sem diferenciar maiúsculas, acentos e espaços extras.
- **Valor desconhecido** num filtro vira erro, com até 5 sugestões do catálogo.
- **Parâmetro desconhecido** (por exemplo, `orgão` em vez de `orgao`) vira erro, com a lista dos parâmetros válidos. Ele não é ignorado.
- **Supressão:** grupos com menos de 5 pedidos são somados em `outros (agrupados)`, e o total é preservado. Valores com menos de 5 linhas não entram no catálogo, então filtrar por eles dá o mesmo erro de um valor inexistente. Com menos de 5 pedidos medidos, `tempo_ate_finalizar` devolve média, percentis e máximo como `null`. A supressão reduz a exposição de grupos pequenos, mas **não é garantia de anonimato**.

## Demonstração

Esta conversa foi feita com o servidor real (DLL em Release) sobre o `.db` do 1º trimestre de 2025, por JSON-RPC cru. Os números vêm dessa execução; o campo `limitacoes` foi omitido.

| Pergunta | Chamada | Resposta |
|---|---|---|
| O que tem no banco? | `descrever_dataset` | 742904 linhas, abertas de 2025-01-01 a 2025-03-31. Finalizada 715139, Aberto 23504, Cancelada 3948, Em Andamento 313. |
| Quais os temas com mais pedidos? | `contar_pedidos`, `agrupar_por: "tema"`, `limite: 5` | Cidadania e assistência social 198935, Rua e bairro 105023, Trânsito e Transporte 104857, Lixo e limpeza 79632, Cultura, esporte e lazer 46108. `outros (agrupados)` 2. 27 temas com 5 ou mais pedidos. |
| Lixo e limpeza por mês? | `contar_pedidos`, `tema: "lixo e limpeza"`, `agrupar_por: "mes"` | 2025-01: 26697, 2025-02: 27920, 2025-03: 25015. |
| Quanto tempo até finalizar Lixo e limpeza? | `tempo_ate_finalizar`, `tema: "Lixo e limpeza"` | 78434 pedidos medidos. Média 3,7 dias, p50 2, p90 5, p99 30, máximo 555. Fora da medida: 882 abertos ou em andamento, 280 cancelados, 36 finalizados sem data. |
| Filtro com erro de digitação | `contar_pedidos`, `tema: "Lixo e limpesa"` | Erro: `Valor desconhecido para 'tema': 'Lixo e limpesa'. Valores válidos mais próximos: 'Lixo e limpeza', ...` |

As 7 linhas do stdout dessa conversa eram todas mensagens JSON-RPC, e o processo terminou com código `0`.

## O que está garantido e como foi verificado

- **O banco não tem coluna de endereço nem de coordenadas** (Logradouro, Número, CEP, Latitude, Longitude e, nos arquivos de 2020 e 2024 que a têm, Bairro). Essas colunas não são mapeadas para o modelo nem gravadas ([ADR 0002](docs/decisions/0002-privacidade-sem-enderecos.md)). Verificado por teste do esquema (`PRAGMA table_info`).
- **Testes na fixture fictícia:** os bytes do `.db` gerado a partir dela não contêm o texto de endereço, os CEPs nem as coordenadas da fixture.
- **Amostra no arquivo real do 1º trimestre de 2025:** um teste (ignorado sem `SP156_XLSX`) monta uma amostra determinística de valores dessas cinco colunas e confere que nenhum aparece nos bytes do `.db` gerado. O teste detecta um valor plantado (verificado por mutação).
- **Totais no arquivo real:** 742.904 linhas e a contagem por status (`Finalizada` 715.139, `Aberto` 23.504, `Cancelada` 3.948, `Em Andamento` 313) batem com o que está em [docs/DATA.md](docs/DATA.md), no `.db` gerado.
- **Escrita segura:** o destino nunca é sobrescrito e uma falha não deixa `.tmp` nem `-journal` ao lado.

## O que NÃO está verificado

- **Outros trimestres e anos.** Tudo foi verificado em um único arquivo (1º trimestre de 2025): formato, colunas, valores e a amostra de privacidade.
- **O que a biblioteca de leitura decodifica em memória.** A proteção vale para o que é mapeado para o modelo e gravado no banco; o teste de amostra não diz nada sobre o que o Sylvan.Data.Excel lê na memória do processo.
- **A amostra de privacidade é uma amostra**, não uma verificação exaustiva: só valores com 7 ou mais caracteres e, no máximo, 200 por coluna. A cobertura para `Número` é praticamente nula (1 valor na amostra, porque quase todos os números de imóvel têm menos de 7 caracteres). **A proteção de `Número` vem do esquema** (a coluna não existe), não da amostra.
- A amostra só procura a forma UTF-8 exata dos valores.
- **Clientes MCP além do Claude Code.** O servidor foi testado com o cliente stdio do SDK, por JSON-RPC cru e no Claude Code 2.1.325 (2026-11-29), com a configuração acima: `/mcp` mostrou o `sp156` conectado com 3 ferramentas, e uma chamada a `contar_pedidos` (Lixo e limpeza por mês) devolveu os números da demonstração. Só essa ferramenta foi chamada pelo Claude Code. A configuração em JSON do Claude Desktop não foi testada.
- **Uso como servidor público.** O servidor só foi pensado para uso local. A supressão de grupos pequenos não impede que alguém compare consultas parecidas para deduzir um grupo pequeno.

## Limitações dos dados

- **Só 1 trimestre** (1º trimestre de 2025).
- **Os dados só registram solicitações feitas pela população.** Eles se referem exclusivamente às solicitações de serviços registradas pela população aos órgãos da Prefeitura. A Prefeitura pode executar um serviço sem ter recebido a solicitação correspondente (por exemplo, remover entulho que ninguém solicitou), então o volume de pedidos **não mede** a quantidade de serviços executados nem os problemas existentes na cidade. Fonte: nota de esclarecimento 3 da página [Dados Abertos – SP156](https://transparencia.prefeitura.sp.gov.br/dados-abertos-sp156/), consultada em 2026-11-12.
- **O status é um retrato de data desconhecida, não anterior a 2026-08-05 (data da última finalização no arquivo).** A data de extração não foi medida. Pedidos de janeiro a março de 2025 ainda abertos pelo menos 16 meses depois indicam que o tempo até finalizar tem **censura**: os pedidos ainda abertos não têm data de finalização para medir, então qualquer média de tempo até finalizar é viesada.
- **Sem deduplicação.** Os dados não têm ID de protocolo, a linha é a unidade e **56,47% das linhas (419.529 de 742.904) repetem outra linha idêntica** em todas as 10 colunas guardadas no banco: só 323.375 combinações são distintas. A contagem é de linhas registradas, não de problemas ou pessoas distintas ([ADR 0003](docs/decisions/0003-nao-deduplicar-linhas.md)).
- Distrito e Prefeitura Operacional estão vazios em cerca de metade das linhas.

## Estrutura

```
src/Sp156.Ingest/            leitura do XLSX e gravação em SQLite
src/Sp156.Cli/               linha de comando (comando `ingerir`)
src/Sp156.Mcp/               servidor MCP (stdio, banco só leitura, 3 ferramentas)
tests/Sp156.Ingest.Tests/    testes e fixture fictícia (ingestão e servidor)
tools/spike-xlsx/            medição descartável de bibliotecas (fora da solução)
docs/                        spec, dados, decisões (ADRs), diário de aprendizagem
```

## Desenvolvimento

```bash
dotnet build
dotnet test
```

Teste opcional contra o arquivo real (não versionado; ignorado quando a variável não existe):

```bash
SP156_XLSX=/caminho/arquivo-final-1-trim-25.xlsx dotnet test
```

Fluxo de trabalho: spec → testes vermelhos → implementação mínima. Ver [AGENTS.md](AGENTS.md) e [CONTRIBUTING.md](CONTRIBUTING.md).

## Licenças

- **Código:** [MIT](LICENSE).
- **Dados:** os dados do SP156 seguem a licença da fonte, **CC0 1.0 Universal**. A CC0 não resolve questões de dados pessoais: a conformidade com a LGPD deve ser validada por um advogado. Este projeto não afirma nada jurídico.
