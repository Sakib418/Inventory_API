# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Commands

```powershell
dotnet build InventoryAPI.sln                                  # build all 4 projects (net8.0)
dotnet run --project src/InventoryAPI.Api                      # http://localhost:5297 / https://localhost:7085, opens /swagger
dotnet publish ./src/InventoryAPI.Api/InventoryAPI.Api.csproj -c Release -o ./publish
```

EF migrations (Infrastructure holds the DbContext, Api is the startup project). The EF CLI is
pinned to 8.0.19 in [.config/dotnet-tools.json](.config/dotnet-tools.json), so run `dotnet tool
restore` once — a newer global `dotnet ef` against these net8.0 projects is the wrong tool:

```powershell
dotnet tool restore
dotnet dotnet-ef migrations add <Name> -p src/InventoryAPI.Infrastructure -s src/InventoryAPI.Api
dotnet dotnet-ef database update -p src/InventoryAPI.Infrastructure -s src/InventoryAPI.Api
```

**Never pass `--no-build` to `migrations add`** — EF then diffs against the previously compiled
model snapshot and scaffolds a migration full of phantom drops.

`ConnectionStrings__DefaultConnection` as an environment variable overrides the appsettings value
for both the app and the CLI, which is the tidiest way to point at a scratch database.

```powershell
dotnet test tests/InventoryAPI.IntegrationTests              # needs Docker running
dotnet test tests/InventoryAPI.IntegrationTests --filter StockGuardTests
```

[tests/InventoryAPI.IntegrationTests](tests/InventoryAPI.IntegrationTests) is the test suite:
API-level integration tests, not unit tests. `ApiFactory` starts a throwaway SQL Server 2022
container (Testcontainers) and runs the real API in-process (`WebApplicationFactory<Program>`);
the database is built by the app's own startup migrations, so every run also proves an empty
database migrates into a working system. Tests call HTTP endpoints and then assert on the rows
written (`Db`). `Scenario` gives each test its own supplier/customer/products so tests can share
one database; all tests run sequentially in one collection. Unit tests would add little here —
the rules that matter live in stored procedures. CI ([.github/workflows](.github/workflows)) runs
`dotnet test` on push+PR to `master`; GitHub's ubuntu runners have Docker.

## Deployment (MonsterASP)

Production is hosted on MonsterASP, whose **Git deploy** ("Build .NET app",
`src/InventoryAPI.Api/InventoryAPI.Api.csproj`) watches the **`deploy`** branch and runs
`dotnet publish` on every push to it (Deploy on push webhook). Nobody pushes to `deploy` by hand:
the `deploy` job in `ci-cd.yml` runs on a push to `master` after the tests pass, applies migrations
to production with an EF migrations bundle (secret `DB_CONNECTION` in the `production`
environment), and only then fast-forwards `deploy` to that commit. A failed migration stops the
deploy with the old version still live. MonsterASP's build runs no tests or migrations, so keep
`Database__AutoMigrateOnStartup` off there. Production settings are MonsterASP environment
variables (Website → Scripting → Environment variables, `__` for nesting), not a deployed
`appsettings.Production.json`; changing one needs **Restart application**.

## Configuration

`appsettings.Development.json` / `.Production.json` are gitignored; [appsettings.Example.json](src/InventoryAPI.Api/appsettings.Example.json) is the template — `ConnectionStrings:DefaultConnection` (SQL Server), `JWT:{Secret,ValidIssuer,ValidAudience}`, `Database:AutoMigrateOnStartup`, `Reports:TicketLifetimeSeconds` (optional), Serilog sinks. Swagger is on in Development, and in Production only when `Swagger:Enabled` is true (togglable as the `Swagger__Enabled` environment variable without redeploy).

## Architecture

Four projects, one-way dependencies: `Api → Application + Infrastructure → Application → Domain`.

- **Domain** — plain entity classes, no dependencies.
- **Application** — `I*Service` interfaces, DTOs, and the report model types ([Reports/ReportModels.cs](src/InventoryAPI.Application/Reports/ReportModels.cs)). `AddApplication()` is currently an empty registration hook.
- **Infrastructure** — every service implementation, EF `InventoryDbContext`, Identity, the report engine. `AddInfrastructure(configuration)` registers everything; add new services there.
- **Api** — thin controllers (`[Route("api/[controller]")]`, `[ApiController]`) that delegate straight to an `I*Service`. Auth is JWT bearer and **global**: a fallback policy in `Program.cs` requires an authenticated JWT on every endpoint, so new endpoints are protected by default. Opt out explicitly with `[AllowAnonymous]` — today only login/register/refresh, `/health` and `/`. Report files (`/api/reports/export`, `/download`) accept the JWT **or** a short-lived ticket from `POST /api/reports/ticket`, bound to that exact report request ([Security/ReportTickets](src/InventoryAPI.Api/Security/ReportTickets.cs) + `[ReportAccess]`); the frontend fetches reports with the JWT and opens the downloaded blob. The policy names the JwtBearer scheme because `AddIdentity` makes the Identity cookie the default scheme. `register` is anonymous but downgrades the requested role to what the caller may grant (anonymous → `User`; only a SuperAdmin can create a SuperAdmin).
- **Paged lists** — `GET /api/Product/{products|Customer|suppliers|brands|categories}/paged?page=&pageSize=&search=` (page 1-based, < 1 → 1; pageSize default 25, clamped 1..100; search trimmed, case-insensitive contains, blank = no filter) return `{ items, page, pageSize, totalCount, hasMore }` ([PagedResult](src/InventoryAPI.Application/DTOs/Common/PagedResult.cs)). `items` have exactly the full-list item shape (customers/suppliers with the ledger-derived `outstandingBalance`, computed for the page only) and the same ID-ascending order; filter, count and Skip/Take run in SQL via `ToPagedResultAsync`. Search fields: products → description, product code, barcode, category name, brand name; customers/suppliers → name, phone, email; brands/categories → name. The unpaged lists stay for pickers.

### The database is code-first

Migrations own **everything** — tables, stored procedures, functions and static reference data.
`dotnet dotnet-ef database update` against an empty database yields a working system; nothing has
to be restored or hand-run. Migrations, in order:

| Migration | Contents |
|---|---|
| `InitialCreate` | Identity + 25 business tables, computed columns, unique indexes, FKs |
| `ProgrammableObjects` | every procedure and function (applies all embedded files, functions first) |
| `SeedReferenceData` | `ReferenceType`, `GeneralLedger` chart of accounts, a placeholder `Company` for report headers, and the menu tree — all `IF NOT EXISTS` |
| `StockGuardsAndAtomicPosting` | re-runs the guarded posting procs + `fn_GetBatchAvailability` on existing databases |
| `DocumentNumberCounters` | the counter table + `usp_NextDocumentNumber`; re-runs every proc that issues a number |
| `PurchaseLedgerAccount` | purchases debit GL 16 and post their payment; moves historical purchase debits from GL 17 to 16 |
| `TrialBalanceControlAccounts` | trial balance with Receivable/Payable lines and net balances; dashboard supplier-due sign |
| `ServerSideTotals` | `SaleDetails.LineTotal` net of `ItemDiscount` %; refund/return price caps; return lookup shows paid price |
| `QuickFixes` | two sidebar report links fixed; payments only through cash/bank/mobile ledgers, method derived from the ledger |
| `ReportCorrectness` | P&L with cost of goods sold; aging applies payments oldest-first; dashboard months limited to this year |
| `LocalReports` | invoice report by `@SaleID` as well as `@InvoiceNo`; `usp_GetQuotationReport` for the Quotation report |
| `DatabaseIntegrity` | 10 foreign keys (added WITH NOCHECK, trusted when no orphans), ledger indexes, NOT NULL stock columns, conditional stock CHECKs; `SalesReturnDetails.GRNID` nullable |
| `PartyBalances` | customer/supplier list procs keep the opening balance and sign suppliers Cr − Dr |
| `QuotationNumbering` | quotation numbers from `usp_NextDocumentNumber`; unique `QuotationNo` where the data allows |
| `BusinessDate` | `fn_BusinessNow()` (UTC+6) replaces `GETDATE()` in every procedure; date column defaults in shop time |
| `DocumentVoucherReversal` | `DocumentVouchers` links vouchers to documents (backfilled by exact description); `usp_ReverseDocument`; aging skips reversed pairs |
| `ReportFixes` | sales details: returns per line, one row per line, whole last day; purchase details last day; invoice outstanding by posting order; stock movement batch availability + product status |
| `SalesListNullableUser` | no SQL: snapshot only, `SalesDTO.UserID` nullable (sales no longer write `Sales.UserID`; the NULL 500'd `GET /api/Sales/sales`) |
| `BrandCreatedAtShopTime` | `sp_AddBrand` stamps `CreatedAt` with `fn_BusinessNow()` (it used `GETUTCDATE()`) |

Foreign keys between stock/sales tables that have no navigation property are declared in
[IntegrityRelationships](src/InventoryAPI.Infrastructure/Persistence/Configurations/IntegrityRelationships.cs).
A foreign key added to existing tables must tolerate orphan rows in production: see
`AddForeignKeyTolerantOfOrphans` in the `DatabaseIntegrity` migration.

Mapping lives in one `IEntityTypeConfiguration` per entity under
[Persistence/Configurations/](src/InventoryAPI.Infrastructure/Persistence/Configurations/), picked
up by a single `ApplyConfigurationsFromAssembly` call; `OnModelCreating` holds nothing else.
Entity property names are singular and match their columns, and `ToTable` pins each to its real
table name (several differ: `Sale`→`Sales`, `GeneralLedger` is what the API calls "payment
ledger", `PurchaseReturn`→`PurchaseReturns`).

Stored procedures are source-controlled as one file per object under
[Persistence/Sql/](src/InventoryAPI.Infrastructure/Persistence/Sql/) and embedded as resources.
**Read [Persistence/Sql/README.md](src/InventoryAPI.Infrastructure/Persistence/Sql/README.md)
before editing one** — the rules (one object per file, no `GO`, always `CREATE OR ALTER`) are
load-bearing, and changing a procedure means editing its file plus a migration that re-runs it.

### Data access: two paths on purpose

- **EF LINQ** via `InventoryDbContext` for ordinary CRUD.
- **Stored procedures** for transactional posting and all reporting, through
  `IStoredProcedureExecutor<T>` → [SqlHelper](src/InventoryAPI.Infrastructure/Persistence/SqlHelper.cs).
  These allocate invoice/voucher numbers, move `Products.SIH`, record batch movements and
  write double-entry rows via `usp_InsertAccountTransaction_Fix`. Don't reimplement them in EF.
  Each posting (sale, purchase, either return) runs header + lines in **one transaction**
  (`BaseService.ExecuteInTransactionAsync`); `SqlHelper` enlists every command in the
  context's current transaction, and the posting procs run with `XACT_ABORT ON`, so a failure
  anywhere rolls the whole document back. Never post lines from a controller loop.
  Procs reject business-rule violations with `THROW 50000+`; `SqlHelper` turns those into
  `BusinessRuleException`, which the middleware returns as **400 `{ "error": "..." }`**.
  `sp_UpdateCategory` / `sp_DeleteCategory` also stay on the SP path — they write the
  `CategoryHistory` audit row.

**Document and voucher numbers** (`S26-12-000042`, `P…`, `SR…`, `PR…`, vouchers `SA-26-12-03-0007`)
all come from `usp_NextDocumentNumber`, which increments a `DocumentNumberCounters` row
(series + period) inside the posting transaction. Concurrent postings of the same series queue on
that row until the first commits; a rolled-back posting gives its number back, so numbering is
gapless. The first number of a period seeds itself from the highest number already issued, so
pre-existing documents are respected. Never generate a number with `MAX()+1` or `TOP 1`.
Quotations use series `Q` (`ETQ-MM-yyyy-0001`), allocated by `sp_AddQuotationHeader`;
`QuotationService.CreateAsync` saves header and lines in one transaction and reads the number back.
`UX_QuotationHeader_QuotationNo` is created by the `QuotationNumbering` migration only if no
duplicates already exist (raw SQL, not in the EF model).

**Money is derived from the lines** ([DocumentTotals](src/InventoryAPI.Infrastructure/Services/DocumentTotals.cs),
called by the posting services before anything is written). `ItemDiscount` is a **percentage**;
a sale's `Subtotal` = Σ qty × price, `Discount` = invoice discount + line-discount amounts, VAT
from the optional `vatPercent` (else an amount between 0 and the taxable total), and
`PaidAmount` is capped at the grand total (the rest was change). Purchases: subtotal from lines,
0 ≤ discount ≤ subtotal, no overpaying. Return totals = Σ lines. Quotations: each line's `NetAmount` = qty × price, `TotalAmount` = Σ lines,
`GrandTotal` = total + `VatPercent` % (0–100). A client header the lines don't
support (beyond a cent per line) is **rejected with a 400**, never silently overwritten. Refunds
can't exceed the paid unit price and supplier returns the purchase price (detail procs).

**Deleting documents.** `DELETE /api/Sales/sales/{id}`, `/api/Purchase/purchase/{id}` and
`/api/Purchase/purchasereturn/{id}` are Admin/SuperAdmin only (`[AdminOnly]`, which names the
JwtBearer scheme). A delete puts stock and `BalanceQty` back and reverses every ledger voucher the
document posted: posting procedures record each voucher in `DocumentVouchers` (via
`usp_InsertAccountTransaction_Fix`'s `@VoucherNoOut`), and `usp_ReverseDocument` posts a contra
voucher `RV-yy-MM-dd-NNNN` **on the original date**, keeping the originals, so every period nets to
zero. Refused (400): a sale with a customer return, a purchase whose stock was sold or returned, and
any document with no linked voucher (posted before the link and not matched by
`Seed/BackfillDocumentVouchers.sql`). A new posting procedure must link its vouchers too.

**Payment ledgers.** A sale's or purchase's payment must go through a `LedgerType = 'Asset'`
ledger (cash, bank, mobile banking); `GET /api/AccountTransaction/paymentLedger/cash-bank` lists
them for pickers (`paymentLedger` returns the whole chart). The recorded `PaymentMethod` is derived
from the ledger name (`Bank…` → BankTransfer, `Mobile…` → MobileBanking, a cheque number →
Cheque, else Cash), the same naming `usp_DailyCashInHand` uses to find cash ledgers, so keep those
prefixes when renaming ledgers.

**Purchase ledger.** A purchase posts Dr GL 16 "Purchase" / Cr Supplier for the grand total and,
when `paidAmount > 0`, a Payment voucher Dr Supplier / Cr the request's `paymentLedgerID` (required
then; 400 otherwise). `PaymentLedgerID` is request input only (`Ignore`d in the model); the voucher
records it. Ledger rows record the authenticated user's id (`postedBy` from the JWT). GL 17 is
"Purchase Return" and only purchase returns post to it.

**Trial balance** (`usp_GetTrialBalance`) assigns every ledger leg to an account: `GL` legs to
their ledger, `Customer`/`Supplier` legs to "Accounts Receivable/Payable" control lines, other
RefTypes whose `RefID` is a ledger (manual vouchers post `RefType = 'Expense'`) to that ledger,
anything else to an "Unclassified (…)" Suspense line. It shows net balances, so the totals agree.
Reports that read party balances must use the sign of the leg: customers owe Dr − Cr, we owe
suppliers Cr − Dr. The stored `Customers/Suppliers.OutstandingBalance` columns are never maintained;
`CustomerService` / `SupplierService` replace them on read with opening balance + ledger.

**Profit & loss** (`usp_GetProfitAndLoss`) is an income statement: Income ledgers, Cost of Goods
Sold (units sold in the period at their batch's purchase price, via `SalesWiseGRNDetails`; units
without an allocation at the product's average cost; customer returns credited back), Gross
Profit, operating Expense ledgers (Purchase 16 / Purchase Return 17 excluded: they are stock),
Net Profit. **Aging** applies payments to the oldest charges first; the opening balance is the
oldest debt.

**Dates are the shop's local time, UTC+06:00** (Bangladesh has no daylight saving), never the
server clock, which is UTC on Azure. SQL uses `dbo.fn_BusinessNow()` (never `GETDATE()`), C# uses
`BusinessClock.Now` (never `DateTime.Now`; security timestamps stay on `DateTime.UtcNow`), and the
date columns' defaults use the same expression inline (`BusinessTimeSql.Now`) because a default
referencing the function would block every later `CREATE OR ALTER` of it. The offset lives in those
three places; change them together. Rows saved before the `BusinessDate` migration keep their
server-clock dates. Tests that need "today" read `dbo.fn_BusinessNow()`.

**Stock and batches.** A batch is a `(PurchaseID, ProductID)` pair. What is left in it comes from
[fn_GetBatchAvailability](src/InventoryAPI.Infrastructure/Persistence/Sql/Functions/fn_GetBatchAvailability.sql):
`PurchaseDetails.BalanceQty` (bought, less supplier returns) − `SalesWiseGRNDetails.SalesQty`
(sold from it) + `SalesReturnDetails.Quantity` where `GRNID` = the batch (returned to it).
`BalanceQty` is **not** reduced by sales. Invariant: `Products.SIH` = sum of a product's batch
availability. The posting procs refuse to oversell stock or a batch, to return more than an
invoice line or batch supplied, and to return already-sold stock to a supplier; each takes the
`Products` row `WITH (UPDLOCK, HOLDLOCK)` first so concurrent postings of one product serialise.
A sale's batch allocations must add up to its line quantities per product (`SalesService`).
`SIH` and `BalanceQty` are NOT NULL. `CK_Products_SIH_NonNegative` and
`CK_PurchaseDetails_BalanceQty_NonNegative` are added by the `DatabaseIntegrity` migration **only
if no row is negative** (a CHECK on an oversold product would block receiving stock into it); on a
database where they were skipped, fix the negative rows and run the same `ALTER TABLE … ADD
CONSTRAINT`. They live in raw SQL, not the EF model.

**`SqlHelper` binds parameters two incompatible ways, and neither fails loudly:**

- `ExecuteScalarAsync` / `ExecuteNonQueryAsync` match **by property name** against `sys.parameters`
  (cached per SP, invalidated by `modify_date`). An unmatched SP parameter silently becomes
  `DBNull`; unmatched object properties are ignored. `ExecuteScalarAsync` returns the SP's `RETURN`
  value, not a result set.
- `GetAllAsync` / `GetByIdAsync` build `EXEC {sp} @a, @b` from reflected properties, which SQL
  Server binds **positionally** — order and count matter, names don't.

So **never pass an entity**; always pass an explicit anonymous object mirroring the procedure
signature, e.g. `_repo.ExecuteScalarAsync("sp_AddBrand", new { brand.BrandName, brand.CreatedBy })`.
The interface is deliberately narrowed to those four methods so there is no entity-shaped overload
to reach for.

SP result shapes are ordinary classes registered keyless in
[SpResultTypes](src/InventoryAPI.Infrastructure/Persistence/Configurations/SpResultTypes.cs) with
`HasNoKey().ToView(null)` — `ToView(null)` is what keeps migrations from creating tables for them.
They need no `DbSet`; `ExecuteSpSelectAsync<T>` reaches them via `Set<T>()`. **Add any new SP
result type to that list**, or `migrations add` will scaffold a table named after it.

A `FromSql` result materialised into an **entity** must project *every* mapped column, or EF throws
"The required column 'X' was not present" — prefer a dedicated result type over an entity for
partial projections.

[docs/](docs/) no longer holds any SQL — the 43 legacy schema and procedure scripts it used to
carry were superseded by `Persistence/Sql` and deleted (recoverable from git history if ever
needed). What remains there is the SSRS RDL sources, the ERD and testing notes.

### Reports: generated in-process (no SSRS)

`GET /api/reports/export?reportName=…&format=excel|pdf|word` and `GET /api/reports/catalog` →
`IDocumentExportService`; ClosedXML (Excel), QuestPDF Community (PDF), OpenXML (Word). There is
no report server: the SSRS endpoint, service and settings were removed. The RDL files in
[docs/reports/](docs/reports/) are kept only as the layouts the catalog mirrors.

Reports are declarative: [ReportCatalog](src/InventoryAPI.Infrastructure/Reports/ReportCatalog.cs) holds a `ReportDefinition` per report (SP name + a `ReportColumn` per visible field + layout/grouping/totals), mirroring the SSRS RDLs. **To add a report, add one `Build*Report()` to the catalog** — the three renderers in [Reports/Renderers/](src/InventoryAPI.Infrastructure/Reports/Renderers/) turn any definition into a document via the shared [ReportLayoutHelper](src/InventoryAPI.Infrastructure/Reports/ReportLayoutHelper.cs). Notes:

- Query-string params other than `reportName`/`format` are passed straight to the SP; `SqlHelper.ExecuteSpRowsAsync` converts them to the SP's declared types and ignores unknown keys.
- The italic line under a report title is worded for readers by `DocumentExportService.HeaderLine` ("Period: 01-Jan-2026 to 31-Dec-2026", "As on", "Party: Customers") plus the definition's `HeaderFields` (values from the first row, e.g. the Ledger's account name). Keys ending in `ID` are left out.
- `SummaryGroups` on a definition prints those groups as bold result lines (P&L "Gross Profit"/"Net Result", trial balance "TOTAL"); invoice `MetaFields` with no value are left out.
- Quantity and percentage columns use `format: "#,##0.##"`; money keeps the default `#,##0.00`.
- Column headers support `{ParamName}` tokens, substituted from request parameters (mirrors SSRS `=Parameters!X.Value`).
- Company name/address are lifted from the first row's `Company` / `Comapny_Address` fields (note the misspelling — it matches the SPs).
- `reportName=Sample` renders from static rows with no database, for checking the pipeline end-to-end.

### Startup notes

[Program.cs](src/InventoryAPI.Api/Program.cs) delegates to
[DbInitializer.InitializeAsync](src/InventoryAPI.Infrastructure/Persistence/DbInitializer.cs),
which applies pending migrations when `Database:AutoMigrateOnStartup` is set (defaulting to on in
Development, off elsewhere) and then seeds Identity: roles `Admin` / `SuperAdmin` / `User` and a
`superadmin@inventory.com` user, plus a `MenuRole` row per menu for SuperAdmin. Identity is seeded
at runtime rather than in a migration because hashing the password needs `UserManager`. Ordering
matters — the superadmin seeder reads `Menus` and needs the roles to exist.

Startup failures rethrow in Development (a half-applied migration otherwise looks like a working
app with empty endpoints) and are logged-and-swallowed elsewhere, so Production still boots and the
cause shows in the log stream instead of an opaque ANCM 500.30. Serilog writes to
`Logs/log-<date>.txt`; `/health` and a status payload at `/` exist for Azure probes.

### Known gaps

- The update service methods for sales, purchases and purchase returns have **no HTTP surface**
  (header-only; changing lines means delete and re-enter).
- Sales return refunds are capped at the line's paid unit price but do not pro-rate an
  invoice-level discount.
- There are no Receivable / Payable / Inventory / VAT accounts in the chart of accounts: the
  trial balance derives Receivable/Payable control lines from the party legs, and VAT collected
  still lands in Sales Income. Opening balances on Customers/Suppliers/GeneralLedger are not
  posted vouchers, so the trial balance leaves them out (the dashboard dues include them).
- Production `db54494` is **shared with a separate school-api project**. Only the `dbo` schema
  belongs to this app — never run a schema-wide migration or comparison against it unscoped.
