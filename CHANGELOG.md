# Changelog

Formato baseado em [Keep a Changelog](https://keepachangelog.com/pt-BR/1.1.0/).
As versões 0.1.0 e 0.2.0 existem como tags no GitHub; nenhum pacote nem release foi publicado.

## [Não lançado]

### Alterado
- Medição dos CSV do 2º TRI 2024 e do 1º TRI 2021 (`docs/DATA.md`): o do 2º TRI 2024 tem o trimestre inteiro e a coluna `Serviço`; o do 1º TRI 2021 tem o mesmo desalinhamento do XLSX. Spec M3: decisão 15 revista (o 2º TRI 2024 entra pelo CSV) e decisão 17 (do 1º TRI 2021, só janeiro); tarefas renumeradas, com o leitor de CSV como M3-4.
- Ingestão (M3-3a): a aba de solicitações é aceita por uma lista fechada de nomes, `Solicitações`, `Solicitação` e `Slicitações` (spec M3, decisão 14); outro nome dá erro que lista os aceitos. Com isso, o 3º TRI 2020 (356.524 linhas) e o 4º TRI 2021 (465.045) passam a ingerir. O 1º TRI 2021 continua falhando: 740.288 das suas 1.015.713 linhas têm colunas desalinhadas (registrado em `docs/DATA.md`).
- Capa, GIF e vídeo da demonstração em inglês (`docs/assets/*-en.*`), usados no `README.en.md`. Mesmos números; dados e mensagens do servidor em português, com tradução curta ao lado.
- `README.en.md`: tradução do README para o inglês, com link de idioma nos dois arquivos. Dados, nomes de ferramenta e mensagens do servidor continuam em português; se as versões divergirem, vale a em português.
- Demonstração em vídeo e GIF do README regenerados: a cena de ressalvas passa a usar o texto novo de duplicatas e diz que é um resumo, em texto próprio, das ressalvas e regras do servidor.
- Privacidade (M3-2): a coluna `Bairro`, presente em 7 arquivos de 2020 e 2024, entra no ADR 0002 com as outras colunas de endereço. Teste novo com uma planilha de 16 colunas prova que o valor de `Bairro` não chega ao `.db` (o teste falhou com uma mutação temporária que lia `Bairro`). Nenhuma mudança no código de ingestão.
- Spec M3: decisões 13 a 16 tomadas (catálogo e medidas calculados na ingestão, com índices; lista fechada de nomes de aba; 4º TRI 2020 incluído com aviso e 2º TRI 2024 fora; linhas inválidas puladas com contagem). ADR 0009 (pular linhas inválidas na ingestão).
- `limitacoes` (texto de duplicatas): "repetem outra linha idêntica" no lugar de "são idênticas a outra linha", com o número de combinações distintas (spec M2, decisão 27). A frase antiga, lida ao pé da letra, descreveria 65,37% das linhas, não 56,47%. README, `docs/DATA.md` e ADR 0003 corrigidos do mesmo jeito; o número não muda.
- Documentação (M3-0, medição para o Marco 3): `docs/DATA.md` ganha o dicionário "2020 em diante" e a seção "Outros arquivos medidos" (1º TRI 2020, 1º TRI 2025 e 3º TRI 2026: tamanho, SHA-256, colunas, totais, status e quebras entre períodos, como a coluna `Bairro` em 2020, distritos numéricos em 2026, prefeituras renomeadas e linhas de teste). O 1º TRI 2025 do portal é idêntico ao arquivo já medido.
- README: capa, demonstração em vídeo (`docs/assets/`), badges e navegação no topo. A capa e a demonstração citam números do 1º TRI 2025 e precisarão ser regeneradas quando o banco tiver mais trimestres.
- Documentação (M3-1, medição bruta dos 27 trimestres de 2020 em diante): `docs/DATA.md` ganha a tabela por trimestre e o banco combinado de medição. 22 arquivos ingerem com o `ingerir` atual (12.186.244 linhas, 2,3 GB) e 5 falham: nome de aba diferente em 3, sem a coluna `Serviço` no 2º TRI 2024 e linhas sem `Tema` no 4º TRI 2025. O 4º TRI 2020 está truncado no limite de linhas do XLSX. Com o banco combinado, a 1ª chamada do servidor levou 139,6 s.
- `docs/spec-m3-mais-periodos.md`: rascunho da spec do Marco 3: decisões 1 a 12 tomadas pelo autor (linhas de teste mantidas; medir antes de mudar o esquema) e decisões 13 a 16, abertas pela medição, aguardando o autor. Nada implementado.

## [0.2.0] - 2026-11-29

Marco 2: servidor MCP local, por stdio, com três ferramentas (`descrever_dataset`, `contar_pedidos` e `tempo_ate_finalizar`). Não há servidor hospedado.

### Alterado
- Documentação (`docs/DATA.md`): registro do arquivo medido (nome, tamanho, SHA-256 e data de modificação local), correção sobre o período coberto (a página da Transparência está desatualizada em relação ao portal de dados abertos) e novos itens em "ainda não verificado" (CSV, retificação de 2025, só o 1º TRI 2025 medido).
- Documentação: o status do arquivo medido passa a ser descrito como um retrato de data desconhecida, não anterior a 2026-08-05 (data da última finalização no arquivo), e não mais como um retrato de agosto/2026. A data de extração não foi medida. A frase sobre censura continua: pedidos ainda abertos não têm data de finalização, então qualquer média de tempo até finalizar é viesada.
- Projeto `src/Sp156.Mcp` (servidor MCP, Marco 2) criado com os pacotes `ModelContextProtocol` 2.4.0 (Apache-2.0) e `Microsoft.Extensions.Hosting` 10.0.15 (MIT). Sem componente nativo novo e sem vulnerabilidade no NuGet audit. Decisão no ADR 0008.
- `Sp156.Mcp` (M2-1, esqueleto do servidor): configuração do banco por `--db` ou `SP156_DB` (o argumento vence), banco aberto só para leitura, logs no stderr (o stdout fica para o protocolo) e código de saída `1` para configuração inválida. Ainda sem ferramentas.
- `Sp156.Mcp` (M2-2, camada de entrada, ainda sem ferramentas):
  - `Catalogo`: mapa da Chave para os valores originais das 8 colunas categóricas, só com valores de 5 ou mais linhas. `Resolver` recusa filtro vazio e valor desconhecido com `McpException`, sugerindo até 5 valores do catálogo pela distância de edição (um valor raro dá o mesmo erro de um inexistente).
  - `Validacao`: datas `yyyy-MM-dd` estritas, intervalo fechado, `limite` de 1 a 100 e `agrupar_por` (as 8 colunas e `mes`, aceitando a Chave do nome).
  - `Filtros`: cláusula `WHERE` só com parâmetros, filtros combinados com E.
  - `Supressao`: grupos com menos de 5 pedidos somados em uma linha `outros (agrupados)`, preservando o total.
  - Testes do SDK 2.4.0: `McpException` vira `IsError` com a mensagem; exceção inesperada, parâmetro obrigatório ausente e tipo errado viram `IsError` com mensagem genérica; parâmetro desconhecido é ignorado em silêncio.
  - Opt-in no arquivo real: 1.344 valores no catálogo, 256 de fora e 0 colisões.
- `Sp156.Mcp` (M2-3, primeira ferramenta: `descrever_dataset`):
  - `Limitacoes`: os 4 textos comuns da spec como constantes; período, última finalização, total e duplicatas (total menos as combinações distintas das 10 colunas) calculados do banco. Percentual com 2 casas, vírgula decimal e arredondamento para longe de zero; números sem separador de milhar.
  - `DescricaoDoDataset`: total, período, `por_status` (pedidos decrescente, empate pela ordem ordinal do .NET) e `por_mes` (cronológico), ambos com supressão; `valores_distintos` (todos os não nulos), `valores_no_catalogo` (só os de 5 ou mais linhas) e `linhas_sem_valor`. Uma varredura para distintos e nulos.
  - `DadosDoBanco`: catálogo e medidas lidos uma vez por processo, na primeira chamada que precisar deles (não na partida). O servidor sobe e lista as ferramentas sem abrir o banco.
  - `FerramentasDoDataset`: `descrever_dataset` com saída estruturada (`snake_case`), uma conexão somente leitura por chamada, registrada em `ServidorMcp.Registrar`. O teste "sem ferramentas" da M2-1 deu lugar a "anuncia `tools` e lista `descrever_dataset`".
  - Opt-in no arquivo real: todos os valores da §13 da spec M2 para `descrever_dataset` (742904 linhas, 56,47% de duplicatas, última finalização 2026-08-05).
- `Sp156.Mcp` (M2-4, ferramenta `contar_pedidos`):
  - `ValidarArgumentos()`: filtro de chamada de ferramenta do SDK que recusa parâmetros fora do esquema com `McpException` (`Parâmetro desconhecido: 'orgão'. Parâmetros válidos: ...`). O SDK 2.4.0 os ignorava em silêncio, e um filtro com o nome errado rodava a contagem sem ele. Ligado no `Programa`; fora de `ServidorMcp.Registrar` para os testes do SDK cru continuarem valendo.
  - `ContagemDePedidos`: total exato com os filtros, grupos ordenados (pedidos decrescente e valor; `mes` cronológico), supressão antes do `limite`, `outros (agrupados)` por último e fora do `limite`, `total_de_grupos` (grupos com 5 ou mais pedidos, antes do `limite`) e `sem_valor`.
  - Avisos em `limitacoes` para `prefeitura_operacional`, `distrito` e `meio_comunicacao` quando usados como filtro ou agrupamento, com os nulos do banco inteiro (guardados em `DadosDoBanco`).
  - `FerramentaContarPedidos`: 12 parâmetros, todos opcionais e anuláveis, com descrição; `limite` validado mesmo sem agrupamento. Sem agrupamento, `agrupar_por`, `grupos`, `total_de_grupos` e `sem_valor` saem como `null` (o SDK omitiria nulos, mas o esquema de saída os marca como obrigatórios).
  - Testes opt-in do Marco 2 compartilham um `.db` real por execução (fixture de coleção do xUnit, preguiçosa). Opt-in: `Lixo e limpeza` 79632 (26697, 27920 e 25015 por mês) e `outros (agrupados)` sem filtros de `servico` 332, `orgao` 179, `assunto` 57, `prefeitura_operacional` 3 e `tema` 2.
- `Sp156.Mcp` (M2-5, ferramenta `tempo_ate_finalizar`):
  - `EstatisticaDeDias`: média (1 casa, `decimal`, para longe de zero) e percentis nearest-rank (`k = (P * n + 99) / 100`) a partir do histograma de dias, sem expandir linhas.
  - `TempoAteFinalizar`: categorias (`n_com_data`, `n_duracao_negativa`, `n_finalizada_sem_data`, `n_abertas_ou_em_andamento`, `n_canceladas`, `n_mesmo_dia`) e histograma das Finalizada com data, com os mesmos filtros de `contar_pedidos`. Com menos de 5 medidos, média, percentis e máximo saem `null`; as contagens ficam exatas.
  - `limitacoes`: os 4 textos comuns, o aviso de censura da spec e os avisos de coluna.
  - `FerramentaTempoAteFinalizar`: os 10 filtros, opcionais e anuláveis, com as descrições compartilhadas com `contar_pedidos` (`DescricoesDosFiltros`).
  - Opt-in no arquivo real: todos os valores da §13 (sem filtros: 714648 medidos, média 18,6, p50 1, p90 44, p99 336, máx. 576; `Lixo e limpeza`: 78434, p50 2, p90 5).
- `Sp156.Mcp` (M2-6, testes com processo real stdio):
  - Funcional (`ProcessoRealTests`): o cliente stdio do SDK inicia `dotnet Sp156.Mcp.dll --db <fixture>`, lista as 3 ferramentas, chama `descrever_dataset` e vê `orgão` recusado, o que prova que o `Programa` liga `ValidarArgumentos()`. O log do host chega pelo stderr.
  - Pureza do stdout (`PurezaDoStdoutTests`): uma conversa JSON-RPC completa escrita no stdin, e o stdout lido cru; toda linha é um objeto JSON-RPC, há uma resposta por id e o processo sai com `0`. Um segundo cenário apaga o banco depois da partida: a exceção do SQLite vira o erro genérico do SDK e o stdout continua puro.
- `Sp156.Mcp` (M2-7, documentação e demonstração):
  - README: estado (Marco 2 concluído, só local), o que o servidor faz, como usar com um cliente MCP (DLL em Release, caminhos absolutos, `claude mcp add` e configuração em JSON), as três ferramentas, os filtros, a supressão e uma demonstração com números de uma execução real sobre o 1º trimestre de 2025.
  - Verificado no Claude Code 2.1.325: `/mcp` mostra o `sp156` conectado com 3 ferramentas e `contar_pedidos` devolve os números da demonstração. A configuração do Claude Desktop não foi testada.
  - `serverInfo.version` passa de `1.0.0.0` (padrão do assembly) para `0.2.0` (`<Version>` no projeto, impresso em três partes).

### Corrigido
- README, `docs/DATA.md` e ADR 0003: o percentual de linhas duplicadas passa de 47,65% (origem não verificada) para **56,47% (419.529 de 742.904)**, medido no `.db` sobre as 10 colunas guardadas, o mesmo valor que o servidor devolve em `limitacoes`. O exemplo de 3.368 linhas iguais do ADR 0003 foi conferido no `.db`.

## [0.1.0] - 2026-11-12

Marco 1: ingestão do SP156 para SQLite. Ainda não há servidor MCP.

### Adicionado
- `Sp156.Ingest`: leitura do XLSX (aba `Solicitações`) em streaming com Sylvan.Data.Excel, mapeando as colunas pelo nome do cabeçalho (NFC, comparação exata) e devolvendo `Pedido` com as 10 colunas usadas. Linhas em branco são ignoradas, linhas curtas completam as células ausentes com nulo, o serial do Excel vira `DateOnly` e `''` vira nulo nas colunas opcionais. Nenhuma coluna de endereço é mapeada (ADR 0002) e nada é deduplicado (ADR 0003).
- Erros de aba e cabeçalho na chamada de `Ler`; erros de linha (`LinhaInvalidaException`, com linha e coluna) na enumeração. As mensagens nunca trazem conteúdo de célula.
- Texto: NFC e trim em todos os textos do `Pedido` (o resto fica como veio) e `TextoNormalizado.Chave` para comparar e buscar (NFC, trim, espaços colapsados, sem acento, minúsculas), sem uso no dado guardado.
- `GravadorSqlite`: tabela `pedidos` (10 colunas, sem endereço, 4 `CHECK` nomeados, sem deduplicar). Escreve em `<caminho>.tmp` e renomeia no fim, sem tocar num destino existente e sem deixar `.tmp` ou `-journal` na falha.
- `Sp156.Cli`: comando `ingerir <arquivo.xlsx> <saida.db>`, com parsing manual e sem pacote novo. Códigos de saída: 0 sucesso, 1 erro, 2 uso incorreto. Checa o destino antes de abrir o XLSX e trata arquivo corrompido ou que não é XLSX sem imprimir a mensagem da biblioteca (o `Sp156.Ingest` marca internamente as `InvalidDataException` que ele mesmo lança).
- Testes: fixture fictícia; teste de fumaça com o arquivo real (`SP156_XLSX`, `Skipped` sem a variável) que confere os totais da spec; privacidade nos bytes do `.db` da fixture; privacidade por **amostra** no arquivo real do 1º trimestre de 2025 (não é prova exaustiva; ver ADR 0002); testes unitários do buscador de bytes (fronteira entre blocos, acentos).
- Link do conjunto de dados do SP156 no README e no `docs/DATA.md`, e a limitação de cobertura: os dados só registram solicitações feitas pela população, então o volume de pedidos não mede os serviços executados nem os problemas da cidade (fonte: página Dados Abertos – SP156 da Prefeitura).
- Documentação: spec do Marco 1, notas sobre os dados (`docs/DATA.md`) e ADRs 0001 a 0007. `tools/spike-xlsx/` guarda a medição das bibliotecas de XLSX, fora da solução.

### Alterado
- Migração de .NET 8 para .NET 10 (`net10.0`, SDK 10.0.115 em `global.json`, mesma política `rollForward: latestFeature`), pois o .NET 8 saiu de suporte em 10/11/2026. Decisão no ADR 0006.
- Dependências: Sylvan.Data.Excel 0.5.8 (ADR 0005) e `Microsoft.Data.Sqlite` 10.0.15 (MIT; traz o SQLite 3.53.3 nativo via `SQLitePCLRaw` 2.1.13, Apache-2.0; ADR 0007).
- `.gitignore` cobre `*.sqlite3` e os arquivos `-journal`, `-wal` e `-shm` do SQLite.

### Limitações conhecidas
- Verificado em um único arquivo (1º trimestre de 2025).
- Nada se afirma sobre o que a biblioteca de leitura decodifica em memória.
- A amostra de privacidade cobre `Número` quase nada (1 valor); a proteção dessa coluna vem do esquema.
