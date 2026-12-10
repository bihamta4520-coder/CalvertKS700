# ADR-003: HelixToolkit Migration Strategy

**Date:** 2026-12-10  
**Status:** Proposed  
**Deciders:** Architecture Team  
**Technical Story:** 12× NU1701 warnings from HelixToolkit.Wpf 2.27.3 and HelixToolkit.Wpf.SharpDX 2.27.3 targeting .NET Framework 4.6.1–4.8.1 instead of net8.0-windows7.0

---

## Context

The CALVERT KS700 project uses **HelixToolkit.Wpf 2.27.3** and **HelixToolkit.Wpf.SharpDX 2.27.3** for 3D visualization in the `CalvertKS700.3D` and `CalvertKS700.Presentation` projects. Both packages target `.NETFramework,Version=v4.6.1` through `v4.8.1` and are restored with **NU1701 compatibility warnings** when used in `net8.0-windows7.0` projects.

**Current state:**
- 12 NU1701 warnings across 3 projects (3D, Presentation, Tests)
- SharpDX backend is **abandoned** (no updates since 2019)
- HelixToolkit 2.x is in maintenance mode only
- Runtime compatibility risks on .NET 8+: native interop, D3D11 device creation, memory management

**Architecture constraints (M01):**
- Windows-first, offline-first
- 3D visualization is core to anomaly review workflow
- Must maintain WPF/WinExe deployment model
- Performance: 60fps rendering for 100k+ points

---

## Decision Drivers

| Driver | Weight | Notes |
|--------|--------|-------|
| Runtime stability on .NET 8/9 | Critical | NU1701 indicates real risk |
| Long-term maintenance | High | SharpDX abandoned; Helix 2.x maintenance only |
| Migration effort | High | 3D layer has renderers, scene graph, viewmodels |
| Feature parity | High | Need: point clouds, mesh slicing, picking, annotations |
| Performance (100k+ pts @ 60fps) | High | SharpDX was chosen for perf |
| Licensing | Medium | All options MIT/BSD-compatible |

---

## Options Considered

### Option A: Suppress NU1701 + Runtime Compat Fixes (Stay on 2.27.3)

**Approach:** Add `<NoWarn>NU1701</NoWarn>` to project files, test thoroughly on .NET 8, apply runtime workarounds as needed.

| Pros | Cons |
|------|------|
| Zero migration effort | **Technical debt**: warnings suppressed, not fixed |
| Immediate build "clean" | SharpDX abandoned — no security/bug fixes |
| Preserves current API | D3D11 interop may break on .NET 9+ |
| Known behavior | No ARM64 support (SharpDX x86/x64 only) |
| | Memory leaks in SharpDX reported on .NET Core |
| | No official .NET 8/9 testing by maintainers |

**Risk Assessment:** 🔴 **HIGH** — Suppressing NU1701 hides real compatibility issues. SharpDX has known memory management issues on .NET Core/5+. Microsoft has deprecated DirectX interop patterns used by SharpDX.

---

### Option B: Migrate to HelixToolkit 3.x (Preview/Alpha)

**Approach:** Upgrade to `HelixToolkit.Wpf.SharpDX` 3.x preview (targets .NET 6+/8+) or `HelixToolkit.Wpf` 3.x with new backend.

| Pros | Cons |
|------|------|
| Official upgrade path | **3.x is pre-release** (alpha/preview as of 2026) |
| Targets .NET 6/8 natively | Breaking API changes (namespaces, types) |
| Maintains SharpDX backend option | SharpDX backend still deprecated in 3.x |
| Active development | Migration effort: **Medium-High** (renderer rewrite) |
| Community momentum | Unknown stability for production |

**HelixToolkit 3.x Status (2026):**
- `HelixToolkit.Wpf` 3.x: Targets .NET 6+, uses **Vortice.Windows** (SharpDX successor) by default
- `HelixToolkit.Wpf.SharpDX` 3.x: Separate package, still SharpDX-based
- **SharpDX backend marked legacy** in 3.x roadmap
- Vortice.Windows is the recommended path forward

**Migration Effort Estimate:** 2–3 weeks (renderer replacement, scene graph updates, picking/annotation rework)

---

### Option C: Migrate to Vortice.Windows (SharpDX Successor) + HelixToolkit 3.x

**Approach:** Adopt `Vortice.Windows` (official SharpDX successor by SharpDX maintainers) with HelixToolkit 3.x WPF integration. Vortice provides DirectX 11/12 bindings for .NET 6/7/8/9.

| Pros | Cons |
|------|------|
| **Official SharpDX successor** | HelixToolkit 3.x still maturing |
| Native .NET 6/7/8/9 support | Migration effort: **High** (new backend) |
| Active maintenance (2024+ releases) | Vortice API differs from SharpDX |
| ARM64 support | Learning curve for team |
| DirectX 12 support (future-proof) | HelixToolkit 3.x Vortice backend may have gaps |
| Memory management fixed | |
| Used by Avalonia, Stride, other engines | |

**Vortice.Windows Status:**
- `Vortice.Direct3D11` — Direct3D 11 bindings
- `Vortice.Direct3D12` — Direct3D 12 bindings  
- `Vortice.DXGI` — Device/swap chain management
- `Vortice.Windows` — Win32/WPF interop helpers
- NuGet: 10M+ downloads, active releases

**Migration Effort Estimate:** 3–4 weeks (full renderer rewrite, but long-term stable)

---

## Comparison Matrix

| Criterion | Option A: Suppress | Option B: Helix 3.x (SharpDX) | Option C: Helix 3.x + Vortice |
|-----------|-------------------|------------------------------|------------------------------|
| **Build warnings** | Hidden (suppressed) | ✅ Fixed | ✅ Fixed |
| **Runtime stability** | 🔴 Risk | 🟡 Preview | ✅ Stable |
| **Long-term support** | 🔴 None | 🟡 Limited | ✅ Active |
| **.NET 8/9/10 ready** | ❓ Unknown | ✅ Yes | ✅ Yes |
| **ARM64 support** | ❌ No | ❌ SharpDX no | ✅ Yes |
| **DirectX 12 path** | ❌ No | ❌ No | ✅ Yes |
| **Migration effort** | 0 days | 2–3 weeks | 3–4 weeks |
| **API breaking changes** | None | Medium | High |
| **Team knowledge reuse** | High | Medium | Low |
| **Production readiness** | Current (with risk) | 🟡 Preview | ✅ Production |

---

## Recommendation

### **Selected: Option C — Migrate to HelixToolkit 3.x with Vortice.Windows**

**Rationale:**
1. **Architectural alignment**: M01 requires Windows-first, long-term maintainability. Vortice is the official SharpDX successor with active maintenance.
2. **Risk mitigation**: Option A suppresses symptoms; Option B stays on deprecated SharpDX backend. Option C addresses root cause.
3. **Future-proofing**: DirectX 12 path, ARM64, .NET 9+ readiness.
4. **Ecosystem**: Vortice used by Avalonia, Stride, Silk.NET — proven in production.

**Implementation Plan:**
1. **Spike Branch** (1 week): Create `feature/helixtoolkit-vortice-migration`, upgrade HelixToolkit to 3.x preview, add Vortice.Windows packages
2. **Renderer Rewrite** (2 weeks): Replace `SharpDXRenderer` with Vortice-based renderer in `CalvertKS700.3D/Visualization3D/Renderers/`
3. **Scene Graph Updates** (1 week): Adapt `SceneGraphManager`, `AnomalyRenderer`, `SlicePlaneRenderer` to new API
4. **Integration Testing** (1 week): Verify 60fps with 100k points, picking, annotations, slice planes
5. **Performance Benchmark**: Compare frame times vs. current SharpDX implementation

**Rollback Plan:** Keep `main` on 2.27.3 until spike validates performance parity. Merge via PR with benchmark evidence.

---

## Consequences

### Positive
- Eliminates 12 NU1701 warnings permanently
- Removes dependency on abandoned SharpDX
- Enables .NET 9/10 upgrades without 3D blocker
- ARM64 deployment readiness
- DirectX 12 path for future performance gains

### Negative
- 3–4 week migration effort (WP-09 equivalent)
- Team learning curve for Vortice API
- HelixToolkit 3.x still pre-release (monitor for breaking changes)
- Potential render behavior differences requiring visual validation

### Neutral
- No change to public 3D API (ISampleRepository, IRenderer contracts)
- Existing anomaly review workflow preserved
- Localization/RTL unaffected

---

## Validation Criteria

Before merging migration:
- [ ] Build: 0 errors, 0 NU1701 warnings
- [ ] Performance: ≥55 fps with 100k points (current: 60 fps)
- [ ] Memory: No leaks over 30-min continuous render (SharpDX had leaks)
- [ ] Features: Point cloud, mesh slicing, picking, annotations all functional
- [ ] CI: Passes on `windows-latest` GitHub Actions runner
- [ ] Visual: Side-by-side comparison with current renderer shows no regression

---

## Related Documents

- **Architecture:** `CALVERT_KS700_Official_Architecture_v1.2.0/M01_Architecture_Overview_v1.2.0.md` §7.3 (3D Visualization)
- **Audit:** `TECHNICAL_AUDIT_REPORT_v1.0.md` Mission 3 (Warning Analysis)
- **Project Memory:** `docs/PROJECT_MEMORY.md` — Open Issues: HelixToolkit 2.x on .NET 8

---

## Sign-off

| Role | Name | Date | Decision |
|------|------|------|----------|
| Architecture Lead | | | |
| 3D Lead | | | |
| Tech Lead | | | |

*This ADR supersedes the "Suppress NU1701" mitigation in TECHNICAL_AUDIT_REPORT_v1.0.md Work Package recommendations.*