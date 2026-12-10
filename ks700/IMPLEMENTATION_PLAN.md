# CALVERT KS700 Scan Intelligence - Implementation Plan

## Project Overview
Building a professional Windows desktop application for KS700 survey data analysis based on the official architecture specifications v1.2.0.

## Technology Stack
- **Platform**: Windows 10/11 x64 (Windows-first)
- **Framework**: .NET 8 with WPF (Windows Presentation Foundation)
- **3D Engine**: Helix Toolkit SharpDX for WPF
- **Data Processing**: C# with System.Text.Json, CsvHelper
- **Persistence**: SQLite (local, offline-first)
- **Localization**: Persian (RTL) + English (LTR)
- **Theming**: Light/Dark themes with HYBRID design language

## Development Roadmap (15 Stages)

### Stage 1: Architecture and Repository Initialization ✅ (Current)
- [ ] Create solution structure
- [ ] Set up project dependencies
- [ ] Configure build pipeline
- [ ] Create base architecture (interfaces, base classes)

### Stage 2: Windows Desktop Foundation and Design System
- [ ] Application shell with navigation
- [ ] Design system (colors, typography, spacing)
- [ ] Light/Dark theme implementation
- [ ] Persian RTL / English LTR support
- [ ] Main navigation with 14 modules

### Stage 3: Application Core, Project Lifecycle and Persistence
- [ ] Project/Survey/Dataset domain models
- [ ] SQLite persistence layer
- [ ] Project creation, opening, saving
- [ ] Autosave and recovery
- [ ] Recent projects management

### Stage 4: CSV Import and Forensic Validation
- [ ] CSV parser with encoding/delimiter detection
- [ ] Column mapping UI (X, Y, Z, Intensity + metadata)
- [ ] Forensic validation (duplicates, nulls, grid completeness)
- [ ] Import report with warnings/assumptions
- [ ] Source file preservation (byte-for-byte + hash)

### Stage 5: Canonical Dataset and Coordinate Geometry
- [ ] Canonical Analysis Dataset model
- [ ] Coordinate transformation system
- [ ] Missing-data mask implementation
- [ ] Processing lineage tracking
- [ ] Dataset versioning

### Stage 6: Signal Analysis and Reversible Processing
- [ ] Descriptive statistics
- [ ] Local contrast, gradients, neighborhood deviation
- [ ] Spatial continuity, anisotropy
- [ ] Frequency-domain descriptors
- [ ] Reversible processing pipeline

### Stage 7: Anomaly Detection and Evidence Records
- [ ] Robust local statistics detection
- [ ] Connected regions analysis
- [ ] Spatial gradients detection
- [ ] Multi-scale response analysis
- [ ] Anomaly ID generation (ANOMALY-0001 format)
- [ ] Evidence record storage

### Stage 8: Geological and Void Analysis
- [ ] Layer/boundary detection
- [ ] Linear/planar pattern detection
- [ ] Heterogeneous zone identification
- [ ] Void/cavity candidate identification
- [ ] Hypothesis generation with evidence

### Stage 9: Object and Metal-like Response Analysis
- [ ] Compact response detection
- [ ] High-contrast localization
- [ ] Spatial coherence analysis
- [ ] Metal-like hypothesis (not elemental identification)

### Stage 10: 3D Reconstruction and Visualization
- [ ] Point cloud rendering
- [ ] Structured grid/voxel representation
- [ ] Isosurface extraction
- [ ] Volume rendering
- [ ] Cross-sections (XY, XZ, YZ)
- [ ] Anomaly geometry visualization
- [ ] Synchronized selection across views
- [ ] GPU fallback path

### Stage 11: Intelligent Interpretation Center
- [ ] Evidence aggregation by anomaly
- [ ] Hypothesis comparison engine
- [ ] Uncertainty presentation
- [ ] Bilingual explanation generation (Persian/English)
- [ ] Versioned interpretation snapshots
- [ ] Report generation with traceability

### Stage 12: AI Hub and Optional Model Adapters
- [ ] Local model adapter interface
- [ ] External model adapter interface
- [ ] Consent management UI
- [ ] Request/response validation
- [ ] Audit logging
- [ ] Offline core mode enforcement

### Stage 13: Reporting, Export and Multi-scan Workflows
- [ ] Report templates
- [ ] Image/3D export
- [ ] Multi-scan alignment
- [ ] Comparison views

### Stage 14: Security Hardening, Full Test and Independent Audit
- [ ] Credential protection (Windows Credential Manager)
- [ ] Input validation
- [ ] Comprehensive test suite
- [ ] Security audit

### Stage 15: Release Candidate, Packaging and Final Acceptance
- [ ] Windows installer (MSIX/MSI)
- [ ] Auto-update mechanism
- [ ] Documentation
- [ ] Final acceptance testing

---

## Project Structure

```
CalvertKS700/
├── src/
│   ├── CalvertKS700.Core/           # Domain layer - pure C#, no UI dependencies
│   │   ├── Domain/
│   │   │   ├── Project/
│   │   │   ├── Survey/
│   │   │   ├── CanonicalDataset/
│   │   │   ├── CoordinateGeometry/
│   │   │   ├── Anomaly/
│   │   │   ├── Hypothesis/
│   │   │   └── ProcessingLineage/
│   │   ├── Analysis/
│   │   │   ├── SignalProcessing/
│   │   │   ├── AnomalyDetection/
│   │   │   ├── GeologicalAnalysis/
│   │   │   ├── VoidAnalysis/
│   │   │   └── ObjectAnalysis/
│   │   ├── Persistence/
│   │   │   ├── SQLite/
│   │   │   └── Repositories/
│   │   ├── Import/
│   │   │   ├── CSV/
│   │   │   └── Forensics/
│   │   ├── AI/
│   │   │   ├── Adapters/
│   │   │   ├── Consent/
│   │   │   └── Validation/
│   │   └── Common/
│   │       ├── Interfaces/
│   │       ├── Events/
│   │       └── Extensions/
│   │
│   ├── CalvertKS700.Application/    # Application layer - use cases, commands
│   │   ├── UseCases/
│   │   ├── Commands/
│   │   ├── Workflows/
│   │   └── Services/
│   │
│   ├── CalvertKS700.Presentation/   # Presentation layer - WPF UI
│   │   ├── Shell/
│   │   ├── Navigation/
│   │   ├── DesignSystem/
│   │   ├── Themes/
│   │   ├── Localization/
│   │   ├── Workspaces/
│   │   │   ├── Home/
│   │   │   ├── Projects/
│   │   │   ├── Import/
│   │   │   ├── DataQuality/
│   │   │   ├── SignalAnalysis/
│   │   │   ├── AnomalyDetection/
│   │   │   ├── GeologicalAnalysis/
│   │   │   ├── VoidAnalysis/
│   │   │   ├── ObjectAnalysis/
│   │   │   ├── Reconstruction3D/
│   │   │   ├── InterpretationCenter/
│   │   │   ├── AIHub/
│   │   │   ├── Reports/
│   │   │   └── Settings/
│   │   ├── Controls/
│   │   └── ViewModels/
│   │
│   └── CalvertKS700.3D/             # 3D Visualization layer
│       ├── Engine/
│       ├── Representations/
│       ├── Interaction/
│       └── Rendering/
│
├── tests/
│   ├── CalvertKS700.Core.Tests/
│   ├── CalvertKS700.Application.Tests/
│   └── CalvertKS700.Presentation.Tests/
│
├── docs/
│   ├── architecture/
│   └── user-guide/
│
└── build/
    └── scripts/
```

---

## Stage 1 Implementation Checklist

- [ ] Create .NET solution file
- [ ] Create CalvertKS700.Core class library
- [ ] Create CalvertKS700.Application class library
- [ ] Create CalvertKS700.Presentation WPF application
- [ ] Create CalvertKS700.3D class library
- [ ] Add NuGet packages:
  - Microsoft.EntityFrameworkCore.Sqlite
  - CsvHelper
  - HelixToolkit.SharpDX.Wpf
  - CommunityToolkit.Mvvm
  - FluentValidation
  - Serilog
  - xUnit for testing
- [ ] Configure project references
- [ ] Set up build configuration (Debug/Release)
- [ ] Create base interfaces and domain events
- [ ] Implement ID generation (ULID/UUID)
- [ ] Create architecture decision record (ADR) template

---

## Key Architectural Decisions

1. **Modular Monolith**: All modules in single deployable, clear boundaries via interfaces
2. **Offline-first**: SQLite local database, no required network calls
3. **Immutable Originals**: Source files copied to project archive on import
4. **Provenance Tracking**: Every entity has CreatedBy, CreatedAt, SourceReference
5. **Reversible Processing**: Dataset versioning allows rollback
6. **Persian RTL Support**: FlowDirection=RightToLeft for Persian culture
7. **3D Adapter Pattern**: Helix Toolkit behind I3DRenderer interface for Linux portability

---

## Next Steps

Start with Stage 1: Create the solution structure and core domain models.