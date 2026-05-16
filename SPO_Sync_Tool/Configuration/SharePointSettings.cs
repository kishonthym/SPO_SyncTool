namespace SPO_Sync_Tool.Configuration;

public sealed class SharePointSettings
{
    public string TenantId { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string CertificateThumbprint { get; set; } = string.Empty;
}
