# Examples – Sample CSV Files

Place sample CSV files here so GitHub Copilot can determine exact column headers and data formats.

## Expected files

| File | Entity | SharePoint list |
|---|---|---|
| `products.csv` | Products / Cikkek | `Cikkek` |
| `customers.csv` | Customers / Vevők | `Vevok` |
| `suppliers.csv` | Suppliers / Szállítók | `Szallitok` |

## How this folder is used

Copilot will read these files to:
- Determine exact CSV column names and their order
- Map CSV columns to SharePoint field (internal) names
- Detect data types (string, number, date, etc.)
- Generate the correct CsvHelper `ClassMap` for each model

## Tips

- Include a header row in each CSV
- A few representative data rows are enough — no need for the full dataset
- If the real CSV uses a non-comma separator (e.g. semicolon), note it in a comment here
