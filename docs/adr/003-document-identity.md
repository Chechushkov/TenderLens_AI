ADR-003: Document Identity and Deduplication
Status: Proposed
Related ADRs: ADR-002 (Reliable Data Ingestion), ADR-004 (Versioning and Event Ordering)
Context
TenderLens receives public procurement publications from external data sources. The same publication may be discovered repeatedly, returned in different representations, downloaded by competing workers, or reprocessed using a new parser or AI configuration.

A procurement procedure, a lot, a notice, a published representation, and a processing operation are not the same entity. Using a single identifier or a payload hash for all of them creates ambiguity, loses legitimate publication history, or prevents deliberate reprocessing.

TED eForms distinguishes procedures, notices, editorial notice versions, and references between related publications. The exact mapping of source fields, publication identifiers and representations must be confirmed against real TED samples.
Decision
Separate source identity, content identity, and processing identity. Preserve original bytes and source publication history independently from derived processing artifacts and mutable current-state projections.
1. Source identity (business identity)
Use a source adapter to define the stable identity of an officially published notice. Prefer the official publication identifier in its source namespace where it uniquely identifies a publication; otherwise use the appropriate source-specific composite identity.

Preserve, where available:
- Source namespace and official publication identifier.
- Notice identifier and source editorial version.
- Procedure identifier and lot identifiers, scoped according to source semantics.
- Official publication date and references to other notices.
- Observation time and discovery provenance.
A Change Notice is a distinct publication linked to another notice; do not assume that it is simply a higher version of the same notice ID. Do not use a publication timestamp or document type alone as a unique identity or an authoritative lifecycle ordering rule (ADR-004).
2. Content identity (artifact identity)
Calculate SHA-256 over the exact stored payload bytes. Store the hash, media type, byte length, representation/language where applicable, storage reference and capture time.

Use a deterministic immutable object key, for example:
s3://tenderlens-raw/ted/{publication-id}/{sha256}.xml
This path is illustrative; the actual extension follows the stored representation. Validate or encode external identifiers before constructing keys.

Use conditional object creation (If-None-Match: *) when supported. Verify the existing object's integrity if creation reports that it already exists. Do not assume that an ETag or an object existence check proves SHA-256 equality.

A content hash identifies bytes, not a business entity. Identical bytes under different official publication identities must not collapse distinct publication records. Different bytes for the same publication may indicate an alternate language/representation, serialization variation, or a source inconsistency; retain provenance and classify the difference rather than silently overwrite the previous artifact.

Semantic equivalence or canonical hashes may be introduced separately as an optimization. They must not replace the raw content hash or destroy original evidence.
3. Processing identity
Give each derived operation a unique logical key determined by its actual dependencies, not by delivery attempt or worker ID.

Examples:
Stage	Logical processing key
Download/discovery	Source-specific publication or artifact request identity
Parsing	Raw artifact ID + parser/configuration version
Requirement extraction	Scope ID + canonical input fingerprint + analysis configuration version
Company assessment	Lot/scope ID + relevant procurement input fingerprint + company profile revision + decision rules/configuration version
Search projection	Projection entity ID + internal projection revision (within an index generation)


Use canonical, unambiguous serialization for fingerprints and version all processing inputs that affect the result. The AI configuration must identify the model/deployment or revision where available, prompt, schema, and relevant extraction settings.

A retry uses the same logical operation key. A deliberate reprocessing run uses a new processor/configuration or explicit run generation when a new accepted result is required. Multiple executions may occur, but only one accepted result is registered per logical key unless the operation explicitly models multiple samples.
4. Persistence and uniqueness
Illustrative logical constraints (not executable migration DDL):
Table	Unique identity / ownership
source_notices	Source namespace + canonical publication identity
raw_documents	Source notice ID + representation key + content SHA-256
notice_references	Source notice + reference type + target reference identity
parsed_artifacts	Raw document ID + parser/configuration version
requirement_analysis	Scope ID + input fingerprint + analysis configuration version
inbox_messages	Consumer name + message ID


Normalize nullable identity components into explicit non-null keys or choose database constraints with suitable null semantics. Unique constraints, rather than a preliminary SELECT alone, enforce deduplication under concurrency.

When a conflicting insert occurs, resolve the existing row and verify compatibility with the expected identity. A genuine identity conflict must be recorded and investigated; it is not automatically a successful duplicate.

Create new-artifact events only when a new logical registration succeeds. Register the artifact and its outbox event atomically (ADR-002). Repeated delivery should retain the original stable event ID; explicit replay or new processing generation must have deliberate semantics.
5. Immutability and lifecycle
- Preserve original source publications, raw artifacts and their provenance.
- Add new parsing and AI artifacts when processing logic changes; do not overwrite historical outputs.
- Keep task execution state and current procedure/lot projections mutable, with the appropriate concurrency and freshness guards.
- Derive current lifecycle state using source-specific notice relationships and projection rules (ADR-004), not the maximum hash or latest ingestion timestamp.
- Apply retention and deletion policies explicitly according to data reuse terms and operational requirements.
Alternatives Considered
- Payload hash as the sole document identifier: rejected because distinct official publications can have identical bytes and equivalent content can have different encodings.
- Notice ID alone: rejected because representations, related publications and reprocessing need separate identities.
- Timestamp-only versioning: rejected because timestamps may tie, arrive late, or fail to express relationships between publications.
- Random identifier for every processing attempt: rejected as a deduplication mechanism because retries would create distinct logical effects.
- Overwriting parsed or AI data in the source history: rejected because it destroys reproducibility and audit evidence.
Consequences
- Duplicate detection remains safe across retries and concurrent workers.
- Source history and content integrity are independently auditable.
- Parser and AI improvements can trigger selective reprocessing without corrupting history.
- Shared public requirements may be extracted once per logical input/configuration and reused where authorization and dependency boundaries permit.
- Additional identity mappings, constraints and conflict-handling rules are required per source.
- Content hashes and unique database constraints do not guarantee exactly-once execution of external calls.
Acceptance Criteria
- Repeated discovery and ingestion of the same publication and representation create one logical registration and one initial outbox event.
- Concurrent registration cannot create duplicate logical artifacts.
- Identical bytes associated with different official publications retain separate source records.
- Different bytes or representations for one publication are retained or explicitly reconciled, not silently overwritten.
- A content mismatch under an existing object key is detected and reported.
- A parser version change creates a new parsed artifact while preserving the previous result.
- A change to relevant source content or analysis configuration produces a distinct processing identity; retries of the same identity do not duplicate accepted results.
- Linked Change Notices preserve their own identities and source references.
- The current-state projection can be rebuilt from source history and selected processing artifacts without confusing publication order with internal projection revision.
Open Questions
- Validate TED identity and representation mapping using real eForms and any older notice formats included in scope.
- Decide which representation(s) to ingest initially and how to classify unexpected source revisions.
- Define canonical fingerprint serialization and the versioning policy for processing configurations.
- Determine retention and replay periods for raw artifacts, processing results, and deduplication records.
References
- TED developer documentation: https://docs.ted.europa.eu/
- eForms SDK documentation: https://docs.ted.europa.eu/eforms/latest/index.html
- PostgreSQL INSERT and ON CONFLICT: https://www.postgresql.org/docs/current/sql-insert.html
- S3 conditional writes: https://docs.aws.amazon.com/AmazonS3/latest/userguide/conditional-writes.html