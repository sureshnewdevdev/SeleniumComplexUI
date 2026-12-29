# Validation notes

## Checks completed during authoring

- Practice page and guide: HTML IDs, relative links, and in-page navigation anchors checked.
- JavaScript: both page scripts passed Node.js syntax checks.
- Practice page JavaScript: exercised with a simulated minimal DOM and controlled timer callbacks.
  - Dynamic ID changes while data-testid remains stable; request status updates.
  - Held response leaves target absent; normal delayed response inserts target; order status updates.
  - Inventory refresh detaches original node in the simulation and creates a replacement with the same ID.
  - Overlay state toggles; simulated approval is prevented while processing and succeeds after completion.
  - Nested iframe srcdoc markup parsed successfully, including inner authorization button and status.
- .NET project file parsed as XML; target framework, HTML copy path, solution project path and five issue/solution method pairs checked.
- Training guide includes the C# source excerpts, manual steps, expected exceptions and outcomes.

## Checks still required on a Windows machine

The authoring workspace has no .NET SDK or executable Chromium browser. Therefore a real .NET restore/build, Selenium Manager driver acquisition, ChromeDriver exception reproduction, frame switching, overlay click hit-testing, and end-to-end browser execution could not be performed here. The simulated JavaScript checks do not establish actual Selenium behavior.

Run from the extracted solution folder:

```cmd
dotnet restore SeleniumComplexUI.sln
dotnet build SeleniumComplexUI.sln
dotnet run --project SeleniumComplexUI -- --mode both --scenario all
```

Expected after a successful end-to-end run: Summary: 10 passed, 0 failed.

If any stage fails, the runner prints its actual exception and attempts to save a screenshot under Evidence/. See Training_Guide.html for troubleshooting.
