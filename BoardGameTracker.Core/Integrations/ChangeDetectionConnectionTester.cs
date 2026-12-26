using BoardGameTracker.Common.DTOs;
using BoardGameTracker.Common.Enums;
using BoardGameTracker.Common.Models.ChangeDetection;
using BoardGameTracker.Common.Models.Integrations;
using BoardGameTracker.Core.ChangeDetection.Interfaces;
using BoardGameTracker.Core.Integrations.Interfaces;
using BoardGameTracker.Core.Settings.Interfaces;

namespace BoardGameTracker.Core.Integrations;

public class ChangeDetectionConnectionTester : IIntegrationTester
{
    private readonly IChangeDetectionClient _changeDetectionClient;
    private readonly ISettingsService _settingsService;

    public ChangeDetectionConnectionTester(IChangeDetectionClient changeDetectionClient, ISettingsService settingsService)
    {
        _changeDetectionClient = changeDetectionClient;
        _settingsService = settingsService;
    }

    public IntegrationKind Integration => IntegrationKind.ChangeDetection;

    public async Task<IntegrationTestResult> TestAsync(CancellationToken cancellationToken = default)
    {
        return Map(await _changeDetectionClient.TestConnectionAsync(cancellationToken));
    }

    public async Task<IntegrationTestResult> TestDraftAsync(IntegrationTestDto draft, CancellationToken cancellationToken = default)
    {
        var apiKey = draft.ApiKey;
        if (apiKey == string.Empty)
        {
            (_, apiKey) = await _settingsService.GetChangeDetectionSettingsAsync();
        }

        return Map(await _changeDetectionClient.TestConnectionAsync(draft.BaseUrl, apiKey, cancellationToken));
    }

    private static IntegrationTestResult Map(ChangeDetectionStatus status)
    {
        return status switch
        {
            ChangeDetectionStatus.Ok => IntegrationTestResult.Ok,
            ChangeDetectionStatus.NotConfigured => IntegrationTestResult.NotConfigured,
            ChangeDetectionStatus.Unauthorized => IntegrationTestResult.Unauthorized,
            ChangeDetectionStatus.Misconfigured => IntegrationTestResult.Unreachable(IntegrationMessageKeys.Misconfigured),
            _ => IntegrationTestResult.Unreachable()
        };
    }
}
