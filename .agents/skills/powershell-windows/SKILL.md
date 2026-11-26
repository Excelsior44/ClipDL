---
name: powershell-windows
description: Maintain ClipDL Windows PowerShell build/publish scripts and perform scoped repository file moves or cleanup safely.
---

# Windows scripts and file operations

The publishing entry point is `Packaging/Publish-SingleExe.ps1`. It resolves the
repository from `$PSScriptRoot`, reads tools in `ClipDL/Tools/`, and writes package
output under the repository's `bin/` directory.

- Preserve Windows PowerShell 5.1 compatibility unless a newer shell is required
  by the task. Avoid Bash syntax and PowerShell 7-only operators.
- Use argument arrays/direct invocation for native tools and check `$LASTEXITCODE`;
  `$ErrorActionPreference = 'Stop'` alone does not catch native process failures.
- Use `-LiteralPath` for existing filenames. Validate resolved source and target
  paths before recursive moves/deletes; do not cross shells for deletion.
- Keep source tools, release artifacts, runtime data, and temporary validation
  output distinct. Do not delete old builds or user data merely because paths moved.
- Preserve packaging's one-EXE output contract and original tool executables.
  Scope temporary packaging checks to their own output, then remove only that output.
- Launch background helpers hidden. Open a visible application only when the user
  needs to interact with it; never terminate their running instance to fix a lock.

For script-only changes, parse the script and exercise the changed path/argument
logic. Full publishing replaces the packaged artifact, so run it only when requested.
