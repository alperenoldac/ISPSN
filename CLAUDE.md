# CLAUDE.md — ISPSN

Graduation project (SEN499, solo): Industrial Spare Parts Sharing Network — a closed B2B web app where factories in the same industrial zone share unused spare parts. Companies stay anonymous until a Loan/Replacement request is accepted. ASP.NET Core MVC + PostgreSQL.

## Working with the student
- The student (Alperen) owns the project and must explain every line in the final Q&A.
- Talk to him in Turkish. Code, comments, identifiers, commit messages and documents are in English.
- Before changing files, give a short plan. After changing, briefly explain what changed and why.
- He uses macOS (zsh, Cmd shortcuts).

## Hard rules
1. Never run `git commit`, `git push`, `git merge`, `git rebase`, `git reset --hard` or any force/delete git command. Read-only git (`status`, `diff`, `log`) is fine. The student commits, pushes and opens PRs himself.
2. Never add a NuGet package without asking first. Approved: Npgsql.EntityFrameworkCore.PostgreSQL, Microsoft.EntityFrameworkCore.*, Microsoft.AspNetCore.Identity.*, xunit, Microsoft.NET.Test.Sdk, xunit.runner.visualstudio, NSubstitute, coverlet, Microsoft.AspNetCore.Mvc.Testing, MailKit, SkiaSharp, SkiaSharp.NativeAssets.Linux.NoDependencies. Anything else: explain why and wait.
3. Do only the task asked. No new features, technologies or scope. If something seems necessary, propose it with a reason and wait for approval.
4. No secrets in the repository (code, appsettings*.json, tests, README, commit messages). Local secrets go to .NET User Secrets; Docker reads a git-ignored `.env`.
5. Never weaken security to make something work: no removing `[Authorize]`, no `[AllowAnonymous]` (except login, forgot-password, reset-password), no disabling antiforgery, no `Html.Raw` on user content, no string-concatenated raw SQL, no swallowing exceptions to pass a test. Stop and explain instead.
6. Ask before deleting files or running downloads/installs (`rm`, `curl`, `brew`, `dotnet tool install`).
7. If something is unknown or unverified, say so. Do not invent APIs, options or package versions.

## Tech stack (locked)
.NET 10 (LTS), C#, ASP.NET Core MVC with Razor views (no SPA, no separate REST API), ASP.NET Core Identity (cookie auth; roles PlatformAdmin, CompanyManager, Technician), PostgreSQL 18 + EF Core 10 (Npgsql, Code First migrations, `xmin` concurrency token), `BackgroundService` for jobs, MailKit + Mailpit for e-mail, SkiaSharp for images, xUnit + NSubstitute for tests, GitHub Actions CI.
Deliberately NOT used: MediatR, AutoMapper, FluentAssertions, CQRS, microservices, Redis, message queues, generic repository.

## Architecture (Clean Architecture "lite")
- `src/ISPSN.Domain` — entities, enums, business rules; no dependencies.
- `src/ISPSN.Application` — use-case services and interfaces (repositories per aggregate, IUnitOfWork, IClock, ICurrentUser, IIdentityService, IEmailSender, IImageProcessor); depends on Domain only.
- `src/ISPSN.Infrastructure` — EF Core DbContext, repositories, Identity, background job, MailKit sender, SkiaSharp processor, first-admin seeder; depends on Application and Domain.
- `src/ISPSN.Web` — MVC controllers, views, DI composition; depends on Application and Infrastructure.
- `tests/ISPSN.Domain.Tests`, `tests/ISPSN.Application.Tests` (unit), `tests/ISPSN.IntegrationTests` (WebApplicationFactory + real PostgreSQL).
- Rich domain model: rules live in entities and are tested without mocks. Application services stay thin.
- Manual mapping to ViewModels; forms bind to input models, never to entities.

## Security essentials
- Every query on company-owned data filters by the current user's CompanyId; another company's resource returns 404.
- Search and listing views never expose the owner company (HTML, URLs, photo ids/names, image metadata).
- Photos: JPEG/PNG checked by content, max 5 MB, re-encoded to remove EXIF, stored in PostgreSQL under a random GUID, served only by the `[Authorize]` PhotosController.
- All state-changing actions are POST with antiforgery tokens.
- Only synthetic data (e.g. `technician1@demo.local`).

## Commands (from the repo root)
- `dotnet build`
- `dotnet test`
- `dotnet format --verify-no-changes`

A change is done only when build and tests pass.
