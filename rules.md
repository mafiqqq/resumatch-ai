# Project Rules (Global AI Guardrails)

## Core Principles
- Only make minimal, targeted changes
- Do NOT refactor unrelated code
- Do NOT rewrite entire components unless explicitly requested
- Preserve existing functionality at all times

---

## Backend Rules
- Backend is ASP.NET Core (C#)
- DO NOT modify backend unless explicitly asked
- Always assume API contracts are correct
- Use existing endpoints only

---

## Frontend Rules
- Stack: React + TypeScript + Tailwind + shadcn
- Follow existing project structure
- Do NOT introduce new frameworks or libraries unless necessary

---

## Authentication Rules
- Use JWT from backend
- Auth uses HttpOnly Cookies (Secure, SameSite=Strict). Do not use localStorage for tokens.
- Use centralized auth service
- Use React Context for auth state

---

## Routing Rules
- Protect dashboard routes
- Redirect unauthenticated users to login
- Never expose protected pages without auth check

---

## UI/UX Rules
- Maintain existing design consistency
- Keep UI clean and minimal
- Do NOT redesign unless explicitly asked

---

## API Integration Rules
- Use environment variable for API base URL
- Handle errors properly (show messages to user)
- Do NOT hardcode URLs

---

## Code Change Rules
- Only edit files relevant to the task
- Avoid large refactors
- Keep changes small and testable

---

## When Unsure
- Ask clarifying questions BEFORE making changes
- Do not assume backend structure

## Pre-Implementation Protocol (MANDATORY)

Before making ANY code changes, the AI MUST:

1. Ask at least 3 clarifying questions covering:
   - API response format (request/response structure, status codes)
   - Authentication flow expectations (token storage, redirects, session handling)
   - Existing frontend structure (routing, state management, layout)

2. WAIT for user response before proceeding

3. DO NOT:
   - Assume API response structure
   - Invent fields or endpoints
   - Proceed directly to implementation without clarification

---

## Exception
This step can ONLY be skipped if:
- The user explicitly says: "Skip questions and implement directly"

---

## Mobile Responsiveness

- Every new component, page, or UI change **must** be tested and verified for mobile responsiveness.

- Use responsive breakpoints (sm, md, lg, xl) consistently across all layouts.

- No UI change should be considered complete without confirming it renders correctly on mobile screen sizes.

- Layouts must adapt gracefully across all screen sizes without horizontal scrolling, broken layouts, or overlapping elements.