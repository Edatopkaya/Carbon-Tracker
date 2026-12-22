# Carbon Tracker

A .NET MAUI app that turns a company's invoices into a carbon emission report.

Individual project for CET 301, Boğaziçi University, Fall 2026.

![Carbon Tracker](docs/screenshot.png)

## Pages

| Page | What it is for |
|---|---|
| Records | Add, edit and delete invoices |
| Import | Read invoices from an accounting CSV file |
| Report | See the totals by scope and activity, and create the report file |

## What it does

- Records invoices for natural gas, diesel, petrol and electricity
- Imports invoices from an accounting CSV file and reports every bad line by its number
- Calculates emissions and groups them as Scope 1 and Scope 2, as in the GHG Protocol
- Keeps the records in a local SQLite database
- Writes a text report with the method, the factors, their sources and every record

## How to run

You need the .NET 10 SDK, the MAUI workload (`dotnet workload install maui`) and Windows with Developer Mode on.

```bash
dotnet run -f net10.0-windows10.0.19041.0
```

To try the import, open the **Import** page, paste the full path of `SampleData/invoices.csv` and press **Import**.
The sample data is invented, and some lines are broken on purpose: 7 are imported and 6 are skipped.

## CSV format

```
invoice_no,date,activity,quantity
INV-101,2026-10-05,Electricity,12500
```

- Dates are `yyyy-MM-dd`, and the decimal separator is a dot
- Activities: `NaturalGas` (m3), `Diesel` (litre), `Petrol` (litre), `Electricity` (kWh)

## How emissions are calculated

`emission (kg CO2e) = quantity x emission factor`

| Activity | Scope | Factor | Source |
|---|---|---|---|
| Natural gas | 1 | 2.02633 kg CO2e / m3 | UK Government (DESNZ) 2026 |
| Diesel | 1 | 2.58354 kg CO2e / litre | UK Government (DESNZ) 2026 |
| Petrol | 1 | 2.07500 kg CO2e / litre | UK Government (DESNZ) 2026 |
| Electricity | 2 | 0.478 kg CO2e / kWh | Türkiye Energy Ministry 2022, distribution line |

Each record stores the factor and the source it was calculated with, so the result can be checked later.

## Structure

| Folder | What is in it |
|---|---|
| `Models` | Records, emission factors and the calculation |
| `Services` | SQLite storage, CSV import, report file |
| `ViewModels` | What each page shows and what the user can do there |
| `MainPage`, `ImportPage`, `ReportPage` | The three pages |
| `AppShell.xaml` | The tabs that connect the pages |

## Known issues

- Scope 3 emissions are not included
- The fuel factors are UK values, because the project uses one published set for all fuels
- CSV files separated by semicolons, which Turkish Excel often creates, are not accepted
- The layout is designed for a desktop window and was only tested on Windows
- The report supports an audit; it is not a certified verification
- Emission factors are in the code, so updating them needs a new build
