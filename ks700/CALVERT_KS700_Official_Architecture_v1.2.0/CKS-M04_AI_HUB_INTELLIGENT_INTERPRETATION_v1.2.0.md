# CKS-M04 — AI HUB & INTELLIGENT INTERPRETATION
## CALVERT KS700 SCAN INTELLIGENCE

**Document class:** Official controlled architecture specification
**Version:** 1.2.0 | **Status:** OFFICIALLY APPROVED — IMPLEMENTATION AUTHORIZED  
**AI architecture:** Hybrid | **Provider/model control:** Manual | **Privacy:** Selective consent

### 0. Formal approval and implementation authorization
**Approval state:** APPROVED  
**Implementation state:** AUTHORIZED  
**Platform execution order:** Windows-first (Windows 10/11 x64).  
This document is an approved project specification and may be used as an implementation authority. Development must follow the staged roadmap and acceptance gates. Approval does not waive testing, independent audit, evidence requirements, data-integrity constraints, privacy controls or security review. It does not authorize production deployment or distribution as a production release.

### 1. Purpose
Define two related but separate capabilities:
1. CALVERT INTELLIGENT INTERPRETATION CENTER — the central evidence-based interpretation workflow and user-facing explanation system.
2. CALVERT AI HUB — optional integration with local and external AI models as assistants, never as the authority for measured data.

### 2. Authority hierarchy
1. Immutable source data.
2. Canonical Analysis Dataset.
3. Deterministic/statistical analysis results.
4. Anomaly and feature records with provenance.
5. Interpretation hypotheses and their evidence mapping.
6. AI-generated assistance and natural-language explanation.
AI must never supersede levels 1–4 or fabricate missing evidence.

### 3. Intelligent Interpretation Center
This is the principal interpretation workspace. It aggregates results from all analysis modules and explains in plain Persian or English:
- what was observed;
- where it was observed;
- what shape and coordinate extent are supported;
- which measured samples and computed features support the observation;
- which interpretation hypotheses are compatible with the evidence;
- which alternative explanations remain possible;
- what is unknown or not calibrated;
- what additional survey or independent inspection could help confirm or reject a hypothesis.

It must not convert a candidate into a confirmed room, tunnel, metal object, historical structure or geological material without independent evidence.

### 4. Interpretation workflow
1. Select a project and canonical dataset version.
2. Run or load validated analysis modules.
3. Aggregate evidence by anomaly ID and spatial relationship.
4. Separate observations from interpretations.
5. Generate one or more competing hypotheses.
6. Score evidence support using documented, interpretable criteria.
7. Present uncertainty, data-quality limitations and missing information.
8. Allow user review, correction, rejection or annotation.
9. Save a versioned interpretation snapshot.
10. Generate a report with complete traceability.

### 5. Domain coverage
- Possible voids and cavities.
- Possible rooms, chambers, corridors, tunnels and wells.
- Buried-object-like responses.
- Metal-like signal responses.
- Geological layers, boundaries, fractures and heterogeneous zones.
- Linear, planar and volumetric patterns.
- Possible constructed or historical features.
For each domain, use cautious language such as “response compatible with,” “possible,” “candidate,” and “requires independent confirmation.”

### 6. Evidence model
Each hypothesis must reference:
- anomaly IDs;
- source sample indices;
- dataset and processing versions;
- measured signal descriptors;
- geometric descriptors;
- quality and uncertainty;
- supporting evidence;
- contradicting evidence;
- alternative explanations;
- assumptions and unknowns;
- recommended verification steps.
A confidence label must define exactly what it measures. Do not present an uncalibrated score as the probability that a real-world object exists.

### 7. Hypothesis engine
Support multiple competing hypotheses and a neutral unclassified option. Avoid forced single-label classification. The engine should identify evidence gaps and contradictions. If the dataset is incomplete, poorly calibrated or too sparse, it must lower the strength of the interpretation and explain why.

### 8. AI Hub operating modes
- **Offline core mode:** no external AI required; all core analysis and interpretation functions remain available.
- **Local model mode:** user selects an installed local provider/model.
- **External model mode:** user manually selects provider and model and explicitly authorizes the data transfer.
No automatic provider selection, silent failover or hidden remote calls are allowed.

### 9. Consent and privacy
Before any external request, show the provider, model, data categories to be sent, purpose and whether scan coordinates, raw samples, images, project metadata or derived features are included. Require explicit consent for that transfer. Consent is scoped and revocable. Default is no external transfer. Do not transmit project data for telemetry or diagnostics without separate consent.

### 10. Request/response contract
Requests must include a task identifier, project/dataset version references, only the minimum authorized evidence, language, output schema and safety constraints. Responses must be schema-validated and checked for:
- unsupported measurements or coordinates;
- invented depth or material claims;
- claims without evidence references;
- contradictory statements;
- malformed or unsafe content;
- excessive certainty.
Reject or quarantine invalid responses. Preserve raw model response and validation result in the audit log where privacy settings permit.

### 11. Model selection and capability
The user selects provider and model manually. Show model name, provider, local/remote status, known context limitations and capability notes where available. Do not claim that a model is scientifically validated merely because it is available. Model availability must not determine whether core features work.

### 12. AI-assisted visualization
AI may propose a view configuration, annotation text or candidate region explanation only when it references existing dataset and anomaly IDs. It cannot generate synthetic subsurface structures and present them as measured. Any illustrative or hypothetical visualization must be visibly labeled as conceptual.

### 13. Human review and history
Every interpretation has a version, author/source, timestamp and review status. Support accept, edit, reject and annotate actions. Preserve prior versions. AI output must never overwrite a user-approved interpretation without a new explicit review action.

### 14. Reporting
Reports should include an executive explanation, survey metadata, data-quality assessment, anomaly list, evidence and alternatives, uncertainty, calibration status, 2D/3D views, processing lineage, AI assistance disclosure and limitations. Clearly distinguish AI-generated wording from measured and computed evidence.

### 15. Security
Protect provider credentials using the operating system's secure credential facilities where available. Do not store API keys in plain-text project files or logs. Validate endpoints and response payloads. Treat model output as untrusted input. Apply request size limits, timeout, cancellation and safe error handling.

### 16. Testing
Test offline operation, local model unavailability, external consent denial, consent grant, provider failure, malformed response, hallucinated coordinates, unsupported depth claims, contradictory hypotheses, bilingual explanations, history/versioning and report traceability.

### 17. Acceptance criteria
- Core interpretation works with all AI providers disabled.
- No external transfer occurs without explicit consent.
- Provider/model choice is manual.
- Every hypothesis maps to evidence and alternatives.
- Unknowns and uncertainty are visible.
- AI cannot modify canonical data.
- Invalid model responses are rejected or flagged.
- Interpretation history is versioned and reviewable.

**Current status:** approved specification; implementation authorized. No AI provider or model has been connected or validated by this document.
