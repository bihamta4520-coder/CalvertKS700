# CKS-M05 — PROFESSIONAL UI/UX & DESKTOP APPLICATION
## CALVERT KS700 SCAN INTELLIGENCE

**Document class:** Official controlled architecture specification
**Version:** 1.2.0 | **Status:** OFFICIALLY APPROVED — IMPLEMENTATION AUTHORIZED  
**Platform priority:** Windows 10/11 x64 | **Design language:** HYBRID | **Languages:** Persian/English

### 0. Formal approval and implementation authorization
**Approval state:** APPROVED  
**Implementation state:** AUTHORIZED  
**Platform execution order:** Windows-first (Windows 10/11 x64).  
This document is an approved project specification and may be used as an implementation authority. Development must follow the staged roadmap and acceptance gates. Approval does not waive testing, independent audit, evidence requirements, data-integrity constraints, privacy controls or security review. It does not authorize production deployment or distribution as a production release.

### 1. Design objective
Create a professional desktop application combining engineering/laboratory clarity with restrained modern premium styling. The interface must prioritize legibility, data provenance, analytical context and efficient workflows over decoration.

### 2. Application shell
Provide:
- branded startup and project recovery;
- main navigation with clear module hierarchy;
- project/workspace switcher;
- global search for anomaly IDs and project items;
- status area for active dataset, processing state, warnings and connectivity;
- settings, help, diagnostics and About;
- consistent keyboard shortcuts and context menus.

### 3. Main navigation
1. Home / Project Dashboard
2. Projects and Surveys
3. Data Import and Forensics
4. Data Quality and Geometry
5. Signal Analysis
6. Anomaly Detection
7. Geological Analysis
8. Void / Cavity Analysis
9. Object and Metal-like Response Analysis
10. 3D Reconstruction
11. CALVERT INTELLIGENT INTERPRETATION CENTER
12. AI Hub
13. Reports and Export
14. Audit, Diagnostics and Settings

### 4. Project dashboard
Show recent projects, survey count, dataset health, processing history, pending review items, latest anomalies and recent reports. Do not show fabricated summary metrics. Empty states must explain the next valid action.

### 5. Import workspace
Provide file selection, drag-and-drop where supported, CSV preview, encoding/delimiter detection, column mapping, coordinate and unit declaration, metadata entry, validation results, missing-grid visualization and explicit import confirmation. Show unknown fields as UNKNOWN. Never silently fill missing values.

### 6. Dedicated analysis workspaces
Every major analysis domain has its own dedicated page with:
- concise purpose and current dataset context;
- domain-specific controls and parameters;
- 2D visualization and result table;
- a dedicated 3D view or focused 3D workspace;
- anomaly details and evidence references;
- quality, uncertainty and limitations;
- export/report action.
A common design system may be reused, but the context must remain clear.

### 7. 3D workspace
Provide a large interactive scene with toolbars for orbit, pan, zoom, fit, axes, slices, clipping, overlays and measurement. A side panel should expose selected anomaly details and source references. Legends must distinguish intensity, anomaly class, quality, uncertainty and interpolated regions. Include a clear indicator when units or physical depth are unknown.

### 8. Intelligent Interpretation Center
This is the primary user-facing results area. Use a structured explanation:
- Summary of observation.
- Location and coordinate bounds.
- Supported dimensions and shape.
- Evidence and linked anomalies.
- Candidate interpretations.
- Alternative explanations.
- Data quality and uncertainty.
- Unknowns and calibration gaps.
- Suggested next verification.
Use plain language without overstating certainty. Provide links from each statement to the relevant evidence and visualization.

### 9. AI Hub interface
Show offline/local/remote mode, provider and model selection, transfer scope, consent status and request history. External requests require a confirmation view listing exactly which data categories will be sent. Do not provide a preselected remote provider. Make “AI disabled” a fully supported state.

### 10. Results tables and charts
Every result row must expose stable IDs, sort/filter behavior, units, quality and uncertainty where relevant. Selecting a row synchronizes the map, charts, 3D view and interpretation panel. Export must preserve units and provenance. Do not display confidence percentages without a documented meaning.

### 11. Bilingual and RTL/LTR behavior
Support Persian and English throughout the application. RTL mode must correctly mirror navigation, alignment, icons where directional, forms, dialogs, tables and reading order. Numeric coordinates, technical identifiers, file paths and code-like strings should remain correctly readable. Avoid mixed-direction corruption. Fonts must support both scripts and consistent technical glyphs.

### 12. Themes and visual system
Provide light and dark themes. Use restrained neutral surfaces, clear hierarchy, consistent spacing and accessible contrast. Scientific color scales must remain separate from brand decoration. Use distinct palettes for signal, anomaly category, quality and uncertainty. Provide a color legend and accessible alternatives.

### 13. Notifications and error handling
Classify messages as information, warning, error or blocking validation. Errors must explain what happened, whether data is safe, and the next corrective action. Long operations show progress and cancellation. Do not use vague success messages when only part of a task completed.

### 14. Desktop layout and accessibility
Support resizable panels, scalable UI, high-DPI displays, keyboard navigation, visible focus, tooltips and readable tables. Essential workflows must remain usable on smaller desktop screens. Avoid excessive modal dialogs; use clear workflow steps and contextual panels.

### 15. Startup, recovery and project lifecycle
Support creating/opening projects, recent project recovery, safe shutdown, autosave of project metadata and recovery after interruption. Autosave must not mutate immutable source files. Clearly show unsaved changes and background tasks.

### 16. Windows-specific UX
Design installation and first-run experience for Windows 10/11 x64. Handle file associations only with user permission. Use appropriate user-data directories, standard Windows dialogs where suitable, DPI awareness and OS theme integration where practical. Installer and application must provide clear upgrade, repair and uninstall behavior.

### 17. Performance
Keep interactions responsive. Run import, analysis, rendering and report generation in background tasks. Provide progress, cancellation and meaningful status. Avoid loading entire large datasets into UI-bound objects. UI performance targets must be measured on declared reference hardware.

### 18. UX validation
Test Persian RTL and English LTR, mixed text, long file paths, high DPI, light/dark themes, keyboard-only navigation, large tables, small window sizes, empty states, invalid imports, interrupted tasks, synchronized anomaly selection and accessibility contrast.

### 19. Acceptance criteria
- Core workflows are discoverable and consistent.
- Every analysis module has a dedicated workspace.
- Each major domain provides its own relevant 3D context.
- Anomaly selection synchronizes across views.
- RTL/LTR is correct throughout.
- Unknown units and uncertainty are visible.
- External AI consent is explicit and understandable.
- Windows startup, recovery and installer flows are tested.

**Current status:** approved specification; implementation authorized. No UI implementation or usability validation is claimed by this document.
