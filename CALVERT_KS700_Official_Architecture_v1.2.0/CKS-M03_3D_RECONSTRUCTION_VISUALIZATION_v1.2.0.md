# CKS-M03 — 3D RECONSTRUCTION & VISUALIZATION ENGINE
## CALVERT KS700 SCAN INTELLIGENCE

**Document class:** Official controlled architecture specification
**Version:** 1.2.0 | **Status:** OFFICIALLY APPROVED — IMPLEMENTATION AUTHORIZED  
**Platform priority:** Windows-first

### 0. Formal approval and implementation authorization
**Approval state:** APPROVED  
**Implementation state:** AUTHORIZED  
**Platform execution order:** Windows-first (Windows 10/11 x64).  
This document is an approved project specification and may be used as an implementation authority. Development must follow the staged roadmap and acceptance gates. Approval does not waive testing, independent audit, evidence requirements, data-integrity constraints, privacy controls or security review. It does not authorize production deployment or distribution as a production release.

### 1. Purpose
Define a scientifically constrained 3D engine that visualizes measured and derived survey data without presenting interpolation or rendering artifacts as observed subsurface facts.

### 2. Source of truth
All 3D content must be generated from a specific Canonical Analysis Dataset version and a documented processing run. The 3D engine must not maintain a separate, silently modified copy of analytical truth. Every visual object must retain links to source samples, anomaly IDs, coordinate transforms and processing lineage.

### 3. Coordinate contract
- Preserve original X/Y/Z values and source coordinate conventions.
- Maintain separate fields for source coordinates, analysis coordinates and display coordinates.
- Do not assume Z is physical depth until verified.
- Store units and calibration state; display UNKNOWN where unresolved.
- Any transform, axis inversion, rotation, scaling or registration must be explicit, versioned and reversible.
- Display grid extents and actual sample coverage separately.

### 4. Supported representations
1. **Point cloud:** faithful rendering of measured sample locations.
2. **Structured grid:** only where coordinate topology and spacing support it.
3. **Voxel volume:** derived from a documented gridding method and missing-data mask.
4. **Isosurface:** threshold-derived surface with threshold and algorithm visible.
5. **Volume rendering:** transfer-function-based visualization of recorded or derived scalar fields.
6. **Cross-sections:** XY, XZ and YZ slices, plus user-defined planes where geometry permits.
7. **Anomaly geometry:** bounding regions and descriptive shapes linked to anomaly records.
8. **Comparison view:** side-by-side or registered multi-scan comparison with transform metadata.

### 5. Missing data and interpolation
Missing regions must remain visibly distinct from measured zero values. Interpolation is optional, must be labeled as estimated and must never overwrite source samples. The renderer must support masks, confidence/quality overlays and transparent or hatched missing regions. No automatic surface bridging across large gaps unless explicitly enabled and labeled.

### 6. Visual semantics
Use independent visual channels:
- signal intensity;
- anomaly category/hypothesis;
- data quality;
- uncertainty;
- measured versus interpolated status.
Do not encode all meanings in one color scale. Provide legends, units, threshold controls and a reset-to-default action. Color ramps must be perceptually ordered and accessible in light and dark themes.

### 7. Dedicated workspaces
Each major analysis domain must have a dedicated 3D workspace or focused view:
- general survey overview;
- void/cavity analysis;
- geological structure analysis;
- object/metal-like response analysis;
- anomaly inspection;
- multi-scan comparison.
A view may share the same rendering engine, but its controls, overlays, legends and explanatory context must match the active analysis domain.

### 8. Interaction
Support orbit, pan, zoom, fit-to-data, axis orientation, top/front/side views, clipping planes, slice navigation, measurement tools, anomaly selection, visibility toggles and screenshot/export. Interaction must remain responsive and preserve selection state. Avoid misleading perspective or scale when physical units are unknown.

### 9. Synchronized selection
Selecting an anomaly in a table, chart, 2D map, interpretation panel or report preview must highlight the same anomaly in 3D. Selecting a 3D object must reveal its anomaly ID, source samples, coordinate bounds, quality, uncertainty and evidence summary. All views must use stable IDs, not screen-space positions.

### 10. Measurement
Provide coordinate readout, distance, bounding dimensions, area/volume estimates and slice measurements only when the underlying coordinate units and geometry support them. Otherwise label values as coordinate units or estimated values. A measurement tool must show its method and limitations.

### 11. Adaptive rendering
Adapt point size, level of detail, chunking, volume resolution and GPU use to hardware capability. Preserve the underlying analytical data and never silently downsample the canonical dataset. Rendering quality may be reduced for performance, but the UI must disclose display simplification when it materially affects interpretation.

### 12. Windows graphics and resilience
The first implementation targets Windows 10/11 x64. Detect graphics capabilities at runtime and provide a stable fallback path where GPU acceleration is unavailable. GPU failure must not corrupt project data. Long-running reconstruction must support progress, cancellation and recoverable failure. Keep graphics APIs behind an adapter to preserve later Linux portability.

### 13. Export
Support export of images and documented 3D/analysis artifacts where feasible. Every export should include project/dataset version, coordinate units or UNKNOWN, processing lineage, legend, view parameters, anomaly IDs and a statement distinguishing measured from interpolated content. Exported images must not omit uncertainty or missing-data indicators when those are material.

### 14. Performance requirements
Use asynchronous reconstruction, memory-aware data structures, chunked volume operations and cache invalidation keyed to dataset/processing versions. Avoid blocking the UI thread. Benchmark with representative small, medium and large surveys. Performance targets must be established through measured hardware tests rather than invented universal frame-rate guarantees.

### 15. Validation
Test axis orientation, coordinate transforms, slice positions, missing-data masks, color semantics, anomaly synchronization, measurement units, interpolation labels, GPU fallback, large-volume behavior and export reproducibility. Include known synthetic geometries for software verification, clearly separated from real survey validation.

### 16. Acceptance criteria
- Every displayed sample or derived feature is traceable.
- No missing region is silently represented as measured zero.
- 2D, table, interpretation and 3D selections remain synchronized.
- Measured, interpolated and display-only content are distinguishable.
- Coordinate and measurement units are never fabricated.
- Windows GPU and fallback paths are tested.
- Export preserves context and limitations.

**Current status:** approved specification; implementation authorized. No renderer has been implemented or verified by this document.
