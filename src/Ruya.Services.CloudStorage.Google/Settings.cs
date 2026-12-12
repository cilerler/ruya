using System.ComponentModel.DataAnnotations;

namespace Ruya.Services.CloudStorage.Google;

public class StorageServiceSettings
{
    public const string ProviderName = nameof(Ruya.Services.CloudStorage.Google);
	public const string ConfigurationSectionName = $"{nameof(Ruya.Services.CloudStorage)}:{ProviderName}";

	[Required]
	public string Credential { get; internal set; } = null!;

	/// <summary>
	/// Gets or sets whether non-upload object-key and prefix inputs are normalized via
	/// <c>PathNormalizer</c>. Defaults to <c>false</c> so metadata, download, delete, copy, list prefix,
	/// and signed upload URL calls preserve exact provider keys returned by remote listings.
	/// </summary>
	public bool NormalizeObjectKeys { get; set; }
}
