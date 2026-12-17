# Stored procedures and functions

These `.sql` files are the source of truth for every programmable object in the database.
`Functions/` and `Procedures/` are embedded as resources (see the `.csproj`) and applied by the
`ProgrammableObjects` migration through `MigrationBuilder.SqlFromResource(...)`.

## Rules

- **One object per file**, named exactly after the object.
- **No `GO` batch separators.** `MigrationBuilder.Sql()` sends the whole file as a single batch;
  EF does not split on `GO`, and `CREATE OR ALTER` has to be the first statement in its batch.
- **Always `CREATE OR ALTER`**, never bare `CREATE`, so applying a migration twice is safe.
  (Requires SQL Server 2016 SP1 or later, or Azure SQL.)

- **Never `GETDATE()`** (nor `GETUTCDATE()`, `SYSDATETIME()`): use `dbo.fn_BusinessNow()`, the shop's local time (UTC+06:00). The
  server clock is UTC, a day behind before 06:00 in Dhaka. Read it once into a variable rather
  than calling it per row in a `WHERE`. Don't reference it from a column default or other
  schema object: SQL Server then refuses to `ALTER` the function.

## Changing a procedure

Edit the file in place, then add a migration whose `Up()` re-runs just that file:

```csharp
migrationBuilder.SqlFromResource("sp_AddSales.sql");
```

Note the trade-off this design accepts: resources are read at **runtime**, so replaying an old
migration emits the *current* file contents, not the contents as of that migration. History is
therefore not faithful — but a database built from scratch always converges on the latest
procedure bodies, which is the property that matters here.

**A procedure must not reference a column added by a later migration.** On a fresh database the
`ProgrammableObjects` migration creates every procedure from the *current* files, long before
later migrations run. SQL Server defers a missing *table* until execution, but a missing
*column* of an existing table fails `CREATE OR ALTER` and breaks `database update` on an empty
database (the integration tests catch this: they always start from one). Prefer designs that
need no new column; otherwise the procedure change has to wait for a follow-up migration, or
reference the column through dynamic SQL.

## `Unused/`

Objects that exist in the legacy database but have no caller: `ALL_TABALE_AND_SP` (a developer
scratch dump, not a real object), `sp_ZakatCalculation`, and `sp_GenerateInvoiceNo` /
`fn_GenerateInvoiceNo` (both superseded by `usp_NextDocumentNumber`: they read MAX()+1, which let
concurrent postings pick the same number). They are kept for reference and are **not** deployed.

## Document and voucher numbers

Every number (sale, purchase, both returns, ledger vouchers) comes from
`usp_NextDocumentNumber`, which increments a row of `DocumentNumberCounters` inside the posting
transaction. Never generate a number with `MAX()+1` or `TOP 1 ... ORDER BY`: two concurrent
postings read the same value.

## Ledger vouchers belong to their document

A procedure that posts ledger rows for a document must capture the voucher number from
`usp_InsertAccountTransaction_Fix` (`@VoucherNoOut = @Voucher OUTPUT`) and record it in
`DocumentVouchers` (VoucherNo, SourceType, SourceID). That link is how deleting the document
reverses exactly its vouchers (`usp_ReverseDocument`); an unlinked document cannot be deleted.
