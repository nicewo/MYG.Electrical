namespace MYG.Electrical.Symbols;

/// <summary>Yerleşik IEC sembol kimlikleri. Proje dosyalarında saklanır; değiştirilmemelidir.</summary>
public static class SymbolIds
{
    public const string Contactor = "iec.contactor.3p";
    public const string Relay = "iec.relay";
    public const string RelayCo = "iec.relay.co";

    /// <summary>
    /// Bobin ve kontağı tek sembolde birleşik eski röleler: kütüphanede gösterilmez (EPLAN gibi bobin ve kontaklar
    /// ayrı yerleştirilir), eski projelerde çalışmaya devam eder.
    /// </summary>
    public static readonly IReadOnlySet<string> Legacy = new HashSet<string>(StringComparer.Ordinal)
    {
        Relay, RelayCo,
        // Eski küçük PLC kutuları: yerini EPLAN düzenindeki "PLC (EPLAN düzeni)" sembolleri aldı (plc.*)
        "iec.plc.cpu", "iec.plc.di8", "iec.plc.do8", "iec.plc.ai4", "iec.plc.ao2",
    };

    /// <summary>Kütüphane listesinde gösterilmeyen eski cihazlar (eski projelerde çalışmaya devam eder).</summary>
    public static readonly IReadOnlySet<string> LegacyDevices = new HashSet<string>(StringComparer.Ordinal)
    {
        "dev.plc.cpu", "dev.plc.di8", "dev.plc.do8", "dev.plc.ai4",
    };
    public const string Fuse = "iec.fuse";
    public const string CircuitBreaker = "iec.mcb";
    public const string Motor = "iec.motor.3ph";
    public const string PushButton = "iec.pushbutton.no";
    public const string EmergencyStop = "iec.estop";
    public const string LimitSwitch = "iec.limitswitch";
    public const string Sensor = "iec.sensor.pnp";
    public const string Terminal = "iec.terminal";
    public const string Lamp = "iec.lamp";
    public const string Coil = "iec.coil";
    public const string NormallyOpen = "iec.contact.no";
    public const string NormallyClosed = "iec.contact.nc";
}
