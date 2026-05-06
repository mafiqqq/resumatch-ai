## ResuMatch UI/UX Bug Fixes — Implementation Plan

Five focused, scoped fixes. Each is independent and reversible.

---

### Fix 1 — Dashboard status chip looks active (not disabled)

**File:** `Frontend/src/components/dashboard/RecentApplicationsList.tsx`

- The status chip already uses colored classes per status, but the `SelectTrigger` lacks an affordance. Update its styling so it clearly reads as interactive:
  - Add hover state: `hover:brightness-110 hover:border-current/60 cursor-pointer`.
  - Ensure a `ChevronDown` icon (lucide) renders to the right of the label inside the trigger (shadcn `SelectTrigger` already renders one but it's currently low-contrast; force `text-current opacity-80` so it inherits the chip color).
  - Bump font weight to `font-semibold` and ensure the colored variants always apply (no fallback to muted gray on unknown statuses besides the neutral default).
- Keep dropdown options + interaction unchanged.

---

### Fix 2 — Consistent "Save Changes" button across Profile tab

**Files:**
- `Frontend/src/components/profile/SummarySection.tsx`
- `Frontend/src/components/profile/SkillsSection.tsx`
- `Frontend/src/components/profile/ExperienceSection.tsx`
- `Frontend/src/components/profile/EducationSection.tsx`
- `Frontend/src/components/profile/BasicInfoSection.tsx`

For every save action in these sections:
- Label: **"Save Changes"** (replace any "Save", "Save Summary", etc.).
- Variant: primary filled `<Button>` (default variant), `size="default"`.
- Position: bottom-left of each section card, on its own row beneath the form fields, aligned to the form's left edge. Remove the in-header save button in `SummarySection`.
- Loading state: `<Loader2 className="animate-spin mr-2" />` + "Saving…".

---

### Fix 3 — Left-align New Application form

**File:** `Frontend/src/pages/Apply.tsx`

- Replace `mx-auto w-full max-w-[720px]` wrapper with `w-full max-w-[720px]` (drop `mx-auto`) so the form anchors to the left like the Profile tab. No other layout/styling changes.

---

### Fix 4 — Persist form data on generation error + Try Again retry

**File:** `Frontend/src/pages/Apply.tsx`

- Form state already lives in component state, but currently when `status === "Failed"` the inputs remain disabled (`inputsDisabled = status !== null`) and the only action is `Try Again` which calls `resetAll()` (wipes the form). Fix:
  - On `Failed`: keep the field values populated; re-enable inputs (or keep disabled but show them) and show an inline error alert in the status card with a **Try Again** button.
  - **Try Again** must NOT clear the form. It should re-run `handleSubmit()` with the current `jobTitle`, `companyName`, `jobDesc` values (close the previous SSE source first, reset `status` to `null`, then submit again).
  - Add a separate "Start Over" link/button for users who want to clear the form (preserves the old reset behavior, but is no longer the default).
  - Confirm no page reload paths exist (none found — current behavior is purely state-driven; the perceived "refresh" comes from `resetAll`).
- Same treatment for 401/network errors in `handleSubmit` catch block: keep form values intact (already the case) and surface the inline retry option.

---

### Fix 5 — "View Job Description" uses detail endpoint

**Files:**
- `Frontend/src/services/applicationsService.ts`
- `Frontend/src/components/dashboard/RecentApplicationsList.tsx`

Service additions:
```ts
export interface JobApplicationDetail {
  id: string;
  jobTitle: string;
  companyName: string;
  jobDescription: string;
  status: string;
  createdAt: string;
}
async getById(id: string): Promise<JobApplicationDetail>
// GET /api/applications/{id}, credentials: "include", 401/!ok handling
```

Component changes (`RecentApplicationsList.tsx`):
- Replace current `viewing` state (full list item) with `viewingId` + `detail` + `detailLoading` + `detailError`.
- When the eye icon is clicked: set `viewingId`, open dialog, fetch `applicationsService.getById(id)`, render:
  - Loading: skeleton lines inside the dialog body.
  - Success: title `${jobTitle} — ${companyName}`, scrollable `jobDescription` text.
  - Error: inline error message + Retry button inside the modal body.
- For sample/mock rows (`id` starts with `sample-`), keep the existing inline rendering (skip the network call) so the seeded preview still works.
- Leave `applicationsService.list()` and the list call untouched.

---

### Notes
- No new npm packages.
- No backend changes.
- TypeScript strict; no `any` introduced.
- Mobile responsiveness preserved (chip wraps on small screens, save buttons remain full-width-friendly via default sizing).