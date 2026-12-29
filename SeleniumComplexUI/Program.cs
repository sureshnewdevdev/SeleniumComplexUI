using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;

namespace SeleniumComplexUI;

// Coordinates the command-line lab and reports each stage independently.
internal static class Program
{
    // Returns 0 on success, 1 for failed stages, or 2 for usage or setup errors.
    private static int Main(string[] args)
    {
        // Show usage without requiring the lab page or a browser.
        if (args.Contains("--help") || args.Contains("-h"))
        {
      
            WriteTrace(args.ToString());
            Help();
            return 0;
        }

        if (!TryParse(args, out string mode, out int scenario, out bool headless))
        {
            Help();
            return 2;
        }

        // The project copies this file beside the executable during build.
        string pagePath = Path.Combine(AppContext.BaseDirectory, "Pages", "complex-ui-lab.html");
        if (!File.Exists(pagePath))
        {
            Console.Error.WriteLine($"Lab page not found: {pagePath}");
            return 2;
        }
        // Use a file URI so Chrome can open local paths containing spaces.
        string url = new Uri(pagePath).AbsoluteUri;

        // Keep the viewport consistent across visible and headless runs.
        var options = new ChromeOptions();
        options.AddArgument("--window-size=1440,1000");
        if (headless) options.AddArgument("--headless=new");

        // Optional offline fallback: point at a pre-installed compatible ChromeDriver.
        string? driverDirectory = Environment.GetEnvironmentVariable("CHROMEDRIVER_DIR");
        string? chromeBinary = Environment.GetEnvironmentVariable("CHROME_BINARY");
        if (!string.IsNullOrWhiteSpace(chromeBinary))
            options.BinaryLocation = chromeBinary;

        Console.WriteLine("FlowDesk | Selenium Complex UI Lab");
        Console.WriteLine($"Mode: {mode} | Scenario: {(scenario == 0 ? "all" : scenario.ToString())}");
        Console.WriteLine($"Page: {url}");
        try
        {
            // Reuse one browser session and dispose it even if a stage aborts the run.
            using IWebDriver driver = string.IsNullOrWhiteSpace(driverDirectory)
                ? new ChromeDriver(options)       // Selenium Manager resolves ChromeDriver
                : new ChromeDriver(driverDirectory, options);

            // Critical: the issue demonstrations must not be hidden by implicit waits.
            driver.Manage().Timeouts().ImplicitWait = TimeSpan.Zero;
            driver.Manage().Timeouts().PageLoad = TimeSpan.FromSeconds(30);

            // Each scenario number selects a matched pair of actions from Demo.
            Case[] cases =
            {
                new(1, "Dynamic generated IDs", Demo.DynamicIdIssue, Demo.DynamicIdSolution),
                new(2, "Delayed element loading", Demo.DelayedLoadIssue, Demo.DelayedLoadSolution),
                new(3, "Stale element reference", Demo.StaleIssue, Demo.StaleSolution),
                new(4, "Click interception", Demo.InterceptIssue, Demo.InterceptSolution),
                new(5, "Nested iFrames", Demo.FrameIssue, Demo.FrameSolution)
            };

            // Count stages separately so an issue can pass even when its solution fails.
            int passed = 0, failed = 0;
            foreach (Case item in cases.Where(c => scenario == 0 || c.Number == scenario))
            {
                Console.WriteLine($"\n--- {item.Number}. {item.Name} ---");
                if (mode is "issue" or "both")
                    RunStage(driver, url, item, "ISSUE", item.Issue, ref passed, ref failed);
                if (mode is "solution" or "both")
                    RunStage(driver, url, item, "SOLUTION", item.Solution, ref passed, ref failed);
            }

            Console.WriteLine($"\nSummary: {passed} passed, {failed} failed.");
            Console.WriteLine("An expected issue is a PASS only when the intended exception is reproduced.");
            return failed == 0 ? 0 : 1;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Cannot start or continue the browser session: {ex.GetType().Name}: {ex.Message}");
            Console.Error.WriteLine("Check Chrome, .NET 8, NuGet restore, and ChromeDriver compatibility.");
            return 2;
        }
    }

    // Send diagnostics to trace listeners separately from the console report.
    private static void WriteTrace(string msg)
    {
        System.Diagnostics.Trace.Write(msg);
    }

    // Run one demonstration and record its outcome without stopping later stages.
    private static void RunStage(IWebDriver driver, string url, Case item, string stage,
        Action<IWebDriver> run, ref int passed, ref int failed)
    {
        try
        {
            // Each stage starts from a fresh DOM. Never depend on a previous stage.
            driver.SwitchTo().DefaultContent();
            if (driver.Url == url) driver.Navigate().Refresh();
            else driver.Navigate().GoToUrl(url);

            Console.WriteLine($"[{stage}]");
            run(driver);
            Console.WriteLine($"[PASS] {stage}");
            passed++;
        }
        catch (Exception ex)
        {
            failed++;
            // Capture the failing page before cleanup. Screenshot errors must preserve the original failure.
            Console.Error.WriteLine($"[FAIL] {stage}: {ex.GetType().Name}: {ex.Message}");
            try
            {
                string directory = Path.GetFullPath("Evidence");
                Directory.CreateDirectory(directory);
                string name = $"scenario-{item.Number}-{stage.ToLowerInvariant()}-{DateTime.Now:yyyyMMdd-HHmmssfff}.png";
                string path = Path.Combine(directory, name);
                ((ITakesScreenshot)driver).GetScreenshot().SaveAsFile(path);
                Console.Error.WriteLine($"Screenshot: {path}");
            }
            catch (Exception screenshotError)
            {
                Console.Error.WriteLine($"Screenshot unavailable: {screenshotError.Message}");
            }
        }
        finally
        {
            // Even after an exception inside a frame, return to the top document.
            try { driver.SwitchTo().DefaultContent(); }
            catch (WebDriverException) { /* Next stage reports a lost session if necessary. */ }
        }
    }

    // Start with all scenarios in both modes and reject missing or unsupported option values.
    private static bool TryParse(string[] args, out string mode, out int scenario, out bool headless)
    {
        mode = "both";
        scenario = 0; // all
        headless = false;
        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--headless":
                    headless = true;
                    break;
                case "--mode":
                    if (++i >= args.Length) return false;
                    mode = args[i].ToLowerInvariant();
                    if (mode is not ("issue" or "solution" or "both")) return false;
                    break;
                case "--scenario":
                    if (++i >= args.Length) return false;
                    if (args[i].Equals("all", StringComparison.OrdinalIgnoreCase)) scenario = 0;
                    else if (!int.TryParse(args[i], out scenario) || scenario < 1 || scenario > 5) return false;
                    break;
                default:
                    Console.Error.WriteLine($"Unknown option: {args[i]}");
                    return false;
            }
        }
        return true;
    }

    // The double dash separates dotnet options from arguments passed to the lab.
    private static void Help() => Console.WriteLine(
        "Usage: dotnet run --project SeleniumComplexUI -- [--mode issue|solution|both] [--scenario all|1|2|3|4|5] [--headless]");

    // Keep the menu label and both callbacks together so they share one scenario number.
    private sealed record Case(int Number, string Name, Action<IWebDriver> Issue, Action<IWebDriver> Solution);
}
