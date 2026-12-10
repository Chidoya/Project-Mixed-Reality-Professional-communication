# Spec Delta

## Purpose

Starts the local AI server for the Unity Editor when needed and makes sure none is left running afterwards.

## ADDED Requirements

### Requirement: No server left running
The launcher SHALL remember every AI server it starts and SHALL stop each of them, with its child processes, when Unity
quits. Servers that an earlier Editor session left running SHALL be stopped when the Editor starts again. A server the
user started by hand SHALL NOT be stopped.

#### Scenario: After a batchmode test
- **WHEN** a smoke test started the AI server and the Editor exited
- **THEN** no Python server of this project is running anymore, or it is stopped at the next start of the Editor

#### Scenario: Warming up
- **WHEN** Play is pressed twice while the started server is still loading its models
- **THEN** no second server is started
