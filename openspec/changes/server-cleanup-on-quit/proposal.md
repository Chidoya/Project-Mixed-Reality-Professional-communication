# Proposal

## Why

From `LATER.md` (Jalil, 2026-12-08): Liam's `AiServerLauncher` could remember every server it started, so none is left
running after Unity quits. On 2026-12-10 a batchmode smoke test left a server running (1.3 GB): the launcher kills the
venv's `python.exe`, which is only a launcher that starts the real Python server as a child, and it could start a second
server while the first was still warming up. A server left running also makes Jalil's `RunTalkStatusHud` fail (it expects
no server).

## What Changes

- Every server the launcher starts is written to `Library/AiServerLauncher.pids` (per project, not in Git).
- Stopping kills the whole process tree (`taskkill /PID <pid> /T /F` on Windows).
- When Unity quits it stops all recorded servers; when the Editor starts it stops servers an earlier session left running
  (a crash, a batchmode test) once per Editor session.
- No second server while our first one still warms up.

## Capabilities

### New Capabilities
- `ai-server-launcher`: starting and stopping the local AI server from the Unity Editor.

### Modified Capabilities
- None.

## Impact

- Unity Editor only (Liam): `Assets/Hospital/Editor/AiTalk/AiServerLauncher.cs`. No scene, no game code. Jalil's tests
  unchanged.
- No content review needed.
