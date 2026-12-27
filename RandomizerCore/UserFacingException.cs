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

/// <summary>The room pool could not fill the palaces that this seed rolled.</summary>
public class PalaceGenerationException(string heading, string body) : UserFacingException(heading, body);

/// <summary>The overworld settings that this seed rolled could not be built.</summary>
public class TerrainGenerationException() : UserFacingException("Overworld Generation Failed",
    "Could not build the overworld with these settings.\n\nTry another seed, or other overworld biomes or sizes.");

public class CustomPoolException(string body) : PalaceGenerationException("Custom Room Pool Issue", body);
