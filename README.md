<div align="center">

# TollFeeCalculator

**An interactive toll fee calculator for Gothenburg — built with .NET 10, Blazor and Onion Architecture.**

One day. One vehicle. Every charge explained.

[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?style=flat-square&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![Blazor](https://img.shields.io/badge/Blazor-Interactive%20Server-512BD4?style=flat-square&logo=blazor&logoColor=white)](#tech-stack)
[![Architecture](https://img.shields.io/badge/Architecture-Onion-14645e?style=flat-square)](#architecture)
[![Tests](https://img.shields.io/badge/Tests-142%20xUnit-25A162?style=flat-square)](#testing)
[![Source](https://img.shields.io/badge/Source-private-lightgrey?style=flat-square)](#about-this-repository)
[![CI](https://github.com/Perss00n/TollFeeCalculator/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/Perss00n/TollFeeCalculator/actions/workflows/ci.yml)

</div>

---

## What is TollFeeCalculator?

A web application that turns a list of vehicle passages into a transparent daily toll calculation. Choose a vehicle category and date, enter the passage times, and see how time-based rates, exemptions, 60-minute charge windows and the daily cap affect the result.

The focus is a small, testable calculation engine with a clear separation between business rules, input validation and presentation. The interface is in Swedish.

### Core features

- **Dynamic passage entry** — add, edit and remove times for one vehicle and day.
- **Vehicle categories** — cars plus six categories with fee exemptions.
- **Swedish calendar rules** — weekends, July, public holidays and the day before a public holiday.
- **60-minute grouping** — anchored charge windows, each charged at its highest passage fee.
- **Daily cap** — a maximum of 60 SEK, with the amount before the cap and the reduction shown separately.
- **An explanation for every passage** — its base fee, charge window or reason for exemption.
- **Clear validation** — incomplete fields are identified together; changing input clears the previous result.
- **Responsive UI** — labelled inputs, keyboard focus and scrollable breakdown tables.

---

## Screenshots

### Desktop — from passage times to a complete breakdown

Five charge windows total 65 SEK before the cap. The result shows 60 SEK payable, a 5 SEK reduction, and the amount charged for each window.

![Desktop view showing passage entry, the daily total and the charge breakdown](docs/images/m6-desktop.jpg)

<details>
<summary><strong>Mobile view</strong> — responsive form and daily summary</summary>

<p align="center">
  <img src="docs/images/m7-production-mobile.jpg" alt="Mobile view showing a 60 SEK total, five passages and a 5 SEK cap reduction" width="350" />
</p>

</details>

---

## How the calculation works

For a car on an ordinary chargeable weekday:

| Passage | Base fee | Charge window |
|---|---:|---:|
| 06:00 | 8 SEK | 1 |
| 06:50 | 13 SEK | 1 |
| 07:40 | 18 SEK | 2 |

The first window starts at 06:00 and includes exactly 60 minutes. It is charged once at its highest fee: **13 SEK**. The 07:40 passage starts a second window charged at **18 SEK**, giving a daily total of **31 SEK**.

A later passage does not move an existing window's start. Zero-fee passages are explained separately and do not start or join charge windows. These grouping choices are documented project assumptions.

---

## Tech stack

| Area | Technologies |
|---|---|
| **Platform** | .NET 10, C#, nullable reference types |
| **UI** | Blazor Web App with Interactive Server, Razor components, CSS |
| **Architecture** | Onion / Clean Architecture with three production projects |
| **Date and time** | DateOnly and TimeOnly for Swedish local calendar dates and times |
| **Testing** | xUnit.net v3 with native Microsoft.Testing.Platform |
| **Quality checks** | SDK analyzers, warnings as errors, editorconfig and dotnet format |
| **CI** | GitHub Actions on Ubuntu: restore, Release-build, tests and formatting |
| **Persistence** | No database; each calculation uses the complete submitted input |

---

## Architecture

Dependencies point inward. The calculation engine has no dependency on Blazor, a database or the other solution projects.

```mermaid
flowchart LR
    Web["Web · Blazor UI"] --> Application["Application · Validation and use case"]
    Application --> Domain["Domain · Calculation rules"]
    Web --> Domain
```

| Project | Responsibility |
|---|---|
| **TollFee.Domain** | Time tariff, holiday calendar, vehicle exemptions, charge windows, daily cap and immutable results |
| **TollFee.Application** | Validate the complete request and return field errors or the domain result |
| **TollFee.Web** | Form state, parsing, Swedish presentation and dependency injection |

Web also references Domain for typed values, results and service registration. Components call the Application use case; all fee calculations remain in Domain.

### Design decisions

**Separate rules by responsibility**

`TollTariff` owns time-based rates. `SwedishTollCalendar` owns date exemptions. `TollCalculator` combines these with vehicle exemptions, grouping and the cap. Each part can be tested directly.

**Keep the result explainable**

A calculation returns a daily result, passage assessments and charge windows. Base fees, window maximums and amounts charged after the cap are separate values, so the UI can explain the total without recalculating it.

**Protect calculation snapshots**

Results have get-only properties and their own read-only collection copies. Sorting does not change the caller's input. Later input changes and later calculations cannot mutate an earlier result.

**Give Application a concrete job**

Missing dates, unknown vehicle values and incomplete time rows are collected before calculation. A valid empty list gives a zero result; an incomplete row gives a field error. The domain result is returned directly, without a parallel DTO graph.

**Use abstractions where they have a purpose**

The rule classes are concrete and tested together. There is no database, repository, mediator or interface hierarchy to support a calculation that performs no external I/O. User-specific form state stays in the component; the shared calculation services retain no request data.

---

## Testing

**142 automated xUnit test cases** cover the calculation and its input contract:

| Test project | Cases | Focus |
|---|---:|---|
| **Domain.Tests** | 121 | Tariff boundaries, calendar dates, exemptions, grouping, daily cap, snapshots and independent calls |
| **Application.Tests** | 21 | Complete validation, original row indexes, request snapshots and response invariants |

Tests use explicit expected fees and independently sourced calendar fixtures. Boundary cases include exactly 60 minutes and one tick beyond it. Assertions check the charge windows and uncapped amount as well as the total, so the daily cap cannot hide a grouping error.

The suite uses real rule classes with Arrange–Act–Assert and grouped data-driven cases. No database or external service is required. GitHub Actions runs both test projects with a minimum test count and rejects failing tests; this was also verified with an intentional failure on a separate temporary branch.

The UI has been checked through real Chrome interaction, including keyboard navigation and widths from 320 to 1440 px. There is no automated browser test suite; physical devices and screen readers have not been tested.

---

## Run locally

Requires the **.NET 10 SDK**. The SDK version and allowed patch updates are defined in [global.json](global.json).

From the repository root:

```bash
dotnet restore TollFeeCalculator.slnx
dotnet build TollFeeCalculator.slnx --configuration Release --no-restore
dotnet run --project src/TollFee.Web --configuration Release --no-build --launch-profile http
```

Open [http://127.0.0.1:5128](http://127.0.0.1:5128). No database, API credentials or external services are needed. The local profile uses Development and HTTP on loopback. Stop the application with Ctrl+C.

After building, run all tests and the formatting check:

```bash
dotnet test --solution TollFeeCalculator.slnx --configuration Release --no-build
dotnet format TollFeeCalculator.slnx --verify-no-changes --no-restore --severity info
```

---

## Scope and trade-offs

- **A fixed demonstration tariff.** Rates and rule parameters are defined in code. The app demonstrates a documented rule set, not current official tax guidance. Versioned, administrable tariffs would require additional requirements and validation.
- **One vehicle and one day per calculation.** All relevant passages must be supplied together. There is no vehicle register, saved history or merging of separate submissions.
- **Local dates and times.** UI input has minute precision; the domain preserves TimeOnly precision. The calendar applies recurring modern Gregorian rules across years 1–9999, rather than historical legislation.
- **A server connection is required.** Blazor Interactive Server keeps form state in the circuit. Reloading or losing the circuit can reset that state.

Vehicle categories, anchored windows, the inclusive 60-minute boundary, zero-fee handling and the holiday definition are explicit [working assumptions](docs/WORKING_ASSUMPTIONS.md). They are project decisions, rather than independently confirmed interpretations of the original requirements.

---

## About this repository

This private repository contains the application source, tests and documentation. A code walkthrough or technical discussion can be arranged through the links below. The project has been run locally and verified in GitHub CI; there is no hosted live demo.

<details>
<summary><strong>Technical notes and development background</strong></summary>

- [Architecture, design decisions and original-to-current traceability](docs/IMPLEMENTATION_PLAN.md)
- [Working assumptions](docs/WORKING_ASSUMPTIONS.md)
- [Calculation and result-model verification](docs/M4_VERIFICATION.md)
- [Final review and published-output verification](docs/M7_FINAL_REVIEW.md)
- [GitHub CI verification](docs/GITHUB_PUBLICATION.md)
- [Preserved original material and integrity checks](docs/ORIGINAL_INTEGRITY.md)

The application grew from a refactoring and testing exercise. Earlier verification reports describe the state at their respective milestones; the original source is preserved separately for comparison.

Codex was used for planning, implementation, tests, documentation and verification. The work was reviewed in stages. This assistance is part of the development history and is documented openly.

</details>

---

## Contact

For a code walkthrough, technical discussion or collaboration:

- **Website:** [marcuslehm.se](https://marcuslehm.se)
- **GitHub:** [@Perss00n](https://github.com/Perss00n)

<div align="center">

— *Marcus Lehm · 2026* —

</div>
