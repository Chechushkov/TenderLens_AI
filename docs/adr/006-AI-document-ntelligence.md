ADR-006: Coverage-Aware AI Document Intelligence
Status: Proposed
Related: ADR-002 (Reliable Data Ingestion), ADR-003 (Document Identity), ADR-004 (Versioning and Event Ordering), ADR-005 (Search Engine Architecture)
Context
TenderLens extracts procurement requirements from potentially large, multilingual, untrusted public documents. Top-K retrieval cannot demonstrate exhaustive coverage. The service must distinguish document-processing coverage from semantic extraction accuracy, retain verifiable evidence, and avoid treating incomplete results as authoritative eligibility decisions.

Planning assumptions: 5,000 analysis requests per day, 80-page standard package, up to 500 pages for large packages. The proposed standard-package objectives are 60-second end-to-end P95 and $0.10 variable processing cost per unique analysis, including OCR when needed. These are hypotheses, not measured guarantees. The $1,000 infrastructure budget from ADR-005 excludes generative LLM usage; total variable processing expenditure must be budgeted separately.
Decision
Use a durable, structure-aware Map-Reduce extraction pipeline with explicit coverage tracking and evidence validation. Keep Top-K retrieval for targeted follow-up questions and cross-reference resolution, not as the primary completeness mechanism.
Input acquisition and parsing
- Freeze an immutable document manifest including source identifiers, content hashes, applicable scope, language, and unresolved external references. Do not equate a downloaded notice with the complete tender package.
- Preserve original bytes and versioned parsing artifacts. Use layout-aware extraction, selective OCR based on quality checks, and structural chunking that preserves headings, tables, scope and cross-references.
- Identify evidence with document hash, parser version and stable locators within that parsing artifact (page, section, span or polygon as appropriate).
- Treat classification as routing, not as a reason to drop substantive content. Deterministically exclude only verified empty or duplicate content with recorded reasons. Evaluate more aggressive exclusion separately.
Extraction and reconciliation
- Create a durable coverage ledger for all discovered blocks. Record extraction, verified exclusion, parse failure, and unresolved reference states.
- Map all substantive blocks with bounded parallelism and schema-validated output. Preserve original language quotations and typed conditions, scope, units, qualifiers and evidence IDs.
- Verify evidence against canonical text and original source when needed. Exact or conservatively normalized matching is preferred; fuzzy matches are review candidates, not automatic confirmation. Citation presence does not establish semantic entailment.
- Preserve candidate requirements immutably. Reduce via deterministic normalization, grouping, and targeted semantic reconciliation. Preserve alternative interpretations and conflicting evidence; never silently drop unique candidates or infer document precedence.
- Distinguish not found in inspected sources, unknown due to incomplete coverage, and explicit absence. Report incomplete manifests and unprocessed blocks.
- Keep technical run status, coverage and review/decision readiness separate. Successful processing does not prove complete semantic extraction.
Reliability and cost control
- Use an analysis key derived from a canonical immutable input manifest and the complete versioned analysis configuration (including parser, prompts, schema, model deployment and processing policy).
- Register one logical analysis job per key using a unique database constraint; coalesce concurrent requests. Scope shared results to public, reusable material only; tenant-specific documents and analysis remain isolated.
- Persist task-level progress, retries, leases and fencing tokens. Use ADR-002 outbox/inbox guarantees for transactional effects. Persist per-stage artifacts to enable partial retry and reuse.
- Do not claim exactly-once external inference or billing. A crash or uncertain provider response can cause repeated paid calls. Use provider idempotency where supported, bounded retry, budget reservations, and request tracing.
- Apply per-provider RPM/TPM limits, bounded fan-out, tenant fairness, queue-age monitoring, timeouts and per-run token/cost limits. Report partial results explicitly when limits or failures prevent completion.
- Separate shared requirement extraction from tenant-specific assessment. Attach current analysis only when expected input fingerprint and configuration still match (ADR-004).
Security and audit
- Treat all external document content and model outputs as untrusted. Run parsers with resource limits and isolation; restrict outbound fetching, redirect handling and file formats. Preserve original evidence; log any sanitization transformations.
- Disable tool calling and privileged actions for extraction models. Use structured prompts and output schema validation as defense-in-depth, not as a security boundary.
- Validate semantic claims independently of citation existence; route critical or ambiguous claims for review. Do not allow the model to make final eligibility or submission decisions.
- Record input manifests, parser artifacts, actual model identifiers, configuration, prompts, raw outputs, validation results, request IDs and measured usage. Protect these artifacts by access policy. Audit replay of stored outputs is distinct from rerunning a nondeterministic provider.
Alternatives considered
- Top-K RAG as the primary extractor: rejected because relevant requirements may fall outside the retrieved set.
- Single long-context call: retained as a benchmark, not the default; coverage, cost and long-context quality must be measured.
- Hard ML boilerplate exclusion: deferred until omission risk and net savings are demonstrated.
- Unbounded parallelism or exactly-once inference claims: rejected due to provider quotas, uncertain outcomes and external billing semantics.
Consequences
Improved traceability, resumability and explicit uncertainty at the cost of more processing artifacts, orchestration, evaluation and validation logic. The initial implementation may be a database-backed workflow in existing AI workers rather than a separate workflow platform.
Acceptance criteria (proposed)
- Every discovered block has a terminal processing disposition or is explicitly reported as pending/failed; missing source documents are visible.
- Mandatory-requirement recall and precision, evidence validity and entailment, conflict recall, and unsafe-output rates are measured on independently annotated real public tender packages, including multilingual, table and OCR cases. No missed critical requirement on a limited test set is not proof of zero production errors.
- Duplicate requests converge on one logical run; fault injection demonstrates safe recovery, no duplicate committed business effects, and explicit accounting of repeated provider calls.
- Stale analysis cannot become current decision evidence. Incomplete or unverified requirements cannot support an automatic positive eligibility conclusion.
- End-to-end P95 and per-run variable cost are measured under a defined standard workload and mixed traffic, including queue wait, retries and OCR. Report tail costs, cache-hit rate, and large-package performance separately.
- Prompt-injection, parser isolation, malicious file and tenant-isolation tests are included.
Open questions
Model and OCR provider selection, real TED document acquisition coverage, definition of a standard package, latency and quota budgets, empirical extraction quality thresholds, retention and reuse rights, and the total monthly AI budget remain to be validated.