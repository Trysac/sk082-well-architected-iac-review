namespace Trysac.WellArchitectedIacReview;

/// <summary>Base error of the library; <see cref="Code"/> is a stable machine-readable identifier.</summary>
public class WaiacException : Exception
{
    /// <summary>Creates an error with the generic code.</summary>
    public WaiacException()
        : this("waiac_error", "waiac error")
    {
    }

    /// <summary>Creates an error with the generic code and a message.</summary>
    /// <param name="message">The message.</param>
    public WaiacException(string message)
        : this("waiac_error", message)
    {
    }

    /// <summary>Creates an error with the generic code, a message and a cause.</summary>
    /// <param name="message">The message.</param>
    /// <param name="innerException">The cause.</param>
    public WaiacException(string message, Exception innerException)
        : base(message, innerException)
    {
        Code = "waiac_error";
    }

    /// <summary>Creates an error with a stable code.</summary>
    /// <param name="code">The machine-readable code.</param>
    /// <param name="message">The message (never more than 200 characters of input).</param>
    public WaiacException(string code, string message)
        : base(message)
    {
        Code = code;
    }

    /// <summary>Creates an error with a stable code and a cause.</summary>
    /// <param name="code">The machine-readable code.</param>
    /// <param name="message">The message.</param>
    /// <param name="innerException">The cause.</param>
    public WaiacException(string code, string message, Exception innerException)
        : base(message, innerException)
    {
        Code = code;
    }

    /// <summary>Gets the stable machine-readable code (usage, not_found, invalid_pillar, file_too_large, too_many_files, too_many_resources, io_error, scan_timeout).</summary>
    public string Code { get; }
}

internal static class Strings
{
    public static string Clip(string value, int max = 60)
    {
        return value.Length <= max ? value : value[..max] + "...";
    }
}
