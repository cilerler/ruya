namespace Ruya.Services.CloudStorage.Azure;

public class Setting
{
    public const string ProviderName = nameof(Ruya.Services.CloudStorage.Azure);
	public const string ConfigurationSectionName = $"{nameof(Ruya.Services.CloudStorage)}:{ProviderName}";

	public string ConnectionStringKey { get; set; } = null!;

	/// <summary>
	/// Gets or sets whether write operations verify and create missing containers before writing.
	/// Set to <c>false</c> when containers are provisioned externally (recommended for production
	/// and least-privilege credentials) to avoid extra container-level requests and permissions.
	/// </summary>
	public bool EnsureContainerExists { get; set; } = true;

	/// <summary>
	/// Gets or sets whether non-upload object-key and prefix inputs are normalized via
	/// <c>PathNormalizer</c>. Defaults to <c>false</c> so metadata, download, delete, copy, list prefix,
	/// and signed upload URL calls preserve exact provider keys returned by remote listings.
	/// </summary>
	public bool NormalizeObjectKeys { get; set; }
}
