namespace BlockerSystems.Gatekeeper.Enums;

[Flags]
public enum Method
{
    /// <summary>
    /// Route method set for unsupported methods, such as OPTIONS.
    /// </summary>
    None        = 0x0000,

    /// <summary>
    /// Route methods for GET.
    /// </summary>
    Get         = 0x0001,

    /// <summary>
    /// Route method for POST.
    /// </summary>
    Post        = 0x0002,

    /// <summary>
    /// Route method for PUT.
    /// </summary>
    Put         = 0x0004,

    /// <summary>
    /// Route method for DELETE.
    /// </summary>
    Delete      = 0x0008,

    /// <summary>
    /// Route method for PATCH.
    /// </summary>
    Patch       = 0x0010,

    /// <summary>
    /// Route method for HEAD.
    /// </summary>
    Head        = 0x0020,

    /// <summary>
    /// Route method that will match any of the supported methods.
    /// </summary>
    All = Get | Post | Put | Delete | Patch | Head
}
