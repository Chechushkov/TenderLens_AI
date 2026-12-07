ADR-002: Reliable Data Ingestion
Status: Proposed
Related ADRs: ADR-001 (Hybrid Modular Architecture), ADR-003 (Document Identity and Deduplication), ADR-004 (Versioning and Event Ordering)
Context
TenderLens imports publicly available procurement notices from external government data sources, initially TED. Source APIs may return duplicate records, throttle requests, become unavailable, or expose publications late. Import workers may crash or lose connectivity at any point in processing.

PostgreSQL, S3-compatible object storage, and the message broker do not participate in a common transaction. A successful object upload followed by a failed message publication must not silently lose a discovered document.

The initial system is operated by a small team. We prioritize recoverability, bounded operational complexity, auditability, and isolation of external dependencies from interactive workloads.
Decision
Use a durable PostgreSQL task registry, two-level checkpointing, lease-based competing consumers, immutable object storage, and transactional outbox/inbox where broker-based messaging is used. Do not use distributed two-phase commit.
1. Discovery and checkpoints
- A coordinator polls each source using bounded discovery windows and the source-specific pagination mechanism.
- Coordinate discovery per source and partition with a PostgreSQL session advisory lock held on a dedicated connection. Protect checkpoint writes with a coordinator generation or compare-and-swap check; losing the lock must not permit stale progress updates.
- Persist discovered tasks and page progress in one database transaction. Advance the durable window watermark only after all pages of that window have been registered successfully.
- Use overlapping polling windows, idempotent task registration, and periodic reconciliation/backfill to mitigate late publications and unstable pagination. If a continuation token expires, restart the affected window safely.
- Track item-level progress independently. Advancing discovery does not mean the documents have been downloaded or processed.
2. Task execution and concurrency
Use ingestion_tasks with an idempotent source-specific discovery key and fields for status, lease owner, lease expiry, monotonically increasing lease version, attempt count, next retry time, and error details.

Supported states: NEW, IN_PROGRESS, RETRY_WAIT, COMPLETED, DEAD_LETTER.

Workers claim eligible tasks in a short transaction using FOR UPDATE SKIP LOCKED, increment the fencing token, and commit before performing network I/O. Eligible tasks include expired leases and due retries. Lease renewal and all terminal transitions must be conditional on the current owner and fencing token. Bound retries, including repeated lease expirations.

A stale worker must not be able to commit database effects after another worker has reclaimed its task. Use database time for lease comparisons. No database transaction is held open during external downloads or object uploads.
3. Object storage and transactional registration
Download the intended source publication, verify its identity where possible, calculate SHA-256 over the preserved bytes, and persist the payload under an immutable deterministic object key (ADR-003). Use conditional creation where supported; verify existing content before reusing an object. Do not publish a reference to an unconfirmed object.

The worker then executes a short PostgreSQL transaction:
1. Lock and validate the claimed task, owner, lease version, and lease validity.
2. Register the source publication and raw artifact idempotently.
3. Insert the corresponding outbox event only for a newly registered processing identity (or a deliberate new processing run).
4. Mark the ingestion task COMPLETED.
5. Commit all changes atomically; roll back if the ownership guard fails.
COMPLETED refers to ingestion only, not normalization, indexing, or AI analysis.

The event contains identifiers, content hash, and object reference rather than the full raw document (Claim Check).

A crash after object storage but before database commit leaves a recoverable task. After lease expiry, another worker can reuse or recreate the same immutable object and finish registration. If the source has changed and the intended historical bytes are unavailable, record the discrepancy and reconcile; do not silently substitute a different publication version.
4. Downstream delivery
A separate outbox publisher sends committed events with stable message identifiers. For RabbitMQ, use durable queues, persistent messages, publisher confirms, and explicit handling of unroutable messages. Mark an outbox event published only after the required broker confirmation and routing outcome. Retrying after an uncertain outcome may publish duplicates.

Consumers use a transactional inbox keyed by (consumer_name, message_id) or an equivalent unique business operation key. Record deduplication and local business effects in the same transaction, and acknowledge delivery only after commit. If additional messages are needed, write them to a local outbox in that transaction.

For long-running or external operations, first register a durable job and acknowledge after registration commits. Do not keep a database transaction open while invoking a remote service. External AI requests and other remote side effects may occur more than once unless the provider offers an appropriate idempotency contract.
5. Retry, retention and operations
- Apply bounded exponential backoff with jitter and respect source rate limits and Retry-After where applicable.
- Use global per-source concurrency/rate limits rather than scaling workers blindly. Monitor queue age as well as depth.
- Keep permanently failed tasks visible in DEAD_LETTER, including diagnostics and controlled manual replay.
- Preserve raw documents, including malformed payloads where permitted, for investigation and reprocessing.
- For MVP, do not automatically delete apparently orphaned committed-prefix objects. A future garbage collector must coordinate deletion with database registration and retention policy; an S3 lifecycle rule alone cannot verify database references.
- Monitor discovery lag, oldest outstanding task, retry and dead-letter counts, lease reclaims, outbox age, and source reconciliation discrepancies.
Alternatives Considered
- Direct S3 write followed by broker publish: rejected because a crash between operations can lose downstream work.
- Checkpoint after every download or after an entire batch finishes: rejected as the primary model because it couples discovery to execution or makes partial recovery unnecessarily expensive.
- Distributed transactions: rejected due to cross-system limitations and operational complexity.
- PostgreSQL-only durable job processing: viable for MVP. Broker-based delivery is the target where independent consumers or fan-out justify it; the final infrastructure choice must be validated rather than assuming a broker is mandatory.
Consequences
- Discovery and processing can recover independently.
- Processing attempts and broker deliveries are at-least-once; local transactional effects can be effectively-once under the stated deduplication assumptions.
- External services and object storage remain outside PostgreSQL atomicity; recovery and reconciliation are required.
- Additional state tables, retries, lease handling, observability and retention policies are necessary.
- No absolute guarantee of complete external-source coverage is possible without a suitable source contract; gaps beyond the overlap window require backfill or reconciliation.
Acceptance Criteria
- Duplicate discovery does not create duplicate logical tasks.
- A crash before or after either checkpoint transaction does not silently lose a registered task.
- A crash after object upload and before registration is recoverable.
- Concurrent workers can claim tasks without permitting a stale owner to commit results.
- Repeated lease expiry is bounded and failed work remains inspectable and replayable.
- A crash after broker confirmation but before outbox acknowledgement does not duplicate local consumer business effects.
- A consumer crash after database commit but before broker ACK does not repeat those effects.
- Rate limits, expired continuation tokens, malformed documents, late publications and coordinator connection loss are covered by integration or failure-injection tests.
- No document is considered fully ingested without a confirmed raw artifact and committed registration.
Open Questions
- TED publication-window semantics, pagination lifetime, stable discovery identity and reconciliation coverage must be validated on real data.
- PostgreSQL-only processing versus RabbitMQ for the first deployable increment.
- Lease duration, retry budget, source quotas and retention policy must be set using measurements and source terms.
References
- TED developer documentation: https://docs.ted.europa.eu/
- PostgreSQL locking clauses: https://www.postgresql.org/docs/current/sql-select.html
- PostgreSQL advisory locks: https://www.postgresql.org/docs/current/explicit-locking.html#ADVISORY-LOCKS
- S3 conditional writes: https://docs.aws.amazon.com/AmazonS3/latest/userguide/conditional-writes.html
- RabbitMQ reliability guide: https://www.rabbitmq.com/docs/reliability