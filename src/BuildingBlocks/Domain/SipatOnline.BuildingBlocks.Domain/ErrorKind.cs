namespace SipatOnline.BuildingBlocks.Domain;

/// <summary>What kind of refusal an error is. The HTTP answer follows from it, in one place.</summary>
public enum ErrorKind
{
    /// <summary>What was sent is not acceptable as it is.</summary>
    Validation,

    /// <summary>Whoever asks may not do it.</summary>
    Forbidden,

    /// <summary>What was asked for does not exist, or is not theirs to see.</summary>
    NotFound,

    /// <summary>It clashes with what is already there.</summary>
    Conflict,

    /// <summary>It existed and is gone for good.</summary>
    Gone,

    /// <summary>What was sent is bigger than allowed.</summary>
    TooLarge,

    /// <summary>It is well formed, but the rule does not let it through now.</summary>
    Unprocessable,

    /// <summary>Too many tries in a short time.</summary>
    TooManyRequests,

    /// <summary>Something it depends on does not answer now.</summary>
    Unavailable,

    /// <summary>Whoever asks is not recognized: not signed in, or the login and password do not match.</summary>
    Unauthorized,
}
