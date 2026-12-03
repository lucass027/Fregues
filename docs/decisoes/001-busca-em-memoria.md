# ADR 001 — Busca de produtos em memória em vez de `pg_trgm`

Data: 02/12/2026 · Status: aceita

## Contexto

O C1 previa buscar produtos com `pg_trgm` no PostgreSQL. O catálogo simulado tem 197 produtos, e o MVP também precisa rodar com SQLite (desenvolvimento e testes) e no eval, sem banco.

## Decisão

A busca roda em C# sobre o catálogo carregado em memória (`Fregues.Domain/BuscaProdutos.cs`):

- normaliza o texto (minúsculas, sem acentos e sem pontuação) e troca sinônimos de unidade (`litros` → `l`, `quilo` → `kg`);
- compara cada palavra da busca com nome, marca e apelidos do produto: igual (1,0), prefixo (0,9 / 0,85, cobrindo plurais) ou distância de Levenshtein para palavras de 5 letras ou mais (similaridade mínima 0,75);
- exige que 60% das palavras batam e dá bônus de 0,15 quando um apelido inteiro aparece na busca.

O cache é recarregado quando o lojista muda o estoque ou um pedido é gravado.

## Consequências

- O mesmo algoritmo roda na API, nos testes e no eval, e é coberto por testes unitários.
- Com milhares de produtos ou várias lojas, a busca deve voltar para o banco (`pg_trgm` ou `pgvector`).
