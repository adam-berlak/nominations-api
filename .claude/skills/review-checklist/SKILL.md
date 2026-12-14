---
name: review-checklist
description: Checklist for reviewing changes in NominationsApi before committing or opening a pull request.
---

# Review checklist

Run `git status` and `git diff` (staged and unstaged), then confirm each item:

- [ ] **Tests added or updated.** Every behavior change has a test in `NominationsApi.Tests/` or a `*.spec.ts` file. `dotnet test NominationsApi.Tests` passes, and `npm test` passes for UI changes.
- [ ] **No hand-written or edited migrations.** New migrations come from `dotnet ef migrations add <Name>`. No existing file in `Migrations/` is modified or renamed.
- [ ] **No secrets.** No tokens, passwords, keys or connection strings with credentials, and no credentials in git remote URLs.
- [ ] **API shape unchanged unless approved.** Routes, HTTP methods, and request or response fields are the same, or the user approved the change. Check `nominations-ui/src/app/services/nomination.service.ts` for affected callers.
- [ ] **Scheduling math cannot exceed capacity.** Cut volumes are floored to 4 decimal places using `decimal`, only `Pending` nominations are scheduled, and a test proves total scheduled volume never exceeds capacity.
- [ ] **Commit messages explain why.** Each commit is small and its message gives the reason for the change, not just what changed.

Report any unchecked item with its file and line before committing.
