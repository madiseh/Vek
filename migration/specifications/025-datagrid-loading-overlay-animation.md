# Migration Specification: 025 - DataGrid Loading Overlay and Skeleton Rows

## 1. Metadata
- **Feature ID**: 025
- **Feature Slug**: datagrid-loading-overlay-animation
- **Module**: DataGrid
- **Status**: Completed
- **Priority**: 25
- **Dependencies**: []
- **Pull Request**: https://github.com/madiseh/Vek/pull/200
- **Started At**: 2026-12-09T11:36:05Z
- **Completed At**: 2026-12-09T12:19:22Z

---

## 2. Behavioral Scope & Requirements
- **Feature Purpose**: Polished loading states with skeleton rows, progress indicators, and interaction disabling during async data calls.
- **Functional Requirements**:
  - Loading boolean property.
  - LoadingMode enum: SkeletonRows, SpinnerOverlay, LinearProgressBar.
  - Shimmering placeholder rows matching active column dimensions.
- **Observable Behavior**:
  - Seamlessly integrates with native VekDataGrid lifecycle and parameter state framework.
  - Preserves clean DOM rendering without unnecessary component allocations.
  - Adheres strictly to W3C ARIA accessibility best practices.

---

## 3. Architectural Mapping (Vek Standards)
- **Target Files**:
  - `src/Vek/Components/DataGrid/Rows/DataGridSkeletonRow.razor`
  - `src/Vek/Components/DataGrid/Models/DataGridLoadingMode.cs`
- **State Management**:
  - Parameters declared as auto-properties annotated with `[Parameter, ParameterState]`.
  - Registered in constructor scope using `CreateRegisterScope()` and managed via `ParameterState<T>`.
- **Subfolder Discipline**:
  - Files placed strictly into designated functional subfolders (`Cells/`, `Columns/`, `Filtering/`, `Grouping/`, `Models/`, `Export/`, `Selection/`, `Rows/`, `Validation/`, `Sorting/`, `Accessibility/`).
  - Root `src/Vek/Components/DataGrid/` reserved strictly for orchestrators (`VekDataGrid.*`, `VekDataGridPager.*`).
- **Styling**:
  - Zero hardcoded colors; built with design tokens and CSS variables via `CssBuilder` and `StyleBuilder`.

---

## 4. Verification & Acceptance Criteria
- **Build**: Compiles cleanly under multi-targeting (`net8.0`, `net9.0`, `net10.0`, `net11.0`) with 0 warnings (`TreatWarningsAsErrors=true`).
- **Testing**: Dedicated bUnit & unit tests verifying happy path, boundary edge cases, and disabled states.
- **Formatting**: Passes `dotnet format` validation.
- **Clean-Room Anonymity**: Absolute zero mention of proprietary vendor names or commercial brand identifiers in code, commits, or documentation.
- **Pull Request**: Fully documented pull request with verification summary and example usage.
