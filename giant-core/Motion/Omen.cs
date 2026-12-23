namespace GiantCore.Motion;

public enum OmenKind
{
    /// <summary>Seufzer vor einem Traumstoß.</summary>
    Dream,

    /// <summary>Muskel spannt sich vor einem Zucken.</summary>
    Twitch,

    /// <summary>Finger krümmen sich, bevor sich die Hand schließt.</summary>
    HandClose,
}

/// <summary>Vorzeichen: Das Ereignis tritt bei <see cref="DueTick"/> ein. <see cref="ZoneKey"/> fehlt nur bei Träumen.</summary>
public sealed record Omen(OmenKind Kind, long DueTick, string? ZoneKey);
