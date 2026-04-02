using Google.Apis.Auth.OAuth2;
using Google.Apis.Drive.v3;
using Google.Apis.Services;
using GDLauncherSync.Configuration;

namespace GDLauncherSync.Drive;

public sealed class DriveClientFactory
{
    private readonly GoogleDriveOptions _options;

    public DriveClientFactory(GoogleDriveOptions options)
    {
        _options = options;
    }

    public async Task<DriveService> CreateAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_options.CredentialsFilePath))
        {
            throw new InvalidOperationException("Google Drive operations require GoogleDrive:CredentialsFilePath configured with OAuth2 credentials.");
        }

        var initializer = new BaseClientService.Initializer
        {
            ApplicationName = _options.ApplicationName
        };

        initializer.HttpClientInitializer = await CreateCredentialAsync(cancellationToken);
        return new DriveService(initializer);
    }

    private async Task<ICredential> CreateCredentialAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_options.CredentialsFilePath))
        {
            throw new FileNotFoundException("Google Drive credentials file was not found.", _options.CredentialsFilePath);
        }

        var credential = await LoadOAuth2CredentialAsync(cancellationToken);
        return credential;
    }

    private async Task<UserCredential> LoadOAuth2CredentialAsync(CancellationToken cancellationToken)
    {
        var credentialsPath = Environment.ExpandEnvironmentVariables(_options.CredentialsFilePath);
        var tokenStorePath = Environment.ExpandEnvironmentVariables(_options.TokenStorePath);

        // Load client secrets from credentials JSON file
        GoogleClientSecrets secrets;
        await using (var stream = File.OpenRead(credentialsPath))
        {
            secrets = await GoogleClientSecrets.FromStreamAsync(stream, cancellationToken);
        }

        // Create the token store directory if it doesn't exist
        if (!Directory.Exists(tokenStorePath))
        {
            Directory.CreateDirectory(tokenStorePath);
        }

        // Request authorization with GoogleWebAuthorizationBroker
        var credential = await GoogleWebAuthorizationBroker.AuthorizeAsync(
            secrets.Secrets,
            scopes: [DriveService.ScopeConstants.Drive],
            user: "user",
            taskCancellationToken: cancellationToken,
            dataStore: new Google.Apis.Util.Store.FileDataStore(tokenStorePath, fullPath: false)
        );

        return credential;
    }
}
