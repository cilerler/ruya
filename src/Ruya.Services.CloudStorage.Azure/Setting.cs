namespace Ruya.Services.CloudStorage.Azure;

public class Setting
{
    public const string ProviderName = nameof(Ruya.Services.CloudStorage.Azure);
	public const string ConfigurationSectionName = $"{nameof(Ruya.Services.CloudStorage)}:{ProviderName}";

	public string ConnectionStringKey { get; set; } = null!;

	public string Container
	{
		get;
		set => field = value?.ToLowerInvariant() ?? null!;
	} = null!;

	/// <summary>
	/// Gets or sets whether write operations verify and create missing containers before writing.
	/// Set to <c>false</c> when containers are provisioned externally (recommended for production
	/// and least-privilege credentials) to avoid extra container-level requests and permissions.
	/// </summary>
	public bool EnsureContainerExists { get; set; } = true;
}
