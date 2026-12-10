# PhishCheckAI

An ASP.NET Core web app that flags phishing indicators in sample messages. Local rules flag patterns such as urgency, credential requests, gift card payments, links, and brand impersonation. Treat the score as a screening aid.

## Run locally

Install the .NET 8 SDK, then run from the solution directory.

```powershell
dotnet restore
dotnet run --project PhishCheckAI --launch-profile http
```

Open [PhishCheckAI](http://localhost:5147/) to analyze a sample message or [Swagger](http://localhost:5147/swagger) to try the API. The rule-based mode needs no account or API key.

## Optional OpenAI analysis

Set `OpenAI__ApiKey` through your environment or hosting secret manager before starting the app. For AWS Secrets Manager, set `OpenAI__SecretName` and `AWS_REGION` and grant the runtime permission to read the secret. The secret JSON must contain an `ApiKey` field.

With AI enabled, the submitted message and channel are sent to OpenAI, and the displayed score combines the rules and model scores. Use redacted or synthetic samples.
