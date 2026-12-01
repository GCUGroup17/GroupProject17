# ClimateGSR

ClimateGSR is a web-based climate awareness and quiz application built with ASP.NET MVC. It combines an interactive world map with country-level emissions and climate data, allowing users to explore statistics and test their knowledge through a short game.

## Overview

The project is designed to help users learn about climate impact across countries by:

- viewing country climate and demographic data on an interactive map
- comparing emissions and population statistics for different countries
- playing a quiz that asks users to identify countries from emissions prompts
- tracking score progress and leaderboard results for registered players

## Features

- Interactive Leaflet map of countries
- Country selection panel with climate and demographic metrics
- Quiz-style game flow with hints, scoring, and final results
- Leaderboard for high scores and lifetime points
- ASP.NET Identity-based user accounts and saved progress
- Entity Framework-backed data model for countries, continents, questions, and game history

## Tech Stack

- ASP.NET MVC 5
- .NET Framework 4.7.2
- C#
- Entity Framework 6
- Microsoft SQL Server LocalDB
- Bootstrap and Leaflet.js

## Project Structure

- `Controllers/` – MVC controllers for the home page, game flow, accounts, and leaderboard
- `Models/` – domain models, database context, scoring logic, and question generation
- `Views/` – Razor front-end pages for the web UI
- `Content/` and `Scripts/` – styling and client-side scripts
- `App_Start/` – application startup and routing configuration

## Platform Requirements

> **Important:** ClimateGSR is an **ASP.NET MVC 5** application targeting the **.NET Framework 4.7.2**. It **only runs on Windows**. It will not run on macOS or Linux, because the .NET Framework, IIS Express and SQL Server LocalDB are Windows-only.

## Prerequisites

Before running the application, make sure the following are installed on your **Windows** machine:

- **Visual Studio 2019 or later** with the **ASP.NET and web development** workload (this includes ASP.NET MVC 5 and IIS Express)
- **.NET Framework 4.7.2 Developer Pack**
- **SQL Server Express LocalDB** (included with the Visual Studio *Data storage and processing* workload, or available as a standalone installer)
- **Roslyn compiler** (the `Microsoft.CodeDom.Providers.DotNetCompilerPlatform` NuGet package). The app needs this to compile its Razor views and code at runtime. Without it, you will get an error like `Could not find a part of the path '...\bin\roslyn\csc.exe'`.

## How to Run ClimateGSR (Step by Step)

### Step 1: Clone the repository

```bash
git clone https://github.com/GCUGroup17/GroupProject17.git
cd GroupProject17
```

### Step 2: Open the solution in Visual Studio

Double-click `ClimateGSR.sln`, or open Visual Studio and go to **File > Open > Project/Solution** and select `ClimateGSR.sln`.

### Step 3: Restore NuGet packages

In **Solution Explorer**, right-click the solution and select **Restore NuGet Packages**.

### Step 4: Install Roslyn

The app will not run without Roslyn. Open **Tools > NuGet Package Manager > Package Manager Console** and run:

```powershell
Install-Package Microsoft.CodeDom.Providers.DotNetCompilerPlatform -Version 4.1.0
```

If the package is already listed but you still get the `bin\roslyn\csc.exe` error, reinstall it:

```powershell
Update-Package Microsoft.CodeDom.Providers.DotNetCompilerPlatform -Reinstall
```

### Step 5: Check that LocalDB is available

Open a Command Prompt and run:

```cmd
sqllocaldb info
```

`MSSQLLocalDB` should appear in the list. If it does not, create and start it:

```cmd
sqllocaldb create MSSQLLocalDB
sqllocaldb start MSSQLLocalDB
```

The connection string in `Web.config` (`DefaultConnection`) points to `(LocalDb)\MSSQLLocalDB`.

### Step 6: Build the solution

Select **Build > Rebuild Solution** (or press **Ctrl+Shift+B**). Make sure the build finishes with no errors. After this step, a `bin\roslyn` folder should exist in the project directory.

### Step 7: Run the app

Make sure **ClimateGSR** is set as the startup project (right-click it in Solution Explorer and choose **Set as Startup Project**). Then press **F5**, or click the **IIS Express** run button.

Visual Studio will start IIS Express and open the app in your default browser. On first launch, Entity Framework creates the database in LocalDB, so the first load may take a few seconds.

### Step 8: Use the app

Once the app is running in your browser, you can:

- explore the map and select countries
- play the climate guessing game
- register or sign in to save progress and view the leaderboard

## Troubleshooting

| Problem | Fix |
| --- | --- |
| `Could not find a part of the path '...\bin\roslyn\csc.exe'` | Roslyn is missing. Repeat **Step 4**, then rebuild. |
| Build error about missing `DotNetCompilerPlatform.targets` | NuGet packages were not restored. Repeat **Step 3**. |
| Database / LocalDB connection error | Make sure LocalDB is installed and running (**Step 5**). |
| App will not open on macOS/Linux | Not supported. The app only runs on Windows with ASP.NET MVC 5 / .NET Framework. |

## Notes

This repository contains a classroom/group project structure and is intended as a demo of a climate education application using ASP.NET MVC and web mapping tools.
