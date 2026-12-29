using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Automation;

namespace ClaudeMascot
{
    // Finds a page in the open tabs of Chrome and its relatives, through the
    // interface that Windows has for screen readers.
    internal static class BrowserTab
    {
        private const string TabTitle = "Claude";
        private static readonly string[] Programs = { "chrome.exe", "msedge.exe", "brave.exe" };

        // Tells whether a program is a browser whose tabs can be read
        // Input: file name of the program
        // Output: boolean
        public static bool IsBrowser(string file)
        {
            return Programs.Contains(file, StringComparer.OrdinalIgnoreCase);
        }

        // Selects the tab that shows a page
        // Input: browser windows, link of the page
        // Output: window of the tab, zero when no tab has the page
        public static IntPtr Select(List<IntPtr> windows, string link)
        {
            IntPtr found = windows.Find(window => Try(window, root => HasPage(root, link)));

            // Only the tab in front tells its address, so the others come second.
            return found != IntPtr.Zero ? found : windows.Find(window => Try(window, root => SelectHidden(root, link)));
        }

        // Asks a window something. It can close at any time, and then the answer is no.
        // Input: window, question
        // Output: boolean
        private static bool Try(IntPtr window, Func<AutomationElement, bool> ask)
        {
            try
            {
                return ask(AutomationElement.FromHandle(window));
            }
            catch (Exception error)
            {
                // The interface passes on whatever error the other program has.
                Log.Write(error.ToString());
                return false;
            }
        }

        // Goes through the Claude tabs of a window that are not in front
        // Input: window, link of the page
        // Output: false when none has the page; the window then shows its old tab again
        private static bool SelectHidden(AutomationElement root, string link)
        {
            // shortcut: a tab whose title lacks "Claude", such as one that still loads, is not found, and the session
            // opens in a new tab; when claude.ai changes its titles, change TabTitle.
            List<SelectionItemPattern> tabs = root.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.TabItem))
                .Cast<AutomationElement>()
                .Where(tab => tab.Current.ClassName.EndsWith("Tab", StringComparison.Ordinal))
                .Where(tab => IsSelected(tab) || tab.Current.Name.Contains(TabTitle))
                .Select(PatternOf)
                .ToList();
            SelectionItemPattern front = tabs.Find(tab => tab.Current.IsSelected);

            if (front == null)
            {
                return false;
            }
            foreach (SelectionItemPattern tab in tabs.Where(tab => tab != front))
            {
                tab.Select();
                if (HasPage(root, link))
                {
                    return true;
                }
            }
            if (tabs.Count > 1)
            {
                front.Select();
            }
            return false;
        }

        // Tells whether the tab in front of a window shows a page
        // Input: window, link of the page
        // Output: boolean
        private static bool HasPage(AutomationElement root, string link)
        {
            AutomationElement address = root.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Edit));

            return address != null && SessionLink.IsSamePage(((ValuePattern)address.GetCurrentPattern(ValuePattern.Pattern)).Current.Value, link);
        }

        // Tells whether a tab is the one in front
        // Input: tab
        // Output: boolean
        private static bool IsSelected(AutomationElement tab)
        {
            return PatternOf(tab).Current.IsSelected;
        }

        // Gets the part of a tab that can select it
        // Input: tab
        // Output: selection pattern
        private static SelectionItemPattern PatternOf(AutomationElement tab)
        {
            return (SelectionItemPattern)tab.GetCurrentPattern(SelectionItemPattern.Pattern);
        }
    }
}
