using System;
using System.Text.RegularExpressions;

namespace QuestPDF.Qpdf;

/// <summary>
/// Checks the syntax of a page selector where it is passed, instead of when the document is saved.
/// It accepts the same selectors as the qpdf range parser, including the empty one, except for an ':odd' or ':even' suffix without any pages before it.
/// Whether the selected pages exist is checked by qpdf when the document is saved.
/// </summary>
internal static class PageSelectorValidator
{
    // 'z' (the last page), or a page number starting at 1, optionally prefixed with 'r' to count from the end
    private const string Page = @"(?:z|r?0*[1-9][0-9]*)";

    // a page or a span of pages
    private const string Group = Page + "(?:-" + Page + ")?";

    // Groups after the first one may start with 'x' to exclude their pages from the preceding ones.
    // The ':odd' or ':even' suffix filters the pages before it, so it is not accepted alone:
    // qpdf would read it as a filter of no pages, and the result would be an empty selection.
    private static readonly Regex Pattern = new(
        $@"^(?:{Group}(?:,x?{Group})*(?::odd|:even)?)?\z",
        RegexOptions.CultureInvariant);

    // the rejected value is not part of the message: it may be something else passed by mistake, such as a password
    internal const string InvalidSelectorMessage =
        "The page selector is not valid. Please use page numbers (5), spans (1-5, or 5-1 for the reverse order), " +
        "'z' for the last page, 'r' to count from the end (r1 is the last page), exclusions from the preceding pages (1-10,x3-4), " +
        "and an optional ':odd' or ':even' suffix after the pages (1-z:even), separated by commas without spaces, e.g. \"1-3,7,r2-z\".";

    internal static bool IsValid(string? pageSelector)
    {
        return pageSelector == null || Pattern.IsMatch(pageSelector);
    }

    internal static void Validate(string? pageSelector, string parameterName)
    {
        if (!IsValid(pageSelector))
            throw new ArgumentException(InvalidSelectorMessage, parameterName);
    }
}
