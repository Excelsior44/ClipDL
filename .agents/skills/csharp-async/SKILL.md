---
name: csharp-async
description: Modify ClipDL asynchronous extraction, downloading, tool maintenance, or cancellation flows while preserving process cleanup and UI responsiveness.
---

# Async media and process work

Read the affected service and its calling view model before changing lifecycle
behavior. Sources are under `ClipDL/Services/` and `ClipDL/ViewModels/`.

- Await asynchronous I/O; avoid `.Result`, `.Wait()`, and moving ordinary async
  network/process operations into `Task.Run` without a blocking-work reason.
- Forward cancellation tokens through process waits, stream readers, and HTTP
  calls. Distinguish caller cancellation from timeout when reporting failures.
- Drain redirected stdout/stderr concurrently. Preserve structured progress and
  final-path markers and their interpretation.
- Cancellation is a lifecycle, not just a UI flag: request process-tree shutdown,
  complete operation-owned cleanup, then clear active state. Consider callbacks
  queued before cancellation when resetting progress.
- Keep the media/update coordinator lease alive through the operation. An updater
  replacing its own executable may finish just before cancellation; retain the
  installed-version check and matching-notice reconciliation.
- Use existing friendly-error and diagnostics conventions. Do not log session
  credentials or accept raw command arguments from media URLs.

Build from the root solution and validate the affected observable behavior.
Run real network downloads or tool replacements only within the user's scope;
temporary validation must not replace their installed tools.
