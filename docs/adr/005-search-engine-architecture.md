# ADR-005: PostgreSQL-Based Multilingual Hybrid Search

**Status:** Proposed

## Context

TenderLens requires multilingual procurement discovery and company-specific relevance ranking.

Initial capacity assumptions:

- 1 million historical notices.
- 100,000 active lots.
- 1,000 customer organizations.
- 100 peak search requests per second.
- End-to-end search P95 latency below 500 ms.
- Monthly infrastructure budget of $1,000, excluding generative LLM usage.

## Decision

Use PostgreSQL as the initial search infrastructure, combining native full-text search, structured filtering, and pgvector-based semantic retrieval.

### Search Data Model

- Maintain a dedicated search projection derived from authoritative procurement state.
- Index active lots using partial indexes where appropriate.
- Preserve projection revisions and reject stale updates.
- Keep historical procurement data available for audit and analytics.

### Semantic Retrieval

- Start with one deterministic search representation per lot.
- Use multilingual embedding models.
- Evaluate half-precision vector storage against full-precision baselines.
- Version embedding spaces, input fingerprints, and preprocessing configurations.
- Evaluate both exact and approximate nearest-neighbor search.
- Use HNSW iterative scans where beneficial for filtered queries.

### Lexical Retrieval

- Use PostgreSQL full-text search with appropriate language configurations.
- Maintain normalized technology terminology.
- Use structured CPV classification and metadata filters.
- Do not assume native PostgreSQL ranking is BM25.

### Ranking

- Combine lexical and semantic candidates using weighted Reciprocal Rank Fusion.
- Normalize relevance scores before business re-ranking.
- Apply configurable company-specific relevance signals.
- Keep relevance ranking separate from procurement eligibility.

### Eligibility

- Distinguish satisfied, not satisfied, and unknown requirements.
- Exclude authoritatively inactive procurements from active discovery.
- Do not treat missing company evidence as confirmed ineligibility.
- Support discovery and qualified-opportunity search modes.

### Performance and Cost

- Exclude generative LLM calls from the synchronous search path.
- Cache query embeddings with model-aware and tenant-aware keys where appropriate.
- Introduce distributed caching only when justified by measurements.
- Validate latency and throughput under concurrent ingestion and indexing workloads.

## Alternatives Considered

**Dedicated Elasticsearch / OpenSearch cluster:** deferred due to operational complexity and unverified necessity at the initial scale.

**Vector-only search:** rejected because semantic relevance alone cannot provide reliable structured filtering or exact terminology matching.

**Lexical-only search:** rejected as the target architecture because it may miss multilingual and semantically relevant procurement opportunities.

**Generative LLM ranking on every request:** rejected due to latency, cost, and reproducibility concerns.

## Consequences

- Reduced initial infrastructure complexity.
- Independent evolution of the search projection.
- Shared database resource contention must be monitored.
- Approximate search quality and filter selectivity require empirical evaluation.
- Embedding model migrations require controlled re-indexing.
- Eligibility decisions require separate evidence and validation.

## Acceptance Criteria

- End-to-end P95 search latency below 500 ms at the target workload.
- Search quality measured against exact vector and lexical baselines.
- No known disqualifying requirements accepted in qualified-opportunity test cases.
- Unknown eligibility does not silently eliminate relevant opportunities.
- Search projections reject stale updates.
- Infrastructure costs remain within the agreed budget.

## Evolution Triggers

Consider specialized search infrastructure when:

- Search SLOs cannot be maintained after reasonable database optimization.
- Indexing and transactional workloads require physical isolation.
- Multilingual lexical ranking requirements exceed native PostgreSQL capabilities.
- Search quality, scale, or operational measurements justify the additional cost.

All capacity, quality, and cost targets remain subject to benchmark validation.