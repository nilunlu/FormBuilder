# FormBuilder — Dynamic Form Engine & Validation System

A layered ASP.NET Core MVC application for creating **JSON-driven forms**, publishing them, validating submissions, and storing answers in SQLite. Includes a Y2K/cyber-pink interface and admin/user accounts.

## Technologies

- C# / .NET 10, ASP.NET Core MVC and ASP.NET Core Identity
- Entity Framework Core 10 + SQLite
- Vanilla JavaScript, HTML, CSS — no frontend build step
- Layered architecture, Repository interfaces, DI, SRP/ISP/DIP and replaceable validation rules (OCP)

## How to run on macOS with Rider

1. Install the **.NET 10 SDK** (already installed if your Rider runs .NET 10 projects).
2. Unzip this folder and open **`FormBuilder.sln`** in JetBrains Rider.
3. Wait for Rider to restore NuGet packages. An internet connection is needed for the first restore.
4. Set **`FormBuilder.Web`** as the startup project. Run it.
5. Open **http://localhost:5083** (see `FormBuilder.Web/Properties/launchSettings.json`).
6. Click **Register** and create the first account. **Only in Development**, the very first registered user becomes `Admin`. The next users become `User`.
7. Open **Studio** → create a form → **Save form**, check **Publish form** → save again → share its `/f/{slug}` URL.
8. Open the public link in an incognito window to test **Guest** responses. Dashboard/Responses will reflect saved data.

You can also run via terminal from the solution folder:

```bash
dotnet restore FormBuilder.sln
dotnet run --project FormBuilder.Web
```

The SQLite database is created automatically at `FormBuilder.Web/App_Data/formbuilder.sqlite` on first run. **Do not commit or distribute this file if it contains real user information.**

### Admin account for non-development environments

Instead of automatically promoting the first user (disabled outside Development), supply both environment variables **before first launch**:

```bash
export FORMBUILDER_ADMIN_EMAIL='admin@example.com'
export FORMBUILDER_ADMIN_PASSWORD='choose-your-own-strong-password1'
```

The application uses them to create an administrator when none exists for that email. **Do not commit passwords** or share an `.env` file. If a user with that email already exists, this bootstrap won't grant the role; adjust their role using a current admin.

## Key functions

- Login / registration, Admin & User roles, account profile, user submission history
- Admin dashboard, form search, form create/edit/delete, publish/unpublish, copyable public URLs
- Visual form editor with **eight field types**: text, email, number, date, textarea, select, radio, checkbox
- Editable JSON source tab, schema validation, form live preview
- Rules: required, email, min/max characters, min/max number, valid option, field matching, visibility based on another field
- Public form filling as **guest** or signed-in user, server-side validation, SQLite submission storage
- Configurable multiple submissions; **single-submission forms require login**, enabling account-based enforcement (guests can still submit multiple-submission forms)
- Submission management, response detail, CSV export (basic spreadsheet-formula injection mitigation)
- Admin user list and Admin/User role changes; cannot demote your own admin account

## Design decisions / constraints

- To keep local development genuinely one-click, **EF Core `EnsureCreated()`** initializes the SQLite database. Migration files are **not generated**; if you evolve the schema, switch to migrations before a production deployment. A database created using `EnsureCreated()` cannot simply be migrated without a migration baseline / rebuild. In development, stop the app and delete the SQLite database **only if you don't need existing data**, then restart.
- Form fields and answers are stored as JSON strings in `Forms.DefinitionJson` and `FormResponses.AnswersJson`. Unlike the earlier 5-table ER proposal, this MVP uses **3 domain entities** (`AppUser`, `Form`, `FormResponse`) plus Identity tables. Separate `FormFields` and `ResponseAnswers` tables are not used.
- Server-side validation is authoritative. Client-side preview validation is convenience only.
- A single-response form requires account sign-in; IP/cookie heuristics would not reliably enforce guest uniqueness. This is an intentional interpretation of the requirement.
- Role-based `Admin` applies to all forms; add per-owner authorization if multi-tenant administration is required.
- Changes to a form JSON after responses exist do not create historical versions; export or version them before changing fields.
- This is a **local prototype**. Before internet deployment, configure HTTPS, email confirmation/password recovery, monitoring, rate limiting, account lockout settings, secrets, data protection key storage and backups. Use an actual migration/deployment process.

## Structure

```
FormBuilder.Web         MVC views, endpoints, Identity, DI bootstrapping, JS/CSS
FormBuilder.Business    Form service and rule-engine classes
FormBuilder.DataAccess  EF Core repositories implementing Common contracts
FormBuilder.Data        EF Core entities, SQLite DbContext, Identity storage
FormBuilder.Common      DTOs, form schema models, service/repository interfaces
```

Dependencies: `Business -> Common`; `Data -> Common`; `DataAccess -> Data, Common`; `Web -> all (composition root)`; `Common -> none`.

## Manual acceptance test

1. Build solution and start web project.
2. Register first user; confirm Dashboard/Studio appear in nav.
3. Create a form with a required email field; publish and save.
4. Open its public link in an incognito window; submit invalid email; verify rejection.
5. Submit a valid guest response; admin Responses shows new record and Dashboard count increases.
6. Edit form, set single submission, save. Guests must sign in; a signed-in user can send **only once**.
7. Test JSON Source editor: add a field and Apply JSON, then save and verify it renders.
8. Create another user, change their role on Users page. They should gain/lose Admin navigation after a fresh login.
9. Download CSV for the form; check rows/headers.

## Status / testing disclosure

The source files and project references were prepared and statically inspected here. This build environment **does not have a .NET SDK or outbound package access**, so we could not execute `dotnet restore`, compile or run an end-to-end browser test in this environment. If Rider reports a build error, retain its exact text for a targeted fix. There are no fabricated successful test results.


## NEW — Creator roles, sharing and embeds

- Registering after the first Development administrator creates a **Creator** account. Existing accounts with the old **User** role stay respondents, and an administrator can promote them from `/admin/users`.
- **Creator** accounts can access `/studio`, `/studio/forms`, `/studio/editor`, and share pages, but can only access **their own** forms and responses. **Admin** can access every form. Server-side ownership checks protect edit, delete, CSV and response reads.
- Use **Share / Embed** from My Forms after publishing. `/f/{slug}` is a direct page; `/embed/{slug}` renders a clean, public, iframe-friendly page.
- The embed submission endpoint `/embed/{slug}/submit` is limited to multi-response public forms and uses same-origin request checks plus per-IP rate limiting. The normal `/f/{slug}/submit` endpoint retains ASP.NET antiforgery checking. The embed endpoint is deliberately anonymous so it cannot enforce an authenticated user response limit.
- Existing SQLite database tables need **no schema changes** for this update; Identity creates the Creator role at startup. Back up `FormBuilder.Web/App_Data/formbuilder.sqlite` before replacing a project directory.
- Form links using localhost will not work on another device; deploy over HTTPS to share publicly. Embedding may be limited by browser privacy settings or the host platform's frame policies.
- The initial Development first-user-admin behavior is suitable ONLY for local prototyping. Disable before deployment and provision admins securely.

## Character validation upgrade

See [VALIDATION_TEST_GUIDE.md](VALIDATION_TEST_GUIDE.md) for visual editor changes and validation tests.


## UI refresh

See `UI_REFRESH_TEST_GUIDE_TR.md` for the Dashboard, Forms filters, Studio unsaved-state / preview and Public Form progress updates. C# domain, database and validation layers remain unchanged.
