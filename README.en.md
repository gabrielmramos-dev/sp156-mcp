<p align="center">
  <img src="docs/assets/capa-en.png" alt="sp156-mcp: ask São Paulo's SP156 open data in plain language, with the caveats attached" width="100%">
</p>

<p align="center">
  <a href="https://github.com/gabrielmramos-dev/sp156-mcp/actions/workflows/ci.yml"><img src="https://github.com/gabrielmramos-dev/sp156-mcp/actions/workflows/ci.yml/badge.svg" alt="CI"></a>
  <a href="https://github.com/gabrielmramos-dev/sp156-mcp/tags"><img src="https://img.shields.io/github/v/tag/gabrielmramos-dev/sp156-mcp?label=version&color=ff7a45" alt="Version"></a>
  <img src="https://img.shields.io/badge/.NET-10-512bd4" alt=".NET 10">
  <a href="https://modelcontextprotocol.io"><img src="https://img.shields.io/badge/MCP-stdio-2ec4b6" alt="MCP stdio"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/code-MIT-blue" alt="MIT license"></a>
  <img src="https://img.shields.io/badge/data-CC0-lightgrey" alt="CC0 data">
</p>

<p align="center">
  <a href="#use-with-an-mcp-client">Use</a> ·
  <a href="#tools">Tools</a> ·
  <a href="#demo">Demo</a> ·
  <a href="#data-limitations">Limitations</a> ·
  <a href="docs/DATA.md">About the data (PT)</a> ·
  <a href="README.md">Português</a>
</p>

# sp156-mcp

An **unofficial** [MCP](https://modelcontextprotocol.io) server, written in C#, over the open data of SP156, the City of São Paulo's citizen service center (Brazil). It lets an AI assistant such as Claude answer questions about requests made by residents, and every answer comes with the limits of the data.

> **This project is not official.** It has no link to, affiliation with, or endorsement from the City of São Paulo or Prodam.

> **Language note.** The data, the tool names, the parameters and the server's messages are in Portuguese, as is the rest of the documentation (`docs/`). This file is an English translation of [README.md](README.md); if they differ, the Portuguese version is the reference.

<p align="center">
  <img src="docs/assets/demo-en.gif" alt="Demo: questions about themes, months, services and time to completion, with real server answers" width="100%">
</p>

<p align="center"><sub>Real server answers about Q1 2025; data values and server messages stay in Portuguese, with short translations. <a href="docs/assets/demo-en.mp4">High-resolution video (MP4, 58 s)</a>.</sub></p>

## Status

- **Milestone 1: ingestion, done.** Reads the SP156 XLSX file and writes the requests to a SQLite database, with no address or coordinate column. A command-line command (`ingerir`, "ingest") does this.
- **Milestone 2: MCP server, done.** The server runs **locally, over stdio**, opens the database read-only and has three tools: `descrever_dataset`, `contar_pedidos` and `tempo_ate_finalizar`.
- **There is no hosted server.** Each person builds their own `.db` and points their own MCP client at it. A public server (HTTP, access control, privacy against automated queries) would be a future milestone with its own spec.

## What it does

It lets an AI assistant answer aggregate questions about requests made to SP156: how many, on which theme, in which month, how long until completion. Every answer carries the data caveats in the `limitacoes` ("limitations") field. The server only returns counts and statistics, never individual rows.

## Requirements

The .NET SDK version set in [`global.json`](global.json) (currently 10.0.115, with `rollForward: latestFeature`). See [ADR 0006](docs/decisions/0006-migrar-para-dotnet-10.md).

## Getting the data

The data comes from the City of São Paulo open data portal, SP156 dataset: <https://dados.prefeitura.sp.gov.br/dataset/dados-do-sp156>. The [Dados Abertos – SP156](https://transparencia.prefeitura.sp.gov.br/dados-abertos-sp156/) page on the Transparency Portal describes the dataset and has clarification notes. The file used to develop and verify this project is `arquivo-final-1-trim-25.xlsx` (Q1 2025). Structure, limitations and differences from the official documentation: [docs/DATA.md](docs/DATA.md) (in Portuguese).

Real data **never** goes into git (`.gitignore`). The only spreadsheet in the repository is the fictitious fixture in `tests/.../Fixtures/`.

## Ingesting a file

Reads the `Solicitações` ("Requests") sheet, or the variants `Solicitação` and `Slicitações` seen in portal files, of an SP156 XLSX file and writes the requests to a SQLite database:

```bash
dotnet run --project src/Sp156.Cli -- ingerir <file.xlsx> <output.db>
```

- The output file **must not exist**: the command never overwrites anything. It writes to `<output.db>.tmp` and renames it only at the end, so a failure never leaves a half-written database.
- On success it prints `<N> pedidos gravados em <output.db>` ("N requests written to ...") and exits with code `0`.
- Expected errors (missing file, existing destination, missing column or sheet, invalid row, `.tmp` left by an earlier run): message on standard error and exit code `1`.
- Corrupt file or not an XLSX: `Erro inesperado ao processar '<path>' (<ExceptionType>). O arquivo pode estar corrompido ou não ser um XLSX.` and exit code `1`, without the library's message and without a stack trace.
- The destination is checked before the XLSX is opened, so an existing destination is the first error reported.
- Wrong arguments: usage text on standard error and exit code `2`.
- Messages only contain paths, column names and row numbers, never cell contents. The database schema is in the [Milestone 1 spec](docs/spec-m1-ingestao.md) (in Portuguese).

## Use with an MCP client

1. Build in Release:

   ```bash
   dotnet build -c Release
   ```

2. Build the database outside the repository, for example at `~/sp156/pedidos.db`. Ingesting Q1 2025 took 8.19 s on the development machine:

   ```bash
   mkdir -p ~/sp156
   dotnet src/Sp156.Cli/bin/Release/net10.0/Sp156.Cli.dll ingerir <file.xlsx> ~/sp156/pedidos.db
   ```

   The destination folder must exist: `ingerir` does not create it.

3. Configure the client to start the server with **absolute paths**. The database comes from `--db` or from the `SP156_DB` environment variable; the argument wins. Without a valid database, the server exits with code `1` and the message goes to stderr.

   In Claude Code (the `--` separates `claude`'s options from the server's):

   ```bash
   claude mcp add sp156 -- dotnet /absolute/path/sp156-mcp/src/Sp156.Mcp/bin/Release/net10.0/Sp156.Mcp.dll --db /absolute/path/pedidos.db
   ```

   In clients configured through JSON (for example, Claude Desktop's `claude_desktop_config.json`):

   ```json
   {
     "mcpServers": {
       "sp156": {
         "command": "dotnet",
         "args": [
           "/absolute/path/sp156-mcp/src/Sp156.Mcp/bin/Release/net10.0/Sp156.Mcp.dll",
           "--db",
           "/absolute/path/pedidos.db"
         ]
       }
     }
   }
   ```

Prefer starting the DLL over `dotnet run`: the DLL does not rebuild on every start. In tests, `dotnet run` also kept stdout clean, even when it had to rebuild.

stdout carries only the protocol (JSON-RPC, one message per line); logs go to stderr. The first tool call reads the database's catalog of values and took about 4.5 s on the real file; later calls took 1 to 380 ms.

## Tools

| Tool | Returns |
|---|---|
| `descrever_dataset` ("describe dataset") | Total rows, period, counts by status and by month, distinct values per column, rows with no value, and the data limitations. No parameters. |
| `contar_pedidos` ("count requests") | Total requests matching the filters and, optionally, the groups of `agrupar_por` ("group by": one of the 8 categorical columns or `mes`, month), up to `limite` ("limit") groups (default 20, from 1 to 100). |
| `tempo_ate_finalizar` ("time to completion") | Days from opening to completion for `Finalizada` ("Completed") requests that have a date: mean, p50, p90, p99 and maximum, plus counts of what was left out (open, cancelled, completed with no date, negative duration). |

- **Filters** (`contar_pedidos` and `tempo_ate_finalizar`): `tema` (theme), `assunto` (subject), `servico` (service), `status`, `orgao` (agency), `prefeitura_operacional` (borough office), `distrito` (district), `meio_comunicacao` (channel), `data_abertura_de` and `data_abertura_ate` (opening date from/to, `yyyy-MM-dd`, inclusive). All are optional and combined with AND. Text filters match regardless of case, accents and extra spaces. Filter values are the Portuguese values in the data.
- **An unknown value** in a filter is an error, with up to 5 suggestions from the catalog.
- **An unknown parameter** (for example, `orgão` instead of `orgao`) is an error, with the list of valid parameters. It is not silently ignored.
- **Suppression:** groups with fewer than 5 requests are added together into `outros (agrupados)` ("others (grouped)"), and the total is kept. Values with fewer than 5 rows are not in the catalog, so filtering by them gives the same error as a value that does not exist. With fewer than 5 measured requests, `tempo_ate_finalizar` returns the mean, percentiles and maximum as `null`. Suppression reduces the exposure of small groups, but it is **not a guarantee of anonymity**.

## Demo

This conversation ran against the real server (Release DLL) over the Q1 2025 `.db`, using raw JSON-RPC. The numbers come from that run; the `limitacoes` field is omitted.

| Question | Call | Answer |
|---|---|---|
| What is in the database? | `descrever_dataset` | 742904 rows, opened from 2025-01-01 to 2025-03-31. Finalizada 715139, Aberto 23504, Cancelada 3948, Em Andamento 313. |
| Which themes have the most requests? | `contar_pedidos`, `agrupar_por: "tema"`, `limite: 5` | Cidadania e assistência social 198935, Rua e bairro 105023, Trânsito e Transporte 104857, Lixo e limpeza 79632, Cultura, esporte e lazer 46108. `outros (agrupados)` 2. 27 themes with 5 or more requests. |
| "Lixo e limpeza" (waste and cleaning) by month? | `contar_pedidos`, `tema: "lixo e limpeza"`, `agrupar_por: "mes"` | 2025-01: 26697, 2025-02: 27920, 2025-03: 25015. |
| How long until "Lixo e limpeza" requests are completed? | `tempo_ate_finalizar`, `tema: "Lixo e limpeza"` | 78434 requests measured. Mean 3.7 days, p50 2, p90 5, p99 30, maximum 555. Left out: 882 open or in progress, 280 cancelled, 36 completed with no date. |
| Filter with a typo | `contar_pedidos`, `tema: "Lixo e limpesa"` | Error: `Valor desconhecido para 'tema': 'Lixo e limpesa'. Valores válidos mais próximos: 'Lixo e limpeza', ...` ("Unknown value for 'tema' ... Closest valid values: ...") |

All 7 stdout lines of that conversation were JSON-RPC messages, and the process exited with code `0`.

## What is guaranteed and how it was verified

- **The database has no address or coordinate column** (Logradouro, Número, CEP, Latitude, Longitude, that is street, number, postal code and coordinates, and, in the 2020 and 2024 files that have it, Bairro, the neighborhood). These columns are neither mapped to the model nor written ([ADR 0002](docs/decisions/0002-privacidade-sem-enderecos.md)). Verified by a schema test (`PRAGMA table_info`).
- **Tests on the fictitious fixture:** the bytes of the `.db` built from it do not contain the fixture's address text, postal codes or coordinates.
- **Sample on the real Q1 2025 file:** a test (skipped without `SP156_XLSX`) builds a deterministic sample of values from those five columns and checks that none of them appears in the bytes of the generated `.db`. The test detects a planted value (verified by mutation).
- **Totals on the real file:** 742,904 rows and the counts by status (`Finalizada` 715,139, `Aberto` 23,504, `Cancelada` 3,948, `Em Andamento` 313) match [docs/DATA.md](docs/DATA.md), in the generated `.db`.
- **Safe writing:** the destination is never overwritten, and a failure leaves no `.tmp` or `-journal` file behind.

## What is NOT verified

- **Other quarters and years.** Everything was verified on a single file (Q1 2025): format, columns, values and the privacy sample.
- **What the reading library decodes in memory.** The protection covers what is mapped to the model and written to the database; the sample test says nothing about what Sylvan.Data.Excel reads into process memory.
- **The privacy sample is a sample**, not an exhaustive check: only values with 7 or more characters, and at most 200 per column. Coverage of `Número` (street number) is practically zero (1 value in the sample, because almost all street numbers have fewer than 7 characters). **The protection of `Número` comes from the schema** (the column does not exist), not from the sample.
- The sample only looks for the exact UTF-8 form of the values.
- **MCP clients other than Claude Code.** The server was tested with the SDK's stdio client, with raw JSON-RPC and in Claude Code 2.1.325 (2026-11-29), with the configuration above: `/mcp` showed `sp156` connected with 3 tools, and a call to `contar_pedidos` ("Lixo e limpeza" by month) returned the demo numbers. Only that tool was called from Claude Code. The JSON configuration for Claude Desktop was not tested.
- **Use as a public server.** The server was designed for local use only. Suppressing small groups does not stop someone from comparing similar queries to infer a small group.

## Data limitations

- **Only 1 quarter** (Q1 2025).
- **The data only records requests made by residents.** It refers exclusively to service requests that residents filed with City agencies. The City may perform a service without having received a matching request (for example, removing rubble nobody reported), so the volume of requests **does not measure** the number of services performed or the problems that exist in the city. Source: clarification note 3 on the [Dados Abertos – SP156](https://transparencia.prefeitura.sp.gov.br/dados-abertos-sp156/) page, accessed on 2026-11-12.
- **Status is a snapshot from an unknown date, no earlier than 2026-08-05 (the latest completion date in the file).** The extraction date was not measured. Requests from January to March 2025 still open at least 16 months later show that time to completion is **censored**: open requests have no completion date to measure, so any average time to completion is biased.
- **No deduplication.** The data has no protocol ID, the row is the unit, and **56.47% of the rows (419,529 of 742,904) repeat another identical row** across all 10 columns stored in the database: there are only 323,375 distinct combinations. Counts are of recorded rows, not of distinct problems or people ([ADR 0003](docs/decisions/0003-nao-deduplicar-linhas.md)).
- District and borough office (`distrito`, `prefeitura_operacional`) are empty in about half of the rows.

## Structure

```
src/Sp156.Ingest/            XLSX reading and SQLite writing
src/Sp156.Cli/               command line (`ingerir` command)
src/Sp156.Mcp/               MCP server (stdio, read-only database, 3 tools)
tests/Sp156.Ingest.Tests/    tests and fictitious fixture (ingestion and server)
tools/spike-xlsx/            throwaway library measurements (outside the solution)
docs/                        specs, data notes, decisions (ADRs), learning log (in Portuguese)
```

## Development

```bash
dotnet build
dotnet test
```

Optional test against the real file (not in the repository; skipped when the variable is not set):

```bash
SP156_XLSX=/path/arquivo-final-1-trim-25.xlsx dotnet test
```

Workflow: spec → failing tests → minimal implementation. See [AGENTS.md](AGENTS.md) and [CONTRIBUTING.md](CONTRIBUTING.md) (in Portuguese).

## Licenses

- **Code:** [MIT](LICENSE).
- **Data:** SP156 data follows the source's license, **CC0 1.0 Universal**. CC0 does not settle personal data questions: compliance with Brazil's data protection law (LGPD) must be checked by a lawyer. This project makes no legal claims.
