namespace WpfApp2.Data;

/// <summary>Records one-time data migration actions performed by the application.</summary>
public sealed class AppMetadata
{
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}
