# ADR-001: Modular Monolith with Independently Deployable Workers

**Status:** Proposed

## Context

TenderLens AI is an early-stage public procurement intelligence platform developed by a small engineering team.

The system requires external data ingestion, document processing, AI-assisted analysis, search, and company-specific decision support.

Primary architectural drivers:

- Fast time-to-market.
- Low operational complexity.
- Independent scaling of background workloads.
- Data integrity and recoverability.
- Controlled infrastructure and AI costs.

## Decision

Adopt a hybrid architecture consisting of:

- A modular monolith hosting Procurement, Decision, and Search modules.
- Independently deployable Import Workers.
- Independently deployable AI Workers.
- A shared PostgreSQL instance with explicit module-level data ownership.
- Object storage for raw procurement documents.
- Durable asynchronous messaging for background processing.

## Alternatives considered

**Traditional monolith:** simpler deployment, but insufficient process-level isolation for background workloads.

**Microservices:** independent deployments and data ownership, but excessive operational and coordination overhead at the current stage.

## Positive consequences

- Faster feature delivery.
- Lower infrastructure complexity.
- Independent scaling of ingestion and AI workloads.
- Logical domain boundaries.
- Incremental architectural evolution.

## Negative consequences

- Shared database resource contention.
- Potential cross-module coupling.
- Additional complexity of asynchronous processing.
- Eventual consistency between processing stages.
- Dependence on external provider quotas.

## Evolution triggers

Reconsider the architecture when:

- Performance SLOs cannot be met through reasonable optimization.
- Shared database workloads require physical isolation.
- Domain ownership requires independent release cycles.
- Search or analytics workloads justify specialized infrastructure.

Architecture evolution must be driven by measured bottlenecks rather than anticipated scale.