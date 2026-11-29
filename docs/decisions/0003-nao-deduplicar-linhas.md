---
status: accepted
date: 2026-10-23
---

# Não deduplicar linhas do SP156

## Contexto e problema

No 1º trimestre de 2025, 56,47% das linhas reais (419.529 de 742.904) repetem outra linha idêntica em todas as 10 colunas guardadas no banco: só 323.375 combinações são distintas. Os dados não têm ID de protocolo, então linhas idênticas são indistinguíveis. Exemplo: 3.368 linhas iguais de "Triagem - Agendamento Atualização CadÚnico" no mesmo dia (2025-01-06).

> **Correção (2026-11-28, M2-5):** a versão anterior dizia 47,65%, valor cuja origem não foi verificada (provavelmente calculado sobre as 15 colunas do XLSX, com as 5 de endereço). O número acima foi medido no `.db` e é o mesmo que o servidor MCP devolve em `limitacoes`. O exemplo de 3.368 linhas foi conferido no `.db`. A decisão não muda.

> **Correção de redação (2026-11-29):** a frase dizia que as linhas "são idênticas a outra". Lida ao pé da letra, ela descreveria as 485.649 linhas (65,37%) que estão em grupos de 2 ou mais, contando a primeira de cada grupo. Os 56,47% são as linhas que **repetem** outra (total menos as 323.375 combinações distintas). O número e a decisão não mudam; o texto do servidor mudou junto (spec M2, decisão 27).

## Opções consideradas

* `DISTINCT` na ingestão
* Manter todas as linhas e tratar a linha como unidade de contagem

## Resultado da decisão

Manter todas as linhas. Sem ID, não há como saber se duas linhas iguais são o mesmo pedido ou pedidos distintos; deduplicar apagaria dados válidos. Toda resposta fala em "linhas/pedidos registrados", nunca em "pessoas" ou "problemas únicos".

### Consequências

* Bom: contagens batem com a fonte.
* Ruim: a métrica não mede problemas distintos. Isso deve constar nas respostas.

### Confirmação

Teste: a fixture tem 30 linhas reais com 3 duplicatas, e o leitor devolve 30.
