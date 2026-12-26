using System;

namespace Z2Randomizer.RandomizerCore;

public class UserFacingException : Exception
{
    public readonly string Heading;

    public UserFacingException() : base()
    {
        Heading = "";
    }

    public UserFacingException(string heading, string body) : base(body)
    {
        this.Heading = heading;
    }
}

/// <summary>The custom room pool could not fill the palaces that this seed rolled.</summary>
public class CustomPoolException(string body) : UserFacingException("Custom Room Pool Issue", body);
