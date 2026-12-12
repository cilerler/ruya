namespace Ruya.Services.CloudStorage.Amazon;

public class Setting
{
    public const string ProviderName = nameof(Ruya.Services.CloudStorage.Amazon);
	public const string ConfigurationSectionName = $"{nameof(Ruya.Services.CloudStorage)}:{ProviderName}";

	public string? AccessKey { get; set; }
	public string? SecretKey { get; set; }
	public string? Region { get; set; }
    public string? ServiceUrl { get; set; }

	/// <summary>
	/// Gets or sets whether non-upload object-key and prefix inputs are normalized via
	/// <c>PathNormalizer</c>. Defaults to <c>false</c> so metadata, download, delete, copy, list prefix,
	/// and signed upload URL calls preserve exact provider keys returned by remote listings.
	/// </summary>
	public bool NormalizeObjectKeys { get; set; }
}
