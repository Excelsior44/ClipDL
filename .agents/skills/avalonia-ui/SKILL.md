---
name: avalonia-ui
description: Adjust ClipDL Avalonia AXAML layouts, styles, bindings, or view-model UI state within its fixed desktop window.
---

# Avalonia UI changes

Read the affected `ClipDL/Views/` file, its view model, and relevant shared styles
in `ClipDL/Themes/DesignTokens.axaml`.

- Use Avalonia APIs and AXAML syntax; WPF/WinUI examples are not interchangeable.
- Preserve compiled binding types and explicit page templates in `ClipDL/App.axaml`.
  Update notification dependencies when adding computed visibility/state properties.
- Reuse existing spacing, brushes, control classes, and icons. Keep behavior in
  commands/view models; code-behind is appropriate for native window interactions.
- Check long titles, missing metadata, loading, failure, and cancellation states
  when the edited layout depends on them. Hidden error text should not leave gaps.
- Respect the fixed window size; use wrapping/trimming and existing scrolling
  deliberately rather than growing controls outside their cards.
- Preserve keyboard access and meaningful automation names for changed controls.

Build AXAML changes. If possible inspect the affected screen at the normal window
size; report when validation was limited to compilation. Do not republish the
single EXE unless requested.
