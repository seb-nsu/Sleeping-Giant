using System.Text.Json.Serialization;

namespace SleepingGiant.Core.Run;

/// <summary>Alles, was der Spieler tun kann. Startwert und Befehle ergeben zusammen exakt denselben Lauf.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "was")]
[JsonDerivedType(typeof(PlaceMachine), "setzen")]
[JsonDerivedType(typeof(SetDrill), "schalten")]
[JsonDerivedType(typeof(TakeMachine), "aufnehmen")]
[JsonDerivedType(typeof(DigSpan), "hacken")]
[JsonDerivedType(typeof(SendCart), "wagen")]
[JsonDerivedType(typeof(UseTool), "werkzeug")]
[JsonDerivedType(typeof(ShooOwl), "eule")]
[JsonDerivedType(typeof(ShooMagpie), "elster")]
[JsonDerivedType(typeof(ShooMidge), "muecke")]
[JsonDerivedType(typeof(Retreat), "rueckzug")]
[JsonDerivedType(typeof(BlowHorn), "horn")]
public abstract record Command(long Tick);

public sealed record PlaceMachine(long Tick, string MachineKey, string ZoneKey) : Command(Tick);

public sealed record SetDrill(long Tick, int MachineId, bool On) : Command(Tick);

/// <summary>Maschine wieder aufnehmen. Sie kann danach in einer anderen Zone stehen.</summary>
public sealed record TakeMachine(long Tick, int MachineId) : Command(Tick);

/// <summary>Von Hand hacken. Gilt für einen Schritt; wer die Taste hält, schickt den Befehl jeden Schritt.</summary>
public sealed record Dig(long Tick, string ZoneKey) : Command(Tick);

/// <summary>Wagen einer Zone zuteilen und sofort losschicken, auch wenn dort noch keine volle Ladung liegt.</summary>
public sealed record SendCart(long Tick, int CartId, string ZoneKey) : Command(Tick);

/// <summary>Werkzeug benutzen. Eine Zone braucht nur die Feder.</summary>
public sealed record UseTool(long Tick, string ToolKey, string? ZoneKey = null) : Command(Tick);

/// <summary>Die Eule verscheuchen.</summary>
public sealed record ShooOwl(long Tick) : Command(Tick);

/// <summary>Die Elster verscheuchen, sie lässt dabei alles fallen.</summary>
public sealed record ShooMagpie(long Tick) : Command(Tick);

/// <summary>Die Mücke verscheuchen, bevor sie sticht.</summary>
public sealed record ShooMidge(long Tick) : Command(Tick);

/// <summary>Leiser Rückzug, nach dem Horn die Flucht aus der Herzkammer.</summary>
public sealed record Retreat(long Tick) : Command(Tick);

/// <summary>Den Riesen mit Absicht wecken.</summary>
public sealed record BlowHorn(long Tick) : Command(Tick);
