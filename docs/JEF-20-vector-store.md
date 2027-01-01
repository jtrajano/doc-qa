# Decision: pgvector for the vector store

**Status:** Accepted

**Why:** Already running in the compose stack. Plain SQL, vectors and
metadata in one table, and delete by document is a single statement.

**Alternative:** Qdrant. Purpose-built with strong filtering, but it's
another query API to learn and isn't needed at this scale.

**Revisit if:** search latency or filtering needs outgrow Postgres.


# JEF-20: Vector store (pgvector)

## What was built
- `IVectorStore`: upsert, delete by document ID, top-K search.
- `PgVectorStore`: one table, `document_chunks`, created on startup.
- Integration test covering upsert, search and delete.

## Key points
- Primary key `(document_id, chunk_index)` with `ON CONFLICT` updates a chunk instead of duplicating it.
- `<=>` is cosine distance, so score = 1 - distance.
- Npgsql must reload types after `CREATE EXTENSION vector`.
- No HNSW index yet: search is exact.
- Call delete before re-indexing, or old extra chunks remain.

## Configuration: user secrets vs Docker Compose
Docker Compose does **not** read .NET user secrets. They are two separate ways to supply the same settings.

| How the API runs | Where settings come from |
|---|---|
| `dotnet run` (Development) | `appsettings*.json`, then user secrets, then environment variables |
| Docker Compose | `appsettings*.json`, then the service's `environment:` (values from `.env`) |

Later sources override earlier ones.

### dotnet run
```bash
dotnet user-secrets set "ConnectionStrings:VectorDb" "Host=localhost;Port=5432;Database=docqa;Username=docqa;Password=<password>" --project backend/src/DocQa.API
dotnet user-secrets set "BlobStorage:ConnectionString" "UseDevelopmentStorage=true" --project backend/src/DocQa.API
dotnet user-secrets list --project backend/src/DocQa.API   # prints secret values
```
Secrets are stored outside the repo, unencrypted, and are for development only.

### Docker Compose
```yaml
environment:
  ConnectionStrings__VectorDb: Host=vectordb;Port=5432;Database=${POSTGRES_DB:-docqa};Username=${POSTGRES_USER:-docqa};Password=${POSTGRES_PASSWORD}
```
- `__` in a variable name means `:` in .NET configuration.
- Use `Host=vectordb` between containers and `localhost` from your machine.
- `${VAR:-default}` uses the default if unset or empty. `${VAR:?message}` stops with an error.

## Integration test
Needs the `vectordb` container and a `docqa_test` database.
```bash
export DOCQA_TEST_DB='Host=localhost;Port=5432;Database=docqa_test;Username=docqa;Password=<password>'
dotnet test backend/tests/DocQa.API.Tests --filter PgVectorStoreTests
```