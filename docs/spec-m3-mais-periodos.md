# Spec M3: Mais períodos no banco

> **Status: rascunho (tarefa M3-0), escrito em 2026-11-29.** Nada implementado. Decisões da §4 tomadas pelo autor em 2026-11-29: todas as propostas aprovadas, a 8 pela opção (a) e a 12 pela opção (b). Os números vêm da medição da M3-0, registrada em [`DATA.md`, "Outros arquivos medidos"](DATA.md).

## 1. Objetivo

Hoje o banco tem um único trimestre (1º TRI 2025). O Marco 3 quer um banco com **vários trimestres de 2020 em diante**, ingeridos dos XLSX do portal. Assim, o servidor do Marco 2 poderá responder perguntas de tendência e comparação, sempre com as ressalvas de cada período.

## 2. Escopo e fora de escopo

**Dentro do escopo (proposta)**

- Ingerir vários XLSX num único `.db`.
- Registrar no banco de que arquivo veio cada linha.
- Ajustar `limitacoes` e as ferramentas do Marco 2 onde vários períodos mudam a resposta.

**Fora de escopo (proposta)**

- 2012 a 2019: o dicionário é outro, e nenhum arquivo dessa época foi aberto.
- CSV.
- Hospedagem e distribuição: seriam o Marco 4, com spec própria.
- GeoSampa.
- Mapear nomes entre períodos (prefeituras e temas renomeados) sem uma fonte oficial.
- Atualização incremental do banco: ele é sempre reconstruído do zero.

## 3. O que a M3-0 mediu (resumo)

Foram medidos 3 dos 27 trimestres de 2020 em diante: o 1º TRI 2020, o 1º TRI 2025 e o 3º TRI 2026. Todos passaram pelo `ingerir` atual **sem erro**. Mesmo assim, há quebras entre eles:

1. **`Bairro`.** O 1º TRI 2020 tem essa coluna de endereço, e o ADR 0002 não a lista. Ela não é gravada.
2. **Distrito como código numérico.** O 3º TRI 2026 tem 94 valores numéricos de distrito, em 1.331 linhas.
3. **Prefeituras renomeadas.** Por exemplo, `PERUS` em 2020 e `PERUS-ANHANGUERA` em 2026.
4. **Temas que mudam.** Uns aparecem ou somem entre os períodos, e há linhas de teste (`tema001 - teste`).
5. **Status novo.** O 3º TRI 2026 tem `Em Aprovação` (1 linha). O dicionário cita ainda `Indeferido`, que não apareceu.
6. **Datas de extração diferentes.** A última finalização vai de 2026-08-04 a 2026-10-08, conforme o arquivo.
7. **Censura que cresce nos trimestres recentes.** `Aberto` é 1,2% em 2020 e 16,5% no 3º TRI 2026.
8. **Órgão.** Vai de 336 valores em 2020 para 1.372 em 2026. O dicionário diz que o órgão é o do momento do relatório.

## 4. Decisões

| # | Pergunta | Decisão |
|---|---|---|
| 1 | Que período entra? | 2020 em diante, todos os trimestres publicados (27 em 2026-11-29). Um único dicionário cobre esse período. |
| 2 | Como saber a origem de cada linha? | Uma tabela `fontes` (nome do arquivo, SHA-256, linhas, abertura mínima e máxima, última finalização) e uma coluna `id_fonte` em `pedidos`. Isso muda o esquema do Marco 1. |
| 3 | Como ingerir vários arquivos? | `ingerir` aceita vários XLSX (ou uma pasta) e grava tudo num `.db` novo, com a mesma garantia de hoje: `.tmp` e rename no fim. Sem modo de anexar a um banco existente. |
| 4 | E se dois arquivos cobrirem o mesmo período? | Recusar a ingestão quando os intervalos de abertura se sobrepõem, ou quando o mesmo SHA-256 aparece duas vezes. Sem deduplicar linhas (ADR 0003). |
| 5 | `Bairro` | Acrescentar `Bairro` ao ADR 0002, por uma nota datada, e ter um teste com uma fixture que tenha a coluna `Bairro` e prove que o valor não chega ao `.db`. |
| 6 | Distrito numérico | Guardar como veio, sem inventar um mapeamento. `descrever_dataset` e o aviso de distrito informam quantas linhas têm distrito só com dígitos. |
| 7 | Prefeituras e temas renomeados | Não mapear. Quando o filtro ou o agrupamento for por prefeitura ou tema e o recorte cobrir mais de um arquivo, `limitacoes` avisa que os nomes mudam entre períodos. |
| 8 | Linhas de teste (`tema001 - teste`, `Teste Técnico Metasix`) **Manter** (opção a), coerente com o ADR 0003. `descrever_dataset` informa quantas linhas têm tema de teste. Excluir na ingestão foi descartado: exigiria um ADR novo e uma lista fixa de temas de teste, que envelheceria. |
| 9 | Status fora dos 4 conhecidos | `tempo_ate_finalizar` hoje classifica Finalizada, Aberto, Em Andamento e Cancelada. Uma linha `Em Aprovação` não cai em nenhuma categoria, e a soma das categorias deixa de dar o total. Proposta: uma categoria `n_outros_status`, com a garantia de que a soma bate. |
| 10 | Texto de status em `limitacoes` | Com várias fontes: "O status é um retrato do momento de extração de cada arquivo, entre {menor última finalização} e {maior última finalização}." |
| 11 | Comparar tempo até finalizar entre períodos | Quando o recorte cobrir mais de um arquivo, `tempo_ate_finalizar` avisa que a censura difere entre os arquivos, com a parcela de não finalizados em cada um. |
| 12 | Desempenho | **Medido na M3-1** (`DATA.md`): os 22 trimestres que ingerem somam 12.186.244 linhas e 2,3 GB; no banco combinado, a 1ª chamada levou **139,6 s** e as consultas seguintes de 6,8 a 15,1 s. Com 742.904 linhas, a 1ª chamada levava cerca de 4,5 s. **Medir antes** (opção b): uma medição bruta dos 27 trimestres com o `ingerir` atual, um `.db` por arquivo e um banco combinado de medição, antes de mexer no esquema (tarefa M3-1). Índices criados na ingestão mudariam o Marco 1; o servidor continua só lendo. |

### Decisões novas, abertas pela M3-1 (aguardam o autor)

| # | Pergunta | Proposta (a confirmar) |
|---|---|---|
| 13 | Desempenho: 139,6 s na 1ª chamada | Calcular na ingestão o que hoje o servidor calcula na 1ª chamada (catálogo, contagens, duplicatas) e gravar em tabelas auxiliares do `.db`; criar índices nas colunas de filtro. O servidor continua só lendo. Muda o esquema do Marco 1. Medir de novo depois. |
| 14 | Nome da aba (`Solicitação`, `Slicitações`) | Aceitar a aba pela Chave do nome (sem acento e sem caixa) e por uma lista fechada de variantes vistas, registrando em `fontes` o nome real. Ou exigir o nome exato e deixar de fora os 3 trimestres. |
| 15 | 4º TRI 2020 truncado e 2º TRI 2024 sem `Serviço` | Opções: (a) deixar os 2 fora e dizer isso em `limitacoes`; (b) medir os 2 CSV e, se tiverem o trimestre inteiro e a coluna, ler CSV para esses 2 arquivos; (c) ingerir o 2º TRI 2024 com `servico` nulo, o que muda o esquema (`servico` hoje é obrigatório). |
| 16 | 4º TRI 2025 com 4 linhas sem `Tema` | Opções: (a) deixar o trimestre fora; (b) aceitar `tema` nulo nessas linhas, o que muda o esquema e o catálogo; (c) pular as linhas sem `Tema`, contadas em `fontes`. A (c) contraria o espírito do ADR 0003 (não perder linhas). |

## 5. Tarefas (proposta, cada uma com o teste que a prova)

| Tarefa | O quê | Prova |
|---|---|---|
| M3-1 | Medição bruta dos 27 trimestres (decisão 12): cabeçalhos, totais, status, tempo de ingestão, tamanho dos `.db` e, num banco combinado, tempo da 1ª chamada | Saída real registrada em `DATA.md`; nada estimado |
| M3-2 | `Bairro` no ADR 0002 e teste de privacidade com uma fixture de 16 colunas | O teste de bytes do `.db` não acha o valor de `Bairro` |
| M3-3 | Tabela `fontes`, `id_fonte` e ingestão de vários arquivos | Teste com 2 fixtures: total igual à soma, `fontes` correta, recusa de sobreposição e de SHA repetido |
| M3-4 | `n_outros_status` em `tempo_ate_finalizar` | Fixture com `Em Aprovação`: a soma das categorias bate com o total |
| M3-5 | `limitacoes` com várias fontes e contagem de linhas de teste (decisões 6, 7, 8, 10 e 11) | Testes de texto com 2 fontes e com 1 fonte (hoje) |
| M3-6 | Teste opt-in com os 27 trimestres pelo `ingerir` novo e decisão sobre índices com os números da M3-1 | Saída real registrada em `DATA.md` |
| M3-7 | README, demonstração (regenerar capa e vídeo), CHANGELOG e tag | Como na M2-7 |

## 6. Verificações pendentes

- Os outros 24 trimestres de 2020 em diante: cabeçalho, status e meios. Isso fica para a M3-1.
- A origem dos códigos numéricos de distrito.
- Se algum trimestre passa de 1.048.576 linhas, o limite do XLSX. Os 3 medidos ficam entre 350 mil e 743 mil linhas.
