# Design

- `Record(pid)` appends the pid of a started server to `Library/AiServerLauncher.pids`.
- `StopRecorded(why)` reads the file, kills every pid that still is a running `python` process (a reused pid of another
  program is left alone) with its children, and deletes the file. Called on `EditorApplication.quitting` and once per
  Editor session from the static constructor (`SessionState` flag), so a server that survived a crash or a batchmode run is
  stopped the next time Unity opens the project.
- `KillTree(pid)`: `taskkill /PID pid /T /F` on Windows (Mono has no `Process.Kill(true)`), `Process.Kill()` elsewhere.
- `StartServer` does nothing when the port answers (as before) or when our recorded server is still alive (warming up).
- A server the user started by hand is never in the file and is never stopped.
