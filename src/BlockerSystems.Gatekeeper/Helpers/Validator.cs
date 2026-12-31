using System.Globalization;
using System.Text.RegularExpressions;
using BlockerSystems.Gatekeeper.Enums;
using BlockerSystems.Gatekeeper.Models;

namespace BlockerSystems.Gatekeeper.Helpers;

public class Validator
{
    /// <summary>
    /// Route segment matching.
    /// </summary>
    /// <param name="pathSegment"></param>
    /// <param name="requestSegment"></param>
    /// <returns></returns>
    public static bool IsMatch(string pathSegment, string requestSegment)
    {
        return string.Equals(pathSegment, requestSegment, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Match route/segment by algorithm.
    /// </summary>
    /// <param name="path"></param>
    /// <param name="request"></param>
    /// <param name="template"></param>
    /// <returns></returns>
    public static bool IsMatch(string path, string request, Template template)
    {
        if (IsMatch(path, request))
            return true;

        return template.Algorithm == Algorithm.StartsWith
            && request.StartsWith(path, StringComparison.OrdinalIgnoreCase)
            && (path.Length == 0 || path.EndsWith('/') || request[path.Length] == '/');
    }

    /// <summary>
    /// Route segment validation method.
    /// </summary>
    /// <param name="segment"></param>
    /// <param name="type"></param>
    /// <returns></returns>
    /// <exception cref="Exception"></exception>
    public static bool Validate(string segment, string type)
    {
        return FindConstraint(type.ToLowerInvariant()) is { } constraint
            ? constraint(segment)
            : throw new ArgumentException($"Invalid segment type: {type}", nameof(type));
    }

    internal static bool IsSupportedConstraint(string type) => FindConstraint(type) is not null;

    private static Func<string, bool>? FindConstraint(string type) => type switch
    {
        "alpha" => IsAlpha,
        "alphanumeric" => IsAlphanumeric,
        "slug" => IsSlug,
        "any" => IsAny,
        "bool" => IsBool,
        "date" => IsDate,
        "datetime" => IsDateTime,
        "decimal" => IsDecimal,
        "double" => IsDouble,
        "float" => IsFloat,
        "guid" => IsGuid,
        "int" => IsInt,
        "long" => IsLong,
        _ => null
    };

    /// <summary>
    /// Checks whether the entire segment consists of ASCII letters.
    /// </summary>
    /// <param name="value"></param>
    /// <returns></returns>
    private static bool IsAlpha(string value)
    {
        return Regex.IsMatch(value, Pattern.Alpha);
    }

    private static bool IsAlphanumeric(string value) => Regex.IsMatch(value, Pattern.Alphanumeric);

    private static bool IsSlug(string value) => Regex.IsMatch(value, Pattern.Slug);

    private static bool IsAny(string value) => value.Length > 0 && !value.Contains('/');

    /// <summary>
    /// Check of the strings is boolean.
    /// </summary>
    /// <param name="value"></param>
    /// <returns></returns>
    private static bool IsBool(string value)
    {
        return bool.TryParse(value, out _);
    }

    private static bool IsDate(string value)
    {
        return DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
    }

    /// <summary>
    /// Checks whether the segment is a date or time in the invariant culture.
    /// </summary>
    private static bool IsDateTime(string value)
    {
        return DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
    }

    /// <summary>
    /// Check if the strings is a decimal.
    /// </summary>
    /// <param name="value"></param>
    /// <returns></returns>
    private static bool IsDecimal(string value)
    {
        return decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out _);
    }

    /// <summary>
    /// Check if the strings is a double.
    /// </summary>
    /// <param name="value"></param>
    /// <returns></returns>
    private static bool IsDouble(string value)
    {
        return double.TryParse(value, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out _);
    }

    /// <summary>
    /// Check if the string is a float.
    /// </summary>
    /// <param name="value"></param>
    /// <returns></returns>
    private static bool IsFloat(string value)
    {
        return float.TryParse(value, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out _);
    }

    /// <summary>
    /// Check if the strings is a Guid.
    /// </summary>
    /// <param name="value"></param>
    /// <returns></returns>
    private static bool IsGuid(string value)
    {
        return Guid.TryParse(value, out _);
    }

    /// <summary>
    /// Check if the string is an int.
    /// </summary>
    /// <param name="value"></param>
    /// <returns></returns>
    private static bool IsInt(string value)
    {
        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out _);
    }

    private static bool IsLong(string value)
    {
        return long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out _);
    }
}
