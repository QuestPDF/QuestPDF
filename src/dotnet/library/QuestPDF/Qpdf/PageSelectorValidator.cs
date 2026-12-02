using System;
using System.Text.RegularExpressions;

namespace QuestPDF.Qpdf;

/// <summary>
/// Checks the syntax of a page selector where it is passed, instead of when the document is saved.
/// It accepts the same selectors as the qpdf range parser, including the empty one.
/// Whether the selected pages exist is checked by qpdf when the document is saved.
/// </summary>
internal static class PageSelectorValidator
{
    // 'z' (the last page), or a page number starting at 1, optionally prefixed with 'r' to count from the end
    private const string Page = @"(?:z|r?0*[1-9][0-9]*)";

    // a page or a span of pages
    private const string Group = Page + "(?:-" + Page + ")?";

    // groups after the first one may start with 'x' to exclude their pages from the preceding ones
    private static readonly Regex Pattern = new(
        $@"^(?:{Group}(?:,x?{Group})*)?(?::odd|:even)?\z",
        RegexOptions.CultureInvariant);

    internal static void Validate(string? pageSelector, string parameterName)
    {
        if (pageSelector == null || Pattern.IsMatch(pageSelector))
            return;

        // the value is not included: it may be a password passed in place of the page selector
        throw new ArgumentException(
            "The page selector is not valid. Please use page numbers (5), spans (1-5, or 5-1 for the reverse order), " +
            "'z' for the last page, 'r' to count from the end (r1 is the last page), exclusions from the preceding pages (1-10,x3-4), " +
            "and an optional ':odd' or ':even' suffix, separated by commas without spaces, e.g. \"1-3,7,r2-z\".",
            parameterName);
    }
}
