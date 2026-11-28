# Security Review

## Finding 1: Any authenticated user can update or reassign tasks

- **Severity:** High
- **Confidence:** 9/10
- **Affected endpoint:** `PUT /api/zadania/{id}`
- **Relevant files:**
  - `src/backend/OnlyShrooms/OS.WebApi/Controllers/ZadanieController.cs:50`
  - `src/backend/OnlyShrooms/OS.Repository/Repositories/ZadanieRepository.cs:39`

### Vulnerability

The task update endpoint requires authentication but does not verify that the caller is authorized to modify the requested task. The update repository query selects only by task ID, so an authenticated caller could enumerate task IDs and change task fields or assignments belonging to another user.

### Exploit scenario

A caller that bypasses the GUI can send a direct `PUT` request with a known or guessed task ID and alter task details or assignment fields. The API does not establish ownership or role-based authority before changing the entity.

### Recommended fix

Resolve the caller identity from the authenticated principal and enforce an authorization policy before the update is performed. The service or repository should verify that the caller is the creator, assignee, or an authorized administrator. Apply the same restriction to the repository query or update predicate, and return `403 Forbidden` for an authenticated caller who lacks task management authority.
