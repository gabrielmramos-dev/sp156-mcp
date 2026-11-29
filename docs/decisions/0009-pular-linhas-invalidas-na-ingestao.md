---
status: accepted
date: 2026-11-29
---

# Pular linhas inválidas na ingestão, com contagem e aviso

## Contexto e problema

Até o Marco 2, a ingestão falha na primeira linha inválida (`LinhaInvalidaException`), por exemplo com uma coluna obrigatória vazia. Isso bastava para um único arquivo. No Marco 3, o banco junta os trimestres de 2020 em diante, e a medição da M3-1 (`DATA.md`) achou 4 linhas sem `Tema` no 4º TRI 2025 (a primeira na linha 85.021 da planilha, num arquivo de cerca de 500 mil linhas). Com a regra atual, o trimestre inteiro fica de fora por causa dessas 4 linhas.

## Opções consideradas

* Manter a regra atual: o trimestre não entra.
* Tornar `tema` anulável: muda o esquema, o catálogo, os filtros e os avisos de coluna, por causa de 4 linhas.
* Pular a linha inválida, contar quantas foram puladas por arquivo e avisar.

## Resultado da decisão

Pular a linha inválida, com contagem por arquivo na tabela `fontes` e aviso em `limitacoes` quando o recorte alcança um arquivo com linhas puladas (spec M3, decisão 16). As mensagens continuam sem conteúdo de célula: só arquivo, número da linha e nome da coluna.

Isso não contraria o [ADR 0003](0003-nao-deduplicar-linhas.md). Aquele ADR proíbe apagar linhas válidas por serem iguais a outras. Este trata só de linhas que violam o esquema, e nenhuma delas some sem registro.

### Consequências

* Bom: um defeito em poucas linhas não tira um trimestre inteiro do banco, e o esquema não muda.
* Ruim: o total do banco fica menor que o da planilha. A diferença é exata e fica visível em `fontes` e em `limitacoes`.
* Ruim: um arquivo muito defeituoso entraria quase vazio. Um limite de linhas puladas, acima do qual a ingestão falha, fica para a spec da tarefa que implementar esta decisão.

### Confirmação

Teste com uma fixture que tenha linhas sem `Tema`: a ingestão não falha, as linhas válidas entram, `fontes` registra o número exato de linhas puladas e `limitacoes` traz o aviso.
