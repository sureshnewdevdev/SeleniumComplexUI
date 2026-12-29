# FlowDesk — Selenium Complex UI Lab (C# / .NET 8)

## Start here
1. Extract the ZIP (do not run inside the archive).
2. Open `Training_Guide.html` in Chrome or Edge for the full explanation.
3. Open `SeleniumComplexUI/Pages/complex-ui-lab.html` to try the manual playground.
4. Install the **.NET 8 SDK** and Google Chrome if missing. Visual Studio 2022 (with .NET development support) or VS Code is optional.
5. Double-click `Run-All.cmd` or open CMD at this folder and run:

```cmd
dotnet --list-sdks
dotnet restore SeleniumComplexUI.sln
dotnet build SeleniumComplexUI.sln
dotnet run --project SeleniumComplexUI -- --mode both --scenario all
```

Selenium Manager automatically resolves ChromeDriver under ordinary network conditions. First NuGet restore and driver acquisition may need internet access. The HTML itself is entirely offline. No ChromeDriver executable or SDK is bundled.

If Selenium Manager cannot download the driver, install a driver compatible with your Chrome version, extract it, and set the **directory** containing chromedriver.exe:

```cmd
set "CHROMEDRIVER_DIR=C:\Selenium\chromedriver-win64"
dir "%CHROMEDRIVER_DIR%\chromedriver.exe"
dotnet run --project SeleniumComplexUI -- --mode both
```

For a non-default browser executable (optional):
```cmd
set "CHROME_BINARY=C:\Program Files\Google\Chrome\Application\chrome.exe"
```

Paths are examples: substitute your actual installed paths. To return to Selenium Manager, use `set CHROMEDRIVER_DIR=`.

## Run options
```cmd
dotnet run --project SeleniumComplexUI -- --mode issue
dotnet run --project SeleniumComplexUI -- --mode solution
dotnet run --project SeleniumComplexUI -- --scenario 3 --mode both
dotnet run --project SeleniumComplexUI -- --mode both --headless
```
- Scenario numbers 1–5; default all. Mode issue/solution/both; default both.
- Every issue intentionally reproduces one specific expected exception. It is a PASS only if that exception is caught.
- Every solution verifies the business outcome. Unexpected exceptions produce FAIL and a screenshot in Evidence/ when possible.
- A fresh DOM is loaded before each demonstration. The browser closes at the end.
- Exit codes: 0 = all selected demonstrations passed; 1 = one or more demonstrations failed; 2 = setup or argument error.

## Scenario map
1. Dynamic generated IDs: NoSuchElementException → stable data-testid.
2. Delayed load: NoSuchElementException → explicit wait.
3. Stale element: StaleElementReferenceException → re-locate after refresh.
4. Overlay intercept: ElementClickInterceptedException → wait for blocker invisibility.
5. Nested iFrames: NoSuchElementException → switch outer, then inner, then default context.

## Project files
- SeleniumComplexUI.sln — Visual Studio solution.
- SeleniumComplexUI/Program.cs — CLI runner, reporting, screenshots and browser lifecycle.
- SeleniumComplexUI/Demo.cs — ten demonstrations and shared wait/assertion helpers.
- SeleniumComplexUI/SeleniumComplexUI.csproj — net8.0 and pinned Selenium 4.27.0 NuGet packages.
- SeleniumComplexUI/Pages/complex-ui-lab.html — practice application (automatically copied beside the executable).
- Training_Guide.html — teaching notes, exact code excerpts and expected outputs.
- Run-All.cmd — Windows launch shortcut.

## Verification note
The source and local web page were checked in the authoring workspace without a .NET SDK or functional Chromium binary. A complete Selenium build/browser execution must therefore be confirmed using the commands above on your machine. The ten-pass summary in the guide is the expected result, not a recorded Selenium run.
