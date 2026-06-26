# Agent Operating Guidelines

## Required Context

- Before making gameplay, architecture, or system-level changes, read `System.md` to understand the current game systems, usage patterns, and logic architecture.
- When adding, removing, or meaningfully changing any gameplay system, update `System.md` in the same task.
- If a requested change affects a documented system, keep the implementation and `System.md` synchronized.

## Language and Implementation

- All code must be written in C# unless the user explicitly requests otherwise.

## Planning Before Generation

- For any relatively complex system, feature, or architectural change, first provide a clear implementation plan.
- Do not generate or modify code for complex work until the user has reviewed and approved the proposed plan.
- The plan should describe the intended architecture, key components, data flow, and any important trade-offs or assumptions.

## Scope Control

- Keep changes focused on the user's request.
- Avoid introducing unrelated refactors, dependencies, or framework changes unless they are necessary and approved.
