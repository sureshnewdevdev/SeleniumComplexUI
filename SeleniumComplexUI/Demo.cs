using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;

namespace SeleniumComplexUI;

/// <summary>Five intentionally failing approaches paired with synchronized solutions.</summary>
internal static class Demo
{
    // One bounded wait policy. Poll the DOM, not the clock.
    private static WebDriverWait NewWait(IWebDriver driver)
    {
        var wait = new WebDriverWait(driver, TimeSpan.FromSeconds(15))
        {
            PollingInterval = TimeSpan.FromMilliseconds(200)
        };
        // A render can briefly remove a node or invalidate a reference between polls.
        wait.IgnoreExceptionTypes(typeof(NoSuchElementException), typeof(StaleElementReferenceException));
        return wait;
    }

    // Locate the node again on each poll. Visibility and enabled state do not rule out an overlay.
    private static IWebElement Ready(IWebDriver driver, By locator) =>
        NewWait(driver).Until(d =>
        {
            var element = d.FindElement(locator);
            return element.Displayed && element.Enabled ? element : null;
        })!;

    // Catch ONLY the intended exception: unexpected errors must fail the run.
    private static void Expect<T>(Action action) where T : WebDriverException
    {
        try
        {
            action();
        }
        catch (WebDriverException ex) when (ex is T)
        {
            Console.WriteLine($"Expected exception reproduced: {ex.GetType().Name}");
            return;
        }
        // An issue demonstration also fails if the supposedly broken action succeeds.
        throw new InvalidOperationException($"Expected {typeof(T).Name}, but the operation completed.");
    }

    // Wait for the visible result of the action, allowing the page to update asynchronously.
    private static void AssertText(IWebDriver driver, By locator, string expected)
    {
        NewWait(driver).Until(d => d.FindElement(locator).Text.Trim() == expected);
        Console.WriteLine($"Verified: {expected}");
    }

    // 1. Dynamic ID: the previous ID becomes invalid after a re-render.
    public static void DynamicIdIssue(IWebDriver driver)
    {
        string oldId = driver.FindElement(By.Id("current-id")).Text;
        driver.FindElement(By.Id("regenerate-id")).Click();
        string newId = driver.FindElement(By.Id("current-id")).Text;
        Console.WriteLine($"Old ID: {oldId}; new ID: {newId}");
        // Verify that the page actually regenerated the ID before testing the obsolete locator.
        if (oldId == newId) throw new InvalidOperationException("The ID did not change.");
        Expect<NoSuchElementException>(() => driver.FindElement(By.Id(oldId)).Click());
    }

    // Find the same logical action after regeneration using its stable test attribute.
    public static void DynamicIdSolution(IWebDriver driver)
    {
        driver.FindElement(By.Id("regenerate-id")).Click();
        // Stable locator: owned by the application and unchanged across renders.
        By confirm = By.CssSelector("[data-testid='confirm-request']");
        Ready(driver, confirm).Click();
        AssertText(driver, By.Id("dynamic-status"), "Request REQ-1042 confirmed.");
    }

    // 2. Delayed load: the requested button is inserted after a simulated API response.
    public static void DelayedLoadIssue(IWebDriver driver)
    {
        // Hold the response so a fast render cannot accidentally make this lookup succeed.
        driver.FindElement(By.Id("hold-search")).Click();
        Expect<NoSuchElementException>(() => driver.FindElement(By.Id("view-order")).Click());
    }

    // Let the response complete and synchronize the click with the new button.
    public static void DelayedLoadSolution(IWebDriver driver)
    {
        driver.FindElement(By.Id("start-search")).Click();
        // Actual condition: target exists, is displayed and enabled.
        Ready(driver, By.Id("view-order")).Click();
        AssertText(driver, By.Id("delayed-status"), "Order ORD-2058 loaded successfully.");
    }

    // 3. Stale reference: the old element is detached, even though the ID is unchanged.
    public static void StaleIssue(IWebDriver driver)
    {
        IWebElement cached = driver.FindElement(By.Id("select-stock"));
        driver.FindElement(By.Id("refresh-stock")).Click();
        // Wait for the replacement to finish so the cached reference is guaranteed to be stale.
        AssertText(driver, By.Id("render-version"), "2");
        Expect<StaleElementReferenceException>(() => cached.Click());
    }

    // Cache the lookup rule instead of the DOM node that the refresh will replace.
    public static void StaleSolution(IWebDriver driver)
    {
        By stockLocator = By.Id("select-stock");
        driver.FindElement(By.Id("refresh-stock")).Click();
        // Confirm re-render before obtaining a fresh IWebElement reference.
        AssertText(driver, By.Id("render-version"), "2");
        Ready(driver, stockLocator).Click();
        AssertText(driver, By.Id("stock-status"), "SKU-302 selected.");
    }

    // 4. Click interception: a visible overlay receives the click instead.
    public static void InterceptIssue(IWebDriver driver)
    {
        driver.FindElement(By.Id("hold-overlay")).Click();
        Ready(driver, By.Id("processing-overlay"));
        // The button can still report itself as enabled while the overlay covers it.
        var approve = driver.FindElement(By.Id("approve-doc"));
        Console.WriteLine($"Target displayed={approve.Displayed}, enabled={approve.Enabled}; overlay is visible.");
        // Hold mode is deliberate: the blocker cannot disappear during the failed click.
        Expect<ElementClickInterceptedException>(() => approve.Click());
    }

    // Wait for the blocker to clear before attempting a normal WebDriver click.
    public static void InterceptSolution(IWebDriver driver)
    {
        driver.FindElement(By.Id("timed-overlay")).Click();
        By blocker = By.Id("processing-overlay");
        // FindElements returns an empty collection if the overlay is removed.
        // The condition also handles an existing, hidden overlay.
        NewWait(driver).Until(d => d.FindElements(blocker).All(e => !e.Displayed));
        Ready(driver, By.Id("approve-doc")).Click();
        AssertText(driver, By.Id("approval-status"), "Document DOC-408 approved.");
    }

    // 5. Frame context: FindElement searches only the current document.
    public static void FrameIssue(IWebDriver driver)
    {
        driver.SwitchTo().DefaultContent();
        // Confirm the frame exists while keeping the search in the parent document.
        Ready(driver, By.Id("outer-frame"));
        Expect<NoSuchElementException>(() => driver.FindElement(By.Id("authorize")).Click());
    }

    // Enter each frame in order because the inner frame belongs to the outer document.
    public static void FrameSolution(IWebDriver driver)
    {
        driver.SwitchTo().DefaultContent();
        try
        {
            SwitchToFrame(driver, By.Id("outer-frame"));
            SwitchToFrame(driver, By.Id("inner-frame"));
            Ready(driver, By.Id("authorize")).Click();
            AssertText(driver, By.Id("frame-status"), "Authorization completed.");
        }
        finally
        {
            // Restore context even if authorization or validation fails.
            driver.SwitchTo().DefaultContent();
        }
        // Prove the driver has returned to the main document.
        if (!Ready(driver, By.Id("regenerate-id")).Displayed)
            throw new InvalidOperationException("Top-level document not restored.");
        Console.WriteLine("Verified: default content restored.");
    }

    // Retry the switch itself because a frame element can appear before its context is available.
    private static void SwitchToFrame(IWebDriver driver, By locator)
    {
        NewWait(driver).Until(d =>
        {
            try
            {
                d.SwitchTo().Frame(d.FindElement(locator));
                return true;
            }
            catch (NoSuchFrameException)
            {
                return false;
            }
        });
    }
}
