# CKS-M01 — MASTER ARCHITECTURE
## CALVERT KS700 SCAN INTELLIGENCE

**Document class:** Official controlled architecture specification
**Version:** 1.2.0  
**Status:** OFFICIALLY APPROVED — IMPLEMENTATION AUTHORIZED  
**Platform priority:** Windows-first (Windows 10/11, x64)  
**Architecture:** Modular Monolith  
**Product scope:** COMPLETE | **UI style:** HYBRID | **Interpretation scope:** ALL

### 0. Formal approval and implementation authorization
**Approval state:** APPROVED  
**Implementation state:** AUTHORIZED  
**Platform execution order:** Windows-first (Windows 10/11 x64).  
This document is an approved project specification and may be used as an implementation authority. Development must follow the staged roadmap and acceptance gates. Approval does not waive testing, independent audit, evidence requirements, data-integrity constraints, privacy controls or security review. It does not authorize production deployment or distribution as a production release.

### 1. Purpose and authority
This document defines the product-level architecture and the binding technical principles for CALVERT KS700 SCAN INTELLIGENCE. It is the parent architecture for CKS-M02 through CKS-M08. A conflict must be resolved by a recorded architecture decision; implementation convenience is not authority to weaken data integrity, scientific limits, privacy, or safety.

The product is a desktop application for importing, inspecting, processing, visualizing and cautiously interpreting KS700 survey data. It is an analysis aid, not a device calibration authority, archaeological proof system, material-identification instrument, or guarantee of subsurface detection.

### 2. Product objectives
- Import and preserve KS700-related CSV data now; add SAF as a separately validated format when its schema is established.
- Provide reproducible 2D and 3D analysis from one canonical dataset.
- Detect and describe signal anomalies and geometric patterns.
- Cover possible voids, chambers, corridors, tunnels, wells, buried objects, metal-like responses, geological structures and historical-structure hypotheses.
- Present evidence and uncertainty in plain Persian and English through the CALVERT INTELLIGENT INTERPRETATION CENTER.
- Operate offline without an external AI service.
- Deliver a professional Windows desktop product first, while keeping platform-dependent code isolated for a later Linux build.

### 3. Scope and non-goals
**In scope:** complete product feature set, Windows desktop shell, project management, CSV ingestion, data forensics, canonical data model, signal analysis, anomaly detection, geology/void/object/metal-response analysis, 3D reconstruction, interpretation center, optional AI Hub, reporting, audit logs, localization, packaging, diagnostics and update strategy.

**Not a guaranteed capability:** identifying a specific metal or archaeological object from intensity values alone; asserting exact depth without valid calibration; inferring missing samples; reconstructing unmeasured geometry as if observed; claiming that a model-generated visualization is a physical photograph or ground-truth representation.

### 4. Architecture principles
1. **Canonical Analysis Dataset is the Single Source of Truth.** Every chart, table, 2D view, 3D view, interpretation and report must derive from the same versioned dataset and processing lineage.
2. **Immutable originals.** Source files are retained byte-for-byte; transformations create derived datasets.
3. **Provenance everywhere.** Every result records source file identity, import settings, processing steps, algorithm/version, parameters and timestamps.
4. **Reversible processing.** Processing steps are non-destructive and replayable; no silent mutation.
5. **Evidence before interpretation.** Separate measured values, computed features, detected anomalies, hypotheses and narrative explanations.
6. **Uncertainty is explicit.** Unknown values remain UNKNOWN/NULL; missing samples are never silently replaced with zero.
7. **Offline-first.** Core import, analysis, visualization and reporting work without internet or remote AI.
8. **Privacy by consent.** No scan, project, metadata, prompt or derived result leaves the device unless the user explicitly authorizes that specific transfer.
9. **Human review.** AI output is advisory and cannot overwrite canonical measurements or silently change an accepted interpretation.
10. **No unsupported claims.** Confidence scores must be defined and calibrated; they must not be presented as probability of a real-world object unless validated for that meaning.

### 5. High-level architecture
Use a Modular Monolith with explicit module boundaries and internal contracts. Avoid distributed services for the initial desktop release.

- **Presentation layer:** Windows desktop shell, navigation, workspaces, localization, themes and user interaction.
- **Application layer:** use cases, commands, workflows, project lifecycle and orchestration.
- **Domain layer:** project, survey, coordinate geometry, canonical samples, processing lineage, anomaly, hypothesis and report entities.
- **Analysis layer:** signal conditioning, feature extraction, anomaly detection, domain-specific analysis and quality assessment.
- **3D layer:** point cloud, grid/voxel representation, surface extraction, volume rendering, slices, measurement and synchronized selection.
- **Interpretation layer:** evidence aggregation, hypothesis comparison, uncertainty, explanation and review workflow.
- **AI integration layer:** local/external provider adapters, model selection, consent, request/response validation and audit.
- **Infrastructure layer:** file I/O, persistence, logging, export, backup, diagnostics and platform adapters.

Modules communicate through documented interfaces and typed domain messages. Cyclic dependencies are prohibited. The UI must not call low-level analysis algorithms directly.

### 6. Core modules
1. Application Shell and Navigation
2. Project and Session Management
3. Import and File Forensics
4. Canonical Dataset and Geometry
5. Signal Analysis and Processing
6. Anomaly Detection
7. Geological and Void Analysis
8. Object and Metal-like Response Analysis
9. 3D Reconstruction and Visualization
10. Intelligent Interpretation Center
11. AI Hub and Model Adapters
12. Reporting and Export
13. Security, Audit and Privacy
14. Diagnostics, Configuration and Update Management

### 7. Windows-first platform policy
The first supported release target is Windows 10/11 x64. Installer, application lifecycle, file associations, user-data locations, crash diagnostics, signing strategy and GPU capability detection must be designed for Windows first. Platform-specific APIs must be behind adapters. Avoid Windows-only types in domain and analysis layers. Linux compatibility is an architectural constraint, not a blocker for the first Windows release.

### 8. User experience requirements
Use a HYBRID visual language: professional engineering/laboratory clarity combined with restrained modern premium styling. Provide light and dark themes. Support Persian RTL and English LTR with correct layout mirroring, fonts, number formatting and chart labels. Every major analysis domain has its own dedicated workspace and context-specific 3D view. Shared anomaly IDs must synchronize between map, chart, table, 3D scene, interpretation and report.

### 9. Interpretation domains
The interpretation center must cover:
- possible voids and cavities;
- possible rooms, chambers, corridors, tunnels and wells;
- buried-object-like responses;
- metal-like responses without asserting exact composition;
- geological boundaries, layers, fractures and heterogeneous zones;
- linear, planar and volumetric patterns;
- possible historical structures as hypotheses, not declarations.

### 10. AI policy
The deterministic/statistical analysis engine is authoritative for measured and computed results. AI is a complementary explanation and hypothesis-assistance layer. The product must work with AI disabled. Provider and model are selected manually; do not silently select or switch providers. Remote use requires explicit, informed, per-transfer consent. Validate all AI responses against schemas and evidence references. AI cannot fabricate measurements, coordinates, depths, dimensions or source references.

### 11. Data and result identity
Every project, survey, dataset version, processing run, anomaly, hypothesis and report receives a stable identifier. Anomaly IDs use a stable human-readable form such as `ANOMALY-0001`. Each anomaly stores coordinate bounds, dimensions where measurable, signal descriptors, quality, uncertainty, source sample references, processing lineage and review state.

### 12. Performance and resilience
Use background tasks for expensive operations, cancellation and progress reporting. Avoid blocking the UI thread. Use adaptive rendering based on hardware capability while preserving the distinction between measured resolution, computational grid resolution and display resolution. Large datasets must support chunked processing and memory-aware loading. A failed operation must not corrupt the original project.

### 13. Governance and release gates
The workflow is: specification approval → implementation → evidence capture → test execution → independent audit → acceptance. Approval of a prompt is not implementation approval, test evidence or release authorization. No production deployment is authorized by this document.

### 14. Definition of complete product
A complete release includes reliable import, reproducible analysis, traceable anomalies, synchronized 2D/3D views, uncertainty-aware interpretation, offline operation, consent-based AI integration, bilingual UI, secure project storage, reports, diagnostics, tested Windows installer and documented limitations.

### 15. Parent-document relationship
- CKS-M02 defines data forensics and analytical engine.
- CKS-M03 defines 3D reconstruction and visualization.
- CKS-M04 defines AI Hub and intelligent interpretation.
- CKS-M05 defines professional UI/UX and desktop application.
- CKS-M06 defines security, development and deployment.
- CKS-M07 defines testing, validation and independent audit.
- CKS-M08 defines execution and development protocol.

**Current project state:** architecture approved. Implementation AUTHORIZED. Verification NOT STARTED. Production release NOT AUTHORIZED.
