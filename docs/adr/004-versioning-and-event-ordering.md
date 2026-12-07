# ADR-004: Immutable Publication History and Versioned State Projections

**Status:** Proposed

## Context

TenderLens consumes public procurement notices from external government data sources.

Publications may arrive more than once, out of order, or after a significant delay. AI processing and search indexing are asynchronous.

TED eForms distinguishes procurement procedures, lots, notices, editorial versions, and references between related publications.

## Decision

Use immutable source publication history and deterministic current-state projections in PostgreSQL instead of full Event Sourcing.

### Source Data

- Preserve original documents in immutable object storage.
- Store official publication identifiers and relationships.
- Separate source publication identity from content identity.
- Preserve versioned parsing artifacts.

### Current-State Projection

- Derive procedure and lot state according to source-specific lifecycle semantics.
- Use conditional upserts for complete, independently ordered snapshots.
- Serialize or optimistically coordinate aggregate projection rebuilds where necessary.
- Maintain an independent monotonic projection revision.
- Persist projection changes and corresponding outbox events atomically.

### AI Consistency

- Store AI results separately from source publications.
- Identify analysis inputs by content fingerprints and processing configuration.
- Attach results to the current projection only when expected inputs and configuration still match.
- Preserve stale results for audit purposes without treating them as current decision evidence.

### Search Consistency

- Publish indexing events from committed projection changes.
- Use external projection revision guards where supported.
- Preserve cancellation tombstones or equivalent durable version guards.
- Support reconciliation and index rebuilds.

## Alternatives Considered

### Full Event Sourcing

Rejected because the system consumes externally published facts rather than originating fine-grained procurement domain events.

### Last-Write-Wins

Rejected because processing order does not reliably represent source chronology or procurement lifecycle semantics.

## Consequences

- Reduced operational complexity.
- Reproducible source history.
- Protection against stale asynchronous updates.
- Independent evolution of parsers and AI configurations.
- Additional complexity in source-specific lifecycle projection.

## Acceptance Criteria

- Duplicate and out-of-order publications do not corrupt current state.
- Historical publications remain available for replay.
- Stale AI results cannot become current decision evidence.
- Cancelled procurements cannot be resurrected by stale indexing events.
- Parsing artifacts can be regenerated without overwriting original data.
- Search projections can be rebuilt from authoritative database state.

The initial MVP will support a restricted subset of TED competition and change notice semantics. Additional notice types require explicit lifecycle modeling and validation.