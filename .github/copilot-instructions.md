# SPO Sync Tool – Copilot Instructions

## Project Context

This is a **rewrite** of a legacy .NET Framework 4.7 Windows Service (`SharePoint.DataLoader`) for Hofstädter Építőanyag Centrum.
The original application is no longer functional due to Microsoft's deprecation of legacy SharePoint authentication (`SharePointOnlineCredentials` / username+password).
The source code was not handed over; the legacy code in `legacy/` was decompiled with DotPeek and is **reference-only**.

---

## Goal

Rewrite the application cleanly in **.NET 10** with modern authentication, preserving the original business logic.

---

## Technology Stack

| Concern | Technology |
|---|---|
| Runtime | .NET 10 |
| Host | Worker Service → Windows Service (`UseWindowsService()`) |
| Scheduling | **TickerQ** |
| SharePoint | **PnP.Core SDK** (modern Entra App Registration) |
| CSV parsing | **CsvHelper** |
| Logging | **Serilog** (daily rolling file + console sink) |
| Configuration | `appsettings.json` + `IOptions<T>` |

> Do NOT use Quartz.NET, SharePointOnlineCredentials, or the legacy CSOM username/password pattern.

---

## Authentication

Use **Entra App Registration** (Azure AD) with client credentials:
- `TenantId`, `ClientId`, `ClientSecret` (or certificate thumbprint)
- Permissions required on the App Registration: `Sites.ReadWrite.All` (SharePoint)
- Configure PnP.Core via `services.AddPnPCore(...)` with `IAuthenticationProvider`

Reference doc for Entra App registration: `M365_Assessment_Alert.docx` (provided separately).

---

## Business Logic

### Scheduled Job
A single TickerQ job runs once daily at a configurable hour (`StartHour` setting).
It executes three synchronization steps **in sequence**:

---

### 1. Products sync (`Cikkek`)
- **CSV config key**: `ProductsFileName`
- **SharePoint list**: `Cikkek`
- **Key field**: `ProductCode`
- **Field count**: 6
- **Logic**: Read CSV → for each row, query SP list by `ProductCode`
  - Not found → `AddItem` (create)
  - Found → `UpdateItem` (update all fields)

### 2. Customers sync (`Vevők`)
- **CSV config key**: `CustomersFileName`
- **SharePoint list**: `Vevok`
- **Key field**: `VevoKod`
- **Field count**: 9
- **Logic**: same create-or-update pattern

### 3. Suppliers sync (`Szállítók`)
- **CSV config key**: `SuppliersFileName`
- **SharePoint list**: `Szallitok`
- **Key field**: `SupplierCode`
- **Field count**: 4
- **Logic**: same create-or-update pattern

> Actual field names and CSV column mappings must be derived from the files in `legacy/` and `examples/`.
> Update this file once the legacy models are known.

---

## Configuration Schema (`appsettings.json`)

```json
{
  "Serilog": {
    "MinimumLevel": "Information",
    "WriteTo": [
      { "Name": "Console" },
      {
        "Name": "File",
        "Args": {
          "path": "Log/log.txt",
          "rollingInterval": "Day",
          "retainedFileCountLimit": 14
        }
      }
    ]
  },
  "SyncSettings": {
    "SpsUrl": "https://tenant.sharepoint.com/sites/sitename",
    "FilePath": "C:\\Data",
    "ProductsFileName": "products.csv",
    "CustomersFileName": "customers.csv",
    "SuppliersFileName": "suppliers.csv",
    "StartHour": 2
  },
  "SharePoint": {
    "TenantId": "",
    "ClientId": "",
    "ClientSecret": ""
  }
}
```

Sensitive values (`ClientSecret`, credentials) must **never** be committed to source control.
Use `appsettings.Production.json` (gitignored) or environment variables / secrets manager in production.

---

## Recommended Project Structure

```
SPO_Sync_Tool/
  Models/
    Product.cs
    Customer.cs
    Supplier.cs
  Services/
    ISharePointService.cs
    SharePointService.cs
    ICsvService.cs
    CsvService.cs
  Jobs/
    SyncJob.cs           ← TickerQ job
  Configuration/
    SyncSettings.cs      ← IOptions<SyncSettings>
    SharePointSettings.cs
  Worker.cs              ← BackgroundService (minimal, delegates to SyncJob)
  Program.cs
legacy/                  ← DotPeek decompiled source (reference only)
examples/                ← Sample CSV files (reference only)
```

---

## Implementation Steps

1. **Add NuGet packages**
   - `TickerQ`
   - `PnP.Core` + `PnP.Core.Auth`
   - `CsvHelper`
   - `Serilog.AspNetCore` + `Serilog.Sinks.File`
   - `Microsoft.Extensions.Hosting.WindowsServices`

2. **Configure `Program.cs`**
   - `builder.Host.UseWindowsService()`
   - Register Serilog
   - Register `IOptions<SyncSettings>` and `IOptions<SharePointSettings>`
   - Register PnP.Core with Entra credentials
   - Register TickerQ
   - Register `ISharePointService`, `ICsvService`

3. **Define models** (`Product`, `Customer`, `Supplier`)
   - Use `legacy/` and `examples/` CSV files to determine exact fields and types
   - Add CsvHelper `ClassMap` for each model

4. **Implement `CsvService`**
   - Reads CSV from `FilePath + FileName`
   - Returns typed list; if file not found → log warning, return empty list

5. **Implement `SharePointService`**
   - `GetAllItemsByKey<T>(string listName, string keyField)` → returns `Dictionary<string, ListItem>`
   - `CreateItem(string listName, Dictionary<string, object> fields)`
   - `UpdateItem(string listName, int itemId, Dictionary<string, object> fields)`

6. **Implement `SyncJob` (TickerQ)**
   - `[TqRecurring("sync-job", CronExpression = "0 {StartHour} * * *")]` or equivalent TickerQ API
   - Calls Products → Customers → Suppliers sync in sequence
   - Logs start/finish/counts (created, updated, skipped) per entity type

7. **Testing**
   - Test against the **test SharePoint site** (URL provided by Bálint)
   - Verify create and update paths for each list
   - Check log rotation (14-day retention)

8. **Deployment**
   - `sc create` or `New-Service` PowerShell to register as Windows Service
   - Use a service account with appropriate permissions
   - Store secrets in environment variables or a secrets file outside the repo

9. **Documentation**
   - Developer documentation (architecture, config reference)
   - Installation guide (Windows Service setup, Entra App Registration steps)

---

## Legacy Code Usage

Files in `legacy/` are DotPeek output — **read them to understand field names, CSV mappings, and SharePoint column names**.
Do NOT copy the old code. Rewrite from scratch using .NET 10 idioms.

Key things to extract from legacy code:
- Exact CSV column headers and their mapped SharePoint field names
- Any data transformations or type conversions
- Error handling behaviour
- Any edge cases in the sync logic

---

## Constraints & Rules

- All async methods must use `CancellationToken`
- Never use `Thread.Sleep`; use `await Task.Delay` or TickerQ scheduling
- Use `ILogger<T>` everywhere (backed by Serilog)
- Use `IOptions<T>` for all configuration — no hardcoded strings
- Secrets must not be in source control
- Handle missing CSV files gracefully (warn + skip, do not crash)
- Log every created and updated SharePoint item
