# CKS-BASELINE-01 — OFFICIAL MASTER ARCHITECTURE BASELINE & DEVELOPMENT AUTHORIZATION
**Version:** 1.1.0  
**Status:** APPROVED — IMPLEMENTATION AUTHORIZED  
**Product:** CALVERT KS700 SCAN INTELLIGENCE  
**Platform order:** Windows-first; Linux portability preserved.

## 1. Approved product decisions
- Product scope: COMPLETE.
- UI identity: HYBRID — engineering/laboratory clarity with restrained modern premium styling.
- Interpretation scope: ALL supported analysis domains.
- Application: Desktop.
- First target: Windows 10/11 x64.
- Later target: Linux, without requiring a rewrite of domain and analysis layers.
- Architecture: Modular Monolith.
- Core analysis engine: independent, offline-capable and authoritative for measured/computed results.
- AI architecture: Hybrid; local and external models may supplement the core.
- Provider/model selection: Manual.
- Privacy: Selective consent; no project or scan data is sent externally without explicit user authorization for that transfer.
- Core workflows must work without internet and without an AI model.

## 2. Official controlled documents
1. CKS-M01 — MASTER ARCHITECTURE v1.2.0
2. CKS-M02 — DATA FORENSICS & ANALYTICAL ENGINE v1.2.0
3. CKS-M03 — 3D RECONSTRUCTION & VISUALIZATION ENGINE v1.2.0
4. CKS-M04 — AI HUB & INTELLIGENT INTERPRETATION v1.2.0
5. CKS-M05 — PROFESSIONAL UI/UX & DESKTOP APPLICATION v1.2.0

These five documents are approved as the controlling specifications for implementation. If a contradiction is discovered, stop the affected work, record an Architecture Decision Record (ADR), and obtain approval before changing the controlling specification.

## 3. Development authorization
**The user authorizes software implementation and coding to begin.**

This authorization permits:
- repository and solution initialization;
- implementation of the approved architecture;
- creation of the Windows desktop application shell;
- development of modules in the approved sequence;
- creation of automated tests, diagnostics and build pipelines;
- local development builds and test installers for controlled verification.

This authorization does not permit:
- claiming unimplemented features are complete;
- bypassing stage acceptance gates;
- weakening privacy, data provenance, missing-data handling or scientific limitations;
- sending project data to external AI without explicit per-transfer consent;
- production deployment, public distribution or representing a test build as a production release without separate release approval.

## 4. Development roadmap
1. Architecture and repository initialization
2. Windows desktop foundation and design system
3. Application core, project lifecycle and persistence
4. CSV import and forensic validation
5. Canonical dataset and coordinate geometry
6. Signal analysis and reversible processing
7. Anomaly detection and evidence records
8. Geological and void analysis
9. Object and metal-like response analysis
10. 3D reconstruction and visualization
11. Intelligent Interpretation Center
12. AI Hub and optional model adapters
13. Reporting, export and multi-scan workflows
14. Security hardening, full test and independent audit
15. Release candidate, packaging and final acceptance

## 5. Mandatory stage gates
Every stage must pass:
1. Approved specification and scope.
2. Implementation evidence (source files, commits/build artifacts as applicable).
3. Automated and manual test results.
4. Defect list and resolution status.
5. Independent review/audit appropriate to the stage.
6. Explicit stage acceptance before dependent work is treated as accepted.

Coding may proceed in later modules only when their dependencies and contracts are stable. A failed gate blocks acceptance, not honest development reporting.

## 6. Scientific and data-integrity constraints
- Preserve original files byte-for-byte and record hashes.
- Never silently replace missing values with zero.
- Keep source coordinates, analysis coordinates and display coordinates distinct.
- Do not infer units, physical depth, material composition or device calibration without validated evidence.
- Distinguish measured data, derived features, interpolated values, visualization resolution and hypotheses.
- Every anomaly and interpretation must retain traceability to source samples and processing lineage.
- AI output is advisory and cannot modify canonical data.

## 7. Project state
Architecture: APPROVED  
Implementation: AUTHORIZED — NOT YET EVIDENCED  
Verification: NOT STARTED / NOT YET EVIDENCED  
Production deployment: NOT AUTHORIZED

## 8. Change control
All changes to approved architecture require a versioned change request or ADR documenting rationale, impact, affected modules, migration implications, tests and approval. Do not silently overwrite an approved decision.
