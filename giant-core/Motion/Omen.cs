namespace GiantCore.Motion;

public enum OmenKind
{
    /// <summary>Seufzer vor einem Traumstoß.</summary>
    Dream,

    /// <summary>Muskel spannt sich vor einem Zucken.</summary>
    Twitch,
}

/// <summary>Vorzeichen: Das Ereignis tritt bei <see cref="DueTick"/> ein. <see cref="ZoneKey"/> ist nur bei Zucken gesetzt.</summary>
public sealed record Omen(OmenKind Kind, long DueTick, string? ZoneKey);
