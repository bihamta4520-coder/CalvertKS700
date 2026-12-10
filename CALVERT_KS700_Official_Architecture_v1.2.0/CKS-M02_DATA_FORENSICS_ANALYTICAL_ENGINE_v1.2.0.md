# CKS-M02 — DATA FORENSICS & ANALYTICAL ENGINE
## CALVERT KS700 SCAN INTELLIGENCE

**Document class:** Official controlled architecture specification
**Version:** 1.2.0 | **Status:** OFFICIALLY APPROVED — IMPLEMENTATION AUTHORIZED  
**Platform priority:** Windows-first | **Input baseline:** CSV; SAF planned as a separately validated format

### 0. Formal approval and implementation authorization
**Approval state:** APPROVED  
**Implementation state:** AUTHORIZED  
**Platform execution order:** Windows-first (Windows 10/11 x64).  
This document is an approved project specification and may be used as an implementation authority. Development must follow the staged roadmap and acceptance gates. Approval does not waive testing, independent audit, evidence requirements, data-integrity constraints, privacy controls or security review. It does not authorize production deployment or distribution as a production release.

### 1. Mission
Define a defensible pipeline from source file to canonical samples, signal features, anomaly candidates and analysis-ready outputs. The engine must preserve source evidence and make every transformation inspectable and reproducible.

### 2. Source-format policy
- CSV is the initial supported input because sample exports are available.
- SAF support is a future independent parser. Do not reverse-engineer or assume its schema without representative files and validation.
- Record `SOURCE_TYPE=CONVERTED_OR_UNKNOWN` when a CSV may have been converted from SAF or another format and its conversion history is unavailable.
- Preserve original file bytes, filename, size, hash, import timestamp and user-supplied notes.
- Do not infer units, axis meanings, sampling intervals, calibration, device firmware, scan direction or conversion software when unknown.
- Store unknown metadata as `UNKNOWN` or NULL, not a guessed default.

### 3. Initial CSV observations
Two example files were inspected as project context:
- `parkingm.export_002.csv`: 780 records; X has 4 values (0–6), Y has 3 values (0–4), Z has 65 values (0–46.54), intensity 0–255. No empty values or duplicate records were observed in the initial check.
- `atashgah1.csv`: 11,319 records; X has 7 values (0–12), Y has 8 values (0–14), Z has 231 values (0–46.33), intensity 0–218. Seven of 56 possible X/Y combinations had no records in the initial check. No empty values or duplicate records were observed in the initial check.
These observations are file-specific, not universal format guarantees. The exact units and meaning of columns remain unverified.

### 4. Import and forensic workflow
1. Select source file(s) and show a pre-import summary.
2. Detect encoding, delimiter, decimal separator, headers, column count and candidate data types.
3. Let the user map columns to X, Y, Z, intensity and optional metadata; never silently assume a mapping if ambiguous.
4. Validate numeric conversion, nulls, non-finite values, duplicates, outliers, ordering, coordinate uniqueness and grid completeness.
5. Detect candidate grid structure and missing coordinate combinations.
6. Preserve original values and create a normalized derived representation.
7. Produce an import report with warnings, assumptions, unknowns and a user confirmation checkpoint.
8. Store the import configuration and parser version for deterministic replay.

### 5. Canonical Analysis Dataset
The canonical dataset is the single source of truth for all downstream outputs. It should include:
- project_id, survey_id, dataset_version_id;
- source_file_id, source_hash, source_type and source provenance;
- original row index and original raw values;
- normalized X/Y/Z coordinates without discarding original values;
- intensity as source value with its original scale and type;
- units and calibration state, including explicit UNKNOWN values;
- sample validity and quality flags;
- missing-sample mask and duplicate references;
- import mapping and parser version;
- processing lineage and timestamps.

Never convert missing samples to zero. A missing-data mask must remain available to every algorithm and renderer.

### 6. Coordinate and geometry model
Treat X, Y and Z as coordinate labels until their physical units and axis conventions are established. Keep source coordinates and transformed/display coordinates separately. Support irregular grids, incomplete grids and point-cloud inputs. Grid spacing may be estimated only as a derived statistic and must be labeled as estimated. Do not treat Z as depth merely because it is named Z.

### 7. Device metadata and KS700 semantics
Provide fields for device model, serial reference (if supplied), firmware/software version, scan date/time, row spacing, point spacing, scan orientation, frequency settings, Delta, Kb/ground profile, calibration profile and operator notes. Unknown fields remain unknown.

The available KS700 documentation references terms such as StoneAge, Pointdistance, Row distance, Delta, f, Kb, interpolation, block-average, horizontal cut depth, spectrum analyzer and oscilloscope. Their exact semantics, units and relationship to exported CSV values must be confirmed from authoritative documentation or controlled experiments before they influence physical calculations. Do not invent a mapping for Kb codes or assume `f` and `Delta` units.

### 8. Signal analysis
The engine may calculate descriptive statistics and features such as local contrast, gradients, neighborhood deviation, spatial continuity, anisotropy, frequency-domain descriptors where sampling permits, and multi-scale response. Every feature must document its formula, input domain, parameter values, validity constraints and output units.

Intensity is a recorded signal value, not a direct material label. A high intensity value alone cannot prove gold, silver, copper, iron, a cavity or an archaeological object.

### 9. Processing pipeline
All processing is non-destructive and versioned. Candidate operations include normalization, detrending, noise characterization, background estimation, filtering, interpolation for display, and coordinate transformation. Operations such as time-zero correction, background removal, bandpass filtering and migration must remain disabled unless the input signal semantics and required parameters are known and the user explicitly selects a validated workflow.

Each processing run records algorithm name/version, parameters, input dataset version, output dataset version, timestamp, operator and warnings. Processing must be reversible by selecting the prior dataset version.

### 10. Anomaly detection
Detect candidates using transparent, testable methods such as robust local statistics, connected regions, spatial gradients, multi-scale responses and geometric continuity. Each candidate receives a stable ID such as `ANOMALY-0001` and stores:
- coordinate location and bounding region;
- measured sample count and source row references;
- signal range and descriptive features;
- shape descriptors and spatial continuity;
- data-quality score and uncertainty;
- detection algorithm/version and parameters;
- alternative explanations and review status.

Do not force every sample into an object category. Include a neutral “unclassified anomaly” state.

### 11. Domain-specific analysis
**Voids:** identify responses compatible with a low-continuity or contrast boundary only when supported by data geometry and signal behavior. Report possible cavity/void, not confirmed room or tunnel.

**Geology:** describe layer-like, linear, planar, discontinuous or heterogeneous patterns. Do not infer lithology or geological age without independent evidence.

**Objects and metal-like responses:** describe compact, localized, high-contrast or spatially coherent responses. Metal-like is a hypothesis class, not elemental identification. Exact material identification requires independent validation.

**Historical structures:** identify geometric patterns potentially compatible with constructed features; do not claim historical origin or human construction as fact.

### 12. Depth and physical measurement gate
Physical depth calculation is BLOCKED unless the data contains a valid time/depth axis or a validated device-specific mapping and calibration. The basic pulse-radar relation `d = v*t/2` is only applicable when `t` is a valid two-way travel time and `v` is a defensible propagation velocity. For FMCW-like systems, use the actual validated chirp/beat-frequency model. Never infer physical depth from an arbitrary Z range, sample index or marketing depth claim.

### 13. Interpolation and resolution
Interpolation is a derived estimate, not a measurement. Label interpolated regions and preserve original sample locations. Distinguish:
- measured data resolution;
- computational grid resolution;
- display/render resolution.
Adaptive rendering may improve presentation but must not imply additional measured detail. Never fill unmeasured areas with fabricated structures.

### 14. Multi-scan comparison
Support alignment and comparison only when coordinate frames, orientation and survey metadata are sufficient. Record registration method, transform, residual error and rejected samples. Do not merge scans with incompatible coordinate systems without explicit user review.

### 15. ML policy
Machine learning may be introduced only with an independent labeled dataset, documented ground truth, separation of training/validation/test data, external validation and uncertainty calibration. Without these, use statistical and geometric analysis rather than presenting a trained classifier as validated. Agreement among multiple AI models is not proof.

### 16. Data quality and reporting
Provide quality checks for missing coverage, uneven spacing, duplicate samples, noise, saturation, coordinate ambiguity, uncertain units and unsupported calibration. Every report must distinguish measured values, derived features, hypotheses and unknowns.

### 17. Acceptance criteria
- Source files remain byte-identical after import.
- Missing samples remain missing and are never silently zero-filled.
- Import mapping and parser behavior are reproducible.
- All outputs trace back to source rows and dataset versions.
- No unsupported physical depth or material claim is produced.
- Processing is reversible and logged.
- Incomplete grids are represented honestly.
- Windows tests cover large files, malformed CSV, cancellation and recovery.

**Current status:** approved specification; implementation authorized. No implementation or validation is claimed by this document.
