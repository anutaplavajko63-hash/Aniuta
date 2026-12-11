# Lab 17 — Test Scenarios & Verification Notes

## Scope
Console bike rental application using strict fixed-size arrays (`CAPACITY = 100`, `MAX_USERS = 30`, `MAX_CATEGORIES = 30`), manual counters, array shifting on delete, CSV export/import, and action audit logging.

## Key Verification Scenarios
1. **Boundary probes (`0`, `1`, `100`, `101`):** verify empty state (`0`), single record (`1`), exact capacity limit (`100`), and overflow rejection (`101`) without out-of-range exceptions.
2. **Blank & whitespace inputs:** reject empty or whitespace-only strings during authentication, registration, and item creation/editing.
3. **Date & price rules:** validate date constraints (`VerifyDateRuleCase_041`), capacity guards (`VerifyCapacityGuardCase_042`), and minimum price rules (`MIN_PRICE`).
4. **Summary & file I/O:** guard summary statistics against division by zero / `NaN` on empty arrays; handle missing, malformed, or locked files safely.
5. **Debugger & audit log:** inspect loop counters/locals (`RunLoopInspectionForDebugger`) and verify events recorded in `data/test_audit.log`.
