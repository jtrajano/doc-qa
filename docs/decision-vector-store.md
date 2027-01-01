# Decision: pgvector for the vector store

**Status:** Accepted

**Why:** Already running in the compose stack. Plain SQL, vectors and
metadata in one table, and delete by document is a single statement.

**Alternative:** Qdrant. Purpose-built with strong filtering, but it's
another query API to learn and isn't needed at this scale.

**Revisit if:** search latency or filtering needs outgrow Postgres.