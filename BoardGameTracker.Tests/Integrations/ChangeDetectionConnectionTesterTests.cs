using System.Threading;
using System.Threading.Tasks;
using BoardGameTracker.Common.DTOs;
using BoardGameTracker.Common.Enums;
using BoardGameTracker.Common.Models.ChangeDetection;
using BoardGameTracker.Common.Models.Integrations;
using BoardGameTracker.Core.ChangeDetection.Interfaces;
using BoardGameTracker.Core.Integrations;
using BoardGameTracker.Core.Settings.Interfaces;
using FluentAssertions;
using Moq;
using Xunit;

namespace BoardGameTracker.Tests.Integrations;

public class ChangeDetectionConnectionTesterTests
{
    private readonly Mock<IChangeDetectionClient> _clientMock = new();
    private readonly Mock<ISettingsService> _settingsServiceMock = new();
    private readonly ChangeDetectionConnectionTester _tester;

    public ChangeDetectionConnectionTesterTests()
    {
        _tester = new ChangeDetectionConnectionTester(_clientMock.Object, _settingsServiceMock.Object);
    }

    private void VerifyNoOtherCalls()
    {
        _clientMock.VerifyNoOtherCalls();
        _settingsServiceMock.VerifyNoOtherCalls();
    }

    [Fact]
    public void Integration_ShouldBeChangeDetection()
    {
        _tester.Integration.Should().Be(IntegrationKind.ChangeDetection);
        VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(ChangeDetectionStatus.Ok, IntegrationConnectionStatus.Ok, IntegrationMessageKeys.Ok)]
    [InlineData(ChangeDetectionStatus.NotConfigured, IntegrationConnectionStatus.NotConfigured, IntegrationMessageKeys.NotConfigured)]
    [InlineData(ChangeDetectionStatus.Unauthorized, IntegrationConnectionStatus.Unauthorized, IntegrationMessageKeys.Unauthorized)]
    [InlineData(ChangeDetectionStatus.Misconfigured, IntegrationConnectionStatus.Unreachable, IntegrationMessageKeys.Misconfigured)]
    [InlineData(ChangeDetectionStatus.Unreachable, IntegrationConnectionStatus.Unreachable, IntegrationMessageKeys.Unreachable)]
    [InlineData(ChangeDetectionStatus.WatchNotFound, IntegrationConnectionStatus.Unreachable, IntegrationMessageKeys.Unreachable)]
    [InlineData(ChangeDetectionStatus.ParseError, IntegrationConnectionStatus.Unreachable, IntegrationMessageKeys.Unreachable)]
    public async Task TestAsync_ShouldMapTheConnectionTest(ChangeDetectionStatus status, IntegrationConnectionStatus expected, string messageKey)
    {
        using var cts = new CancellationTokenSource();
        _clientMock.Setup(x => x.TestConnectionAsync(cts.Token)).ReturnsAsync(status);

        var result = await _tester.TestAsync(cts.Token);

        result.Should().Be(new IntegrationTestResult(expected, messageKey));
        _clientMock.Verify(x => x.TestConnectionAsync(cts.Token), Times.Once);
        VerifyNoOtherCalls();
    }

    [Fact]
    public async Task TestDraftAsync_ShouldTestTheDraftValues_WithoutReadingTheSavedSettings()
    {
        using var cts = new CancellationTokenSource();
        var draft = new IntegrationTestDto { BaseUrl = "http://draft:5000", ApiKey = "draft-key" };
        _clientMock.Setup(x => x.TestConnectionAsync("http://draft:5000", "draft-key", cts.Token)).ReturnsAsync(ChangeDetectionStatus.Unauthorized);

        var result = await _tester.TestDraftAsync(draft, cts.Token);

        result.Should().Be(IntegrationTestResult.Unauthorized);
        _clientMock.Verify(x => x.TestConnectionAsync("http://draft:5000", "draft-key", cts.Token), Times.Once);
        VerifyNoOtherCalls();
    }

    [Fact]
    public async Task TestDraftAsync_ShouldUseTheSavedKey_WhenTheDraftKeyIsEmpty()
    {
        using var cts = new CancellationTokenSource();
        var draft = new IntegrationTestDto { BaseUrl = "http://draft:5000", ApiKey = string.Empty };
        _settingsServiceMock.Setup(x => x.GetChangeDetectionSettingsAsync()).ReturnsAsync(("http://saved:5000", "saved-key"));
        _clientMock.Setup(x => x.TestConnectionAsync("http://draft:5000", "saved-key", cts.Token)).ReturnsAsync(ChangeDetectionStatus.Ok);

        var result = await _tester.TestDraftAsync(draft, cts.Token);

        result.Should().Be(IntegrationTestResult.Ok);
        _settingsServiceMock.Verify(x => x.GetChangeDetectionSettingsAsync(), Times.Once);
        _clientMock.Verify(x => x.TestConnectionAsync("http://draft:5000", "saved-key", cts.Token), Times.Once);
        VerifyNoOtherCalls();
    }
}
