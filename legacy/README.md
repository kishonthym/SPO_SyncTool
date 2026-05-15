# Legacy – Decompiled Source Reference

Place the DotPeek-decompiled output of the original `SharePoint.DataLoader.exe` and its dependencies here.

## What belongs here

- All `.cs` files exported from DotPeek
- The original `SharePoint.DataLoader.exe.config` configuration file
- Any other decompiled assembly files from the original solution

## How this folder is used

These files are **reference only**. GitHub Copilot will use them to:
- Identify exact model field names (`Product`, `Customer`, `Supplier`)
- Identify SharePoint column (internal) names mapped from CSV columns
- Understand any data transformations or type conversions applied before syncing
- Understand error handling and edge cases in the original logic

## What NOT to do

- Do not copy legacy code directly into the new project
- Do not commit credentials or secrets found in `.config` files — remove them first
