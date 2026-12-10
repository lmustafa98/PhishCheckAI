using Amazon;
using Amazon.SecretsManager;
using Amazon.SecretsManager.Model;
using System.Text.Json;

namespace PhishCheckAI;

public static class AwsSecrets
{
    public static async Task<string?> GetOpenAiKeyAsync(IConfiguration config)
    {
        var secretName = config["OpenAI:SecretName"]; // from OpenAI__SecretName env var
        if (string.IsNullOrWhiteSpace(secretName))
            return null;

        var regionName = config["AWS_REGION"] ?? "us-east-1";

        using var client = new AmazonSecretsManagerClient(
            RegionEndpoint.GetBySystemName(regionName));

        var response = await client.GetSecretValueAsync(new GetSecretValueRequest
        {
            SecretId = secretName
        });

        if (string.IsNullOrWhiteSpace(response.SecretString))
            return null;

        using var doc = JsonDocument.Parse(response.SecretString);
        if (doc.RootElement.TryGetProperty("ApiKey", out var apiKey))
            return apiKey.GetString();

        return null;
    }
}
