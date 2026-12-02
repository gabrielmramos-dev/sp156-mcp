# Notas sobre os dados do SP156

Fonte: portal de dados abertos da Prefeitura de São Paulo, conjunto de dados do SP156: <https://dados.prefeitura.sp.gov.br/dataset/dados-do-sp156> (descrito na página [Dados Abertos – SP156](https://transparencia.prefeitura.sp.gov.br/dados-abertos-sp156/) do Portal da Transparência). Licença: **CC0 1.0 Universal** (dedicação ao domínio público). A CC0 não substitui a análise de dados pessoais: ver [ADR 0002](decisions/0002-privacidade-sem-enderecos.md).

Os números abaixo foram **medidos por inspeção** do arquivo `arquivo-final-1-trim-25.xlsx` (1º trimestre de 2025), em 2026-10-23. Valem para esse arquivo, não para a série inteira.

## Arquivo medido

- **Nome:** `arquivo-final-1-trim-25.xlsx` (1º trimestre de 2025, XLSX).
- **Tamanho:** 67.972.683 bytes.
- **SHA-256:** `cb61cd3eaa3e1a3f92fc6bbd7f2b5926408f4101ef60f9be38e8113062c35f8e`.
- **Data de modificação local:** 2026-10-23 18:41:47 (-03:00), segundo o `stat` da máquina de quem mediu. É a data de modificação **local**, não a data de publicação no portal; a data em que o arquivo foi baixado não foi registrada.

## Estrutura do arquivo

- Duas abas: `Solicitações` e `Satisfação`.
- Aba `Solicitações`, 15 colunas: Data de Abertura, Data de Finalização, Meio de Comunicação, Tema, Assunto, Serviço, Status, Órgão, Logradouro, Número, CEP, Latitude, Longitude, Prefeitura Operacional, Distrito.
- Aba `Satisfação`: as mesmas 15 colunas mais 4 perguntas da pesquisa. Só 883 linhas, todas `Finalizada`: amostra pequena e autosselecionada.
- **Sem ID de protocolo.**
- Formato interno: strings compartilhadas e datas como número serial. A aba `Solicitações` tem cerca de 518 MB de XML descompactado e 13 MB de strings compartilhadas.
- Tipos de célula nas 10 colunas usadas, medidos em 2026-11-12 percorrendo as 742.904 linhas: `Data de Abertura` é numérica em todas; `Data de Finalização` é numérica em 718.596 e texto (`''`) em 24.308; `Meio de Comunicação` tem 1 célula ausente; `Prefeitura Operacional` e `Distrito` têm célula **ausente** (não `''`) em 367.648 e 374.346 linhas; os demais textos são sempre texto. **Não há célula de erro, booleana nem de data** nessas colunas.

## Colunas que o projeto usa (10)

Data de Abertura, Data de Finalização, Meio de Comunicação, Tema, Assunto, Serviço, Status, Órgão, Prefeitura Operacional, Distrito.

**Descartadas na ingestão (6):** Logradouro, Número, CEP, Latitude, Longitude e `Bairro`, esta só nos arquivos que a têm (7 dos 27 trimestres de 2020 em diante; ver "Medição dos 27 trimestres"). Nenhuma é mapeada: a ingestão lê só as 10 colunas usadas, pelo nome do cabeçalho.

## Armadilhas confirmadas

| Achado | Consequência |
|---|---|
| A aba declara 1.048.576 linhas; só **742.904** têm dado | Contar linhas sem filtrar vazias dá o número errado |
| **56,47%** das linhas reais (419.529 de 742.904) repetem outra linha idêntica em todas as 10 colunas guardadas no banco (só 323.375 combinações distintas; 485.649 linhas, 65,37%, estão em grupos de 2 ou mais, contando a primeira) | A linha não é uma solicitação única; não deduplicar |
| `Data de Finalização` ausente vem como string vazia `''`, não como célula vazia: 24.308 linhas (23.504 `Aberto`, 313 `Em Andamento`, **491 `Finalizada`**) | Tratar `''` como nulo; 491 pedidos finalizados não têm data |
| `Meio de Comunicação` ausente em 1 linha real | O campo é anulável |
| Status: `Finalizada` 715.139, `Aberto` 23.504, `Cancelada` 3.948, `Em Andamento` 313 | Valores diferem da documentação oficial |
| Meio: CRM, PORTAL, MOBILE, INTEGRACAO, CHATBOT, RESOLUCAO | Diferem da documentação oficial |
| Status é um retrato de data desconhecida, não anterior a 2026-08-05 (data da última finalização no arquivo); a data de extração não foi medida | Pedidos de jan–mar/2025 ainda abertos pelo menos 16 meses depois: tempo até finalizar tem **censura** |
| Distrito e Prefeitura Operacional vazios em ~50% das linhas reais | Toda resposta por distrito deve informar quantas linhas ficaram sem distrito |
| Geografia depende do tema (Rua e bairro, Lixo e limpeza, Urgência ~100%; Cultura/esporte, Finanças, Saúde 0–2%) | Perguntas geográficas só valem para parte dos temas |
| Latitude/Longitude vêm como texto; há 2.517 linhas (0, 0) e ~2.570 fora de SP capital | (Irrelevante hoje: as colunas são descartadas) |
| Espaço duplo no meio do texto em 13 valores (2 em `Assunto`, 11 em `Serviço`); sem variação de acento nem de caixa em nenhuma coluna | O texto guardado recebe só NFC e trim; o espaço duplo é mantido. `TextoNormalizado.Chave` existe para busca. Normalização mais agressiva adiada por falta de evidência (1 trimestre medido) |

## Limitações

- **Os dados só registram solicitações feitas pela população.** Eles se referem exclusivamente às solicitações de serviços registradas pela população aos órgãos da Prefeitura. A Prefeitura pode executar um serviço sem ter recebido a solicitação correspondente (por exemplo, remover entulho que ninguém solicitou), então o volume de pedidos **não mede** a quantidade de serviços executados nem os problemas existentes na cidade. Fonte: nota de esclarecimento 3 da página [Dados Abertos – SP156](https://transparencia.prefeitura.sp.gov.br/dados-abertos-sp156/), consultada em 2026-11-12.
- Valem também as armadilhas acima: só 1 trimestre verificado, a linha não é uma solicitação única e o status é um retrato de data desconhecida, não anterior a 2026-08-05 (data da última finalização no arquivo).

## Divergências entre a documentação oficial e o arquivo real

A documentação (glossário e página do conjunto de dados) descreve colunas e valores que **não** coincidem com o arquivo: por exemplo, `Subprefeitura` (real: `Prefeitura Operacional`), status `Indeferido`/`Aberta` (inexistentes no arquivo) e ausência de latitude/longitude na aba `Solicitações` (existem). Regra do projeto: **validar pelo conteúdo do arquivo, não pela documentação.**

**Dicionário "SP156 2020 em diante" (atualizado em 10/08/2026, baixado em 2026-11-29; 16.972 bytes, SHA-256 `55b4218a8e402a6648eb33aa9d150cab59ab87122c1a303681b7b5b3e7135b2d`).** Confirma as divergências acima e acrescenta outras: lista 13 colunas na aba `Solicitações` (sem Latitude, Longitude e Bairro), chama a segunda aba de "Pesquisa de satisfação" (real: `Satisfação`), lista 5 status (Aberta, Em andamento, Indeferido, Cancelada, Finalizado) e 4 meios (PORTAL ONLINE, CENTRAL TELEFÔNICA, APLICATIVO, CHATBOT), e diz que os dados estão acessíveis desde 2015, embora o portal liste arquivos de 2012 a 2014. Dois trechos dele importam para mais de um trimestre: o **Órgão** é o do momento em que o relatório foi gerado e "pode haver variações entre relatórios", e o status é o da data de emissão do relatório.

## Outros arquivos medidos (M3-0, 2026-11-29)

Baixados do portal em 2026-11-29 e ingeridos com o `ingerir` do Marco 1 num `.db` temporário, apagado depois. Os números são dessa execução.

| | 1º TRI 2020 | 1º TRI 2025 | 3º TRI 2026 |
|---|---|---|---|
| Arquivo | `arquivo-final-1-trim.-2020.xlsx` | `arquivo-final-1-trim-25.xlsx` | `arquivo-final-3-trim-26.xlsx` |
| Tamanho (bytes) | 33.632.615 | 67.972.683 | 34.827.971 |
| SHA-256 | `106a80356fa27a35d7d555bca5a09079de69bcc75de34d3d786e2516b3ae2358` | `cb61cd3e…5f8e` (o mesmo de "Arquivo medido") | `d465c5c6ea14719d3ed033d013ebf779b62f966769e6044d9000d23a7baa23fb` |
| Colunas em `Solicitações` | 16: as 15 de sempre e **`Bairro`** (entre Logradouro e Número) | 15 | 15 |
| Linhas | 350.143 | 742.904 | 484.232 |
| Abertura | 2020-01-01 a 2020-03-31 | 2025-01-01 a 2025-03-31 | 2026-07-01 a 2026-09-30 |
| Última finalização | 2026-08-04 | 2026-08-05 | 2026-10-08 |
| Status | Finalizada 343.501, Aberto 4.263, Cancelada 2.207, Em Andamento 172 | Finalizada 715.139, Aberto 23.504, Cancelada 3.948, Em Andamento 313 | Finalizada 396.501, Aberto 79.926, Em Andamento 6.473, Cancelada 1.331, **Em Aprovação 1** |
| Finalizada sem data | 81 | 491 | 3.975 |
| Linhas que repetem outra idêntica (10 colunas) | 38,67% | 56,47% | 43,98% |
| Sem prefeitura / sem distrito | 100.240 / 87.302 | 367.648 / 374.346 | 181.641 / 181.309 |
| Valores distintos de tema / assunto / serviço / órgão / prefeitura / distrito | 26 / 147 / 493 / 336 / 36 / 96 | 28 / 204 / 707 / 517 / 38 / 96 (spec M2, §13, conferido pelo teste opt-in) | 28 / 200 / 684 / 1.372 / 36 / 190 |

- **O 1º TRI 2025 do portal é o mesmo arquivo já medido** (SHA-256 idêntico). A republicação de 2026-08-10 não o mudou; se houve retificação, o arquivo medido já é a versão retificada.
- **`Bairro` existe no 1º TRI 2020** e não está entre as colunas de endereço do ADR 0002. Não foi gravada: a ingestão mapeia pelo nome do cabeçalho e o esquema tem só as 10 colunas.
- **Distrito como código numérico no 3º TRI 2026:** além dos 96 nomes, 94 valores numéricos (`80`, `35`, `71`...) em 1.331 linhas. Não se sabe a que tabela de códigos se referem.
- **Prefeituras renomeadas entre 2020 e 2026:** `PERUS` (2.129 linhas em 2020) e `PERUS-ANHANGUERA` (2.327 em 2026); `CASA VERDE-CACHOEIRINHA` e `CASA VERDE-LIMAO-CACHOEIRINHA`; `M'BOI MIRIM` e `M BOI MIRIM`. Há também um órgão como prefeitura: `Departamento de Aguas e Energia Eletrica` (1 linha, 2020) e `Departamento de Estradas de Rodagem` (7 linhas, 2026).
- **Temas que mudam:** em 2020 coexistem `Obras e imóveis` e `Obras, imóveis e habitação`, e aparecem `Serviços descontinuados`, `Baixas Temperaturas` e `Serviço funerário`; em 2026 aparecem `Descomplica São Miguel`, `Ouvidoria SUS` e `Procon Cidade de São Paulo`, entre outros.
- **Linhas de teste nos dados publicados:** tema `tema001 - teste` (129 linhas em 2020, 184 em 2026) e `Teste Técnico Metasix` (1 linha em 2026).
- **Órgão:** 1.372 valores no 3º TRI 2026 (604 com menos de 5 linhas), muitos com nome longo de unidade da Ouvidoria SUS, contra 336 em 2020.
- **Cada arquivo é um retrato de uma data diferente:** a última finalização vai de 2026-08-04 a 2026-10-08. Num banco com vários trimestres, o status (e o órgão) não são de uma data única.
- **A censura cresce nos trimestres recentes:** `Aberto` é 1,2% das linhas no 1º TRI 2020 e 16,5% no 3º TRI 2026.


**Período coberto.** A página [Dados Abertos – SP156](https://transparencia.prefeitura.sp.gov.br/dados-abertos-sp156/) do Portal da Transparência diz que os relatórios cobrem de 01/01/2012 a 31/03/2023, mas isso está **desatualizado**. A página do conjunto de dados (https://dados.prefeitura.sp.gov.br/dataset/dados-do-sp156), consultada em 2026-11-12, lista arquivos semestrais de 2012 a 2014 e trimestrais de 2015 ao 3º trimestre de 2026, com um CSV e um XLSX para cada trimestre, e diz que os relatórios cobrem de 1º de janeiro de 2012 a 30 de setembro de 2026. O texto dessa página afirma que "os relatórios mais recentes foram extraídos em 19 de outubro de 2026" e que os conjuntos são republicados periodicamente para atualizar o campo de status. A tabela de metadados da mesma página mostrava "Última Atualização: 12 de Novembro de 2026, 15:29 (UTC)".

## Medição dos 27 trimestres de 2020 em diante (M3-1, 2026-11-29)

Os 27 XLSX de 2020 ao 3º TRI 2026, baixados do portal em 2026-11-29 (1,1 GB; o tamanho de cada um bate com o do portal), passaram pelo `ingerir` do Marco 1 (build Release), um `.db` por arquivo, todos apagados depois. O 2º TRI 2021 aparece duas vezes no portal (um recurso marcado como CSV aponta para um XLSX do mesmo tamanho); só o recurso XLSX foi usado. Os tempos são desta máquina e variam: o 1º TRI 2025 levou 14,46 s aqui e 8,19 s na M2-7.

| Trimestre | Arquivo | Linhas | Abertura | Última finalização | Aberto | Ingestão | `.db` | Observação |
|---|---|---|---|---|---|---|---|---|
| 1º 2020 | `arquivo-final-1-trim.-2020.xlsx` | 350.143 | 2020-01-01 a 2020-03-31 | 2026-08-04 | 4.263 | 6,6 s | 67 MB | tem `Bairro` |
| 2º 2020 | `arquivo-final-2-trim.-2020.xlsx` | 317.374 | 2020-04-01 a 2020-06-30 | 2026-08-04 | 3.053 | 6,03 s | 68 MB | tem `Bairro`; 1 duração negativa |
| 3º 2020 | `arquivo-final-3-trim.-2020.xlsx` | | | | | 0,13 s | | **falhou:** Aba 'Solicitações' não encontrada; aba `Solicitação` |
| 4º 2020 | `arquivo-final-4-trim.-2020.xlsx` | 1.048.575 | 2020-10-22 a 2020-12-31 | 2026-08-04 | 3.150 | 13,02 s | 197 MB | tem `Bairro`; **no limite de linhas do XLSX**; abertura começa em 2020-10-22 |
| 1º 2021 | `arquivo-final-1-trim.-2021.xlsx` | | | | | 0,14 s | | **falhou:** Aba 'Solicitações' não encontrada; aba `Solicitação` |
| 2º 2021 | `arquivo-final-2-trim.-2021.xlsx` | 912.273 | 2021-04-01 a 2021-06-30 | 2026-08-04 | 5.503 | 13,67 s | 175 MB |  |
| 3º 2021 | `arquivo-final-3-trim.-2021.xlsx` | 528.898 | 2021-07-01 a 2021-09-30 | 2026-08-04 | 6.489 | 7,42 s | 97 MB |  |
| 4º 2021 | `arquivo-final-4-trim.-2021.xlsx` | | | | | 0,22 s | | **falhou:** Aba 'Solicitações' não encontrada; aba `Slicitações` |
| 1º 2022 | `arquivo-final-1-trim.-2022.xlsx` | 540.555 | 2022-01-01 a 2022-03-31 | 2026-08-05 | 7.733 | 10,1 s | 100 MB |  |
| 2º 2022 | `arquivo-final-2-trim.-2022.xlsx` | 455.392 | 2022-04-01 a 2022-06-30 | 2026-08-05 | 7.250 | 7,23 s | 85 MB |  |
| 3º 2022 | `arquivo-final-3-trim.-2022.xlsx` | 448.494 | 2022-07-01 a 2022-09-30 | 2026-08-05 | 8.742 | 7,38 s | 85 MB |  |
| 4º 2022 | `arquivo-final-4-trim.-2022.xlsx` | 440.469 | 2022-10-01 a 2022-12-31 | 2026-08-05 | 8.784 | 7,5 s | 85 MB | status `Em Aprovação` 2 |
| 1º 2023 | `arquivo-final-1-trim.-2023.xlsx` | 600.075 | 2023-01-01 a 2023-03-31 | 2026-08-05 | 9.606 | 10,24 s | 114 MB | status `Em Aprovação` 4 |
| 2º 2023 | `arquivo-final-2-trim.-2023.xlsx` | 516.512 | 2023-04-01 a 2023-06-30 | 2026-08-05 | 11.733 | 8,02 s | 99 MB |  |
| 3º 2023 | `arquivo-final-3-trim.-2023.xlsx` | 508.765 | 2023-07-01 a 2023-09-30 | 2026-08-05 | 14.660 | 8,3 s | 97 MB |  |
| 4º 2023 | `arquivo-final-4-trim.-2023.xlsx` | 503.341 | 2023-10-01 a 2023-12-31 | 2026-08-05 | 13.820 | 8,28 s | 96 MB |  |
| 1º 2024 | `arquivo-final-1-trim.-2024.xlsx` | 611.565 | 2024-01-01 a 2024-03-31 | 2026-08-06 | 19.329 | 10,32 s | 119 MB | tem `Bairro` |
| 2º 2024 | `arquivo-final-2-trim.-2024.xlsx` | | | | | 0,24 s | | **falhou:** Colunas obrigatórias ausentes: Serviço. Cabeçalhos encontrados: 15; tem `Bairro` |
| 3º 2024 | `arquivo-final-3-trim.-2024.xlsx` | 466.543 | 2024-07-01 a 2024-09-30 | 2026-08-10 | 23.342 | 7,18 s | 91 MB | tem `Bairro` |
| 4º 2024 | `arquivo-final-4-trim.-2024.xlsx` | 576.794 | 2024-10-01 a 2024-12-31 | 2026-08-10 | 19.784 | 8,61 s | 110 MB | tem `Bairro` |
| 1º 2025 | `arquivo-final-1-trim-25.xlsx` | 742.904 | 2025-01-01 a 2025-03-31 | 2026-08-05 | 23.504 | 14,46 s | 140 MB |  |
| 2º 2025 | `arquivo-final-2-trim-25.xlsx` | 589.980 | 2025-04-01 a 2025-06-30 | 2026-08-07 | 27.012 | 9,29 s | 112 MB | 1 linhas com distrito numérico |
| 3º 2025 | `arquivo-final-3-trim-25.xlsx` | 501.685 | 2025-07-01 a 2025-09-30 | 2026-08-07 | 27.066 | 8,13 s | 97 MB | 52 linhas com distrito numérico |
| 4º 2025 | `arquivo-final-4-trim-25.xlsx` | | | | | 2,29 s | | **falhou:** Linha 85021: a coluna obrigatória 'Tema' está vazia. |
| 1º 2026 | `arquivo-final-1-trim-26.xlsx` | 577.989 | 2026-01-01 a 2026-03-31 | 2026-08-06 | 50.774 | 10,08 s | 113 MB | 1.247 linhas com distrito numérico |
| 2º 2026 | `arquivo-final-2-trim-26.xlsx` | 463.686 | 2026-04-01 a 2026-06-30 | 2026-08-06 | 61.300 | 8,39 s | 91 MB | 1.250 linhas com distrito numérico |
| 3º 2026 | `arquivo-final-3-trim-26.xlsx` | 484.232 | 2026-07-01 a 2026-09-30 | 2026-10-08 | 79.926 | 7,51 s | 93 MB | 1.331 linhas com distrito numérico; status `Em Aprovação` 1 |

**Resultado:** 22 arquivos ingeridos, com 12.186.244 linhas; 5 falharam no `ingerir` atual. Os 22 `.db` somam 2.330.865.664 bytes, e a ingestão dos 27 levou 200,8 s no total.

- **Nome da aba varia:** `Solicitação` (3º TRI 2020 e 1º TRI 2021) e `Slicitações` (4º TRI 2021), em vez de `Solicitações`.
- **1º TRI 2021 tem colunas desalinhadas** (medido em 2026-12-02, depois de a M3-3a aceitar a aba `Solicitação`): das 1.015.713 linhas de dado, 740.288 (a partir da linha 275.427 da planilha) trazem texto em `Data de Abertura` e `Data de Finalização`, e esse texto são valores de outras colunas, como nomes de órgão. O `ingerir` para na linha 275.427 com "a coluna 'Data de Abertura' não tem uma data válida". Não se investigou o deslocamento além disso; o CSV do trimestre não foi aberto.
- **2º TRI 2024 não tem a coluna `Serviço`** no XLSX (15 colunas, com `Bairro`). O CSV do mesmo trimestre não foi aberto.
- **4º TRI 2020 está truncado no limite do XLSX:** 1.048.575 linhas de dado (1.048.576 com o cabeçalho), e a abertura começa em 2020-10-22, não em 2020-10-01. O CSV do mesmo trimestre tem 225.793.718 bytes, o maior entre os CSV de 2020 em diante listados no portal; pode ter o trimestre inteiro, mas **não** foi aberto.
- **4º TRI 2025 tem 4 linhas sem `Tema`** (a primeira na linha 85.021 da planilha), que o `ingerir` recusa como coluna obrigatória vazia.
- **`Bairro`** aparece em 7 arquivos: 1º, 2º e 4º TRI 2020 e 1º a 4º TRI 2024. Nunca é gravada.
- **Distrito numérico** aparece a partir do 2º TRI 2025 (1 linha) e cresce até 1.331 linhas no 3º TRI 2026: 3.881 linhas nos 22 arquivos.
- **Temas de teste** nos 22 arquivos: `tema001 - teste` 4.020, `Teste Técnico Metasix` 28, `TESTE SEI` 18, `Teste permissionamento do órgão` 15 e `teste` 6, num total de 4.087 linhas.
- **Status e meios novos:** `Em Aprovação` (7 linhas no total) e o meio `EMAIL` (5 linhas).
- **Valores distintos no conjunto dos 22:** 41 temas, 41 prefeituras, 191 distritos e 1.780 órgãos.

**Banco combinado de medição.** As linhas dos 22 `.db` foram copiadas, sem mudar o esquema, para um único `.db` de 2.344.501.248 bytes e 12.186.244 linhas (13,1 s). O servidor do Marco 2 (DLL Release) respondeu às mesmas chamadas da demonstração do README, com o stdout só com JSON-RPC:

| Chamada | Tempo |
|---|---|
| `descrever_dataset` (1ª chamada: carrega o catálogo e as medidas) | **139.609 ms** |
| `contar_pedidos`, `agrupar_por: "tema"`, `limite: 5` | 15.084 ms |
| `contar_pedidos`, `tema: "lixo e limpeza"`, `agrupar_por: "mes"` | 6.797 ms |
| `tempo_ate_finalizar`, `tema: "Lixo e limpeza"` | 6.924 ms |
| `contar_pedidos` com tema desconhecido (erro do catálogo) | 39 ms |

O banco tinha acabado de ser escrito, então provavelmente estava no cache de disco do sistema; com o cache frio, os tempos podem ser maiores (não medido).

## CSV do 2º TRI 2024 e do 1º TRI 2021 (medidos em 2026-12-02)

Baixados do portal em 2026-12-02 para ver se o CSV supre o defeito do XLSX do mesmo trimestre. Medidos com o módulo `csv` do Python, sem gravar banco e sem mostrar conteúdo de célula além de datas, status e meios.

| | 2º TRI 2024 | 1º TRI 2021 |
|---|---|---|
| Arquivo | `arquivo-final-2-trim.-2024.csv` | `arquivo-final-1-trim.-2021.csv` |
| Tamanho (bytes) | 114.486.772 (o portal declara 85.054.933) | 191.260.260 |
| SHA-256 | `907f2186739208af52b413681163fd6cdce6302212511df5ac4937e8ad73393e` | `73b0f28cf7c2e9bf7304bfd585526f3d9c0825a743766677429f827a901689af` |
| Codificação e separador | Windows-1252, vírgula, CRLF | Windows-1252, ponto e vírgula, CRLF |
| Colunas | 16, **com `Serviço`** e com `Bairro` | 15 |
| Registros | 511.780 | 1.015.713 |
| Abertura | 2024-04-01 a 2024-06-30, todas as datas válidas (`dd/MM/yyyy`) | só 275.425 registros têm data válida, todos de 2021-01-01 a 2021-01-31 |
| Status | Finalizada 493.020, Aberto 15.494, Cancelada 2.892, Em Andamento 374 | nos alinhados: Finalizada 273.101, Aberto 1.526, Cancelada 794, Em Andamento 4 |

- **2º TRI 2024: o CSV tem o trimestre inteiro e a coluna `Serviço`** (nenhum serviço vazio). Mas 135.574 registros (26%) vêm inteiros entre aspas, como um campo só, com aspas internas; um segundo parse desse campo devolve as 16 colunas. A `Data de Finalização` ausente vem como `-`. O XLSX do mesmo trimestre declara `A1:O511780`, ou seja, 511.779 linhas de dado, uma a menos que os 511.780 registros do CSV; a diferença não foi investigada.
- **1º TRI 2021: o CSV tem o mesmo desalinhamento do XLSX.** Os 275.425 primeiros registros estão alinhados (datas, status e meios válidos, todos de janeiro de 2021); a partir do registro da linha 275.427 do arquivo, nenhum está alinhado: a data de abertura traz o serviço, a de finalização traz o órgão, o status traz uma data, e o tema fica vazio em 740.288 registros. O defeito está na origem dos dados, não no formato XLSX.

## Verificado e ainda não verificado

**Verificado, só neste arquivo (1º trimestre de 2025):** a ingestão completa reproduz os totais acima (linhas, status, `Data de Finalização` nula, `Meio de Comunicação` nulo), e os tipos de célula das 10 colunas usadas são os descritos em "Estrutura do arquivo".

**Ainda não verificado:**

- Os demais trimestres e anos: formato, tamanho, mudanças de colunas e variação de acento, caixa ou espaços nos textos. Checar antes de qualquer normalização mais agressiva do dado guardado.
- **Os 27 trimestres de 2020 em diante foram medidos só pelos números da M3-1**; a verificação completa (tipos de célula, privacidade por amostra) só foi feita no 1º TRI 2025. Nada de 2012 a 2019 foi aberto.
- Os CSV do 4º TRI 2020 e do 2º TRI 2024, que poderiam suprir o trimestre truncado e a coluna `Serviço` ausente.
- **Os CSV não foram avaliados:** encoding, delimitador e consistência com o XLSX do mesmo trimestre.
- **Retificação nos trimestres de 2025.** A descrição do portal para os trimestres de 2025 (1º ao 4º) menciona que os dados foram "retificados agora, com..." (o texto foi lido truncado, sem o restante). Não se sabe o que foi retificado. O arquivo do 1º TRI 2025 baixado em 2026-11-29 é idêntico ao medido, então este já é a versão atual do portal.
- Quando sairá a próxima republicação: o portal diz que republica os conjuntos para atualizar o status. Em 2026-11-29, o arquivo do 1º TRI 2025 no portal ainda era o medido.
- A que se referem os códigos numéricos de distrito do 3º TRI 2026.
- Se, além do 4º TRI 2020, outro trimestre perdeu linhas por outro motivo. Só o 4º TRI 2020 bate no limite do XLSX; os demais ficam abaixo de 1 milhão de linhas.
- Comparabilidade entre o sistema de 2012–2014 e o de 2015 em diante.
- O que a biblioteca de leitura decodifica em memória das colunas de endereço (a proteção vale para o que é mapeado e gravado; ver ADR 0002).
- Cobertura da amostra de privacidade para `Número`: praticamente nula (1 valor com 7 ou mais caracteres). A proteção dessa coluna vem do esquema, que não a tem.
