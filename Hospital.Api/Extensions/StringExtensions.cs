using System.Text.RegularExpressions;

namespace Hospital.Api.Extensions;

public static partial class StringExtensions
{
    [GeneratedRegex("([a-z0-9])([A-Z])", RegexOptions.Compiled)]
    private static partial Regex KebabCaseRule();

    public static string ToKebabCase(this string input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return input;
        }

        return KebabCaseRule().Replace(input, "$1-$2").ToLower().Trim('-');
    }
}
