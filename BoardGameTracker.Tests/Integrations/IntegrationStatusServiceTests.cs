using System;
using System.Threading;
using System.Threading.Tasks;
using BoardGameTracker.Common.DTOs;
using BoardGameTracker.Common.Enums;
using BoardGameTracker.Common.Models.Integrations;
using BoardGameTracker.Core.Common;
using BoardGameTracker.Core.Integrations;
using BoardGameTracker.Core.Integrations.Interfaces;
using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using Xunit;

namespace BoardGameTracker.Tests.Integrations;

public class IntegrationStatusServiceTests
{
    private static readonly DateTime Now = new(2026, 10, 16, 9, 30, 0, DateTimeKind.Utc);
    private readonly CancellationToken _token = new CancellationTokenSource().Token;

    private readonly Mock<IIntegrationTester> _bggTesterMock;
    private readonly Mock<IIntegrationTester> _changeDetectionTesterMock;
    private readonly Mock<IDateTimeProvider> _dateTimeProviderMock;
    private readonly IntegrationStatusService _service;

    public IntegrationStatusServiceTests()
    {
        _bggTesterMock = new Mock<IIntegrationTester>();
        _bggTesterMock.SetupGet(x => x.Integration).Returns(IntegrationKind.Bgg);
        _bggTesterMock.Setup(x => x.TestAsync(_token)).ReturnsAsync(IntegrationTestResult.Ok);

        _changeDetectionTesterMock = new Mock<IIntegrationTester>();
        _changeDetectionTesterMock.SetupGet(x => x.Integration).Returns(IntegrationKind.ChangeDetection);
        _changeDetectionTesterMock.Setup(x => x.TestAsync(_token)).ReturnsAsync(IntegrationTestResult.NotConfigured);

        _dateTimeProviderMock = new Mock<IDateTimeProvider>();
        _dateTimeProviderMock.SetupGet(x => x.UtcNow).Returns(Now);

        _service = new IntegrationStatusService(
            [_changeDetectionTesterMock.Object, _bggTesterMock.Object],
            new MemoryCache(new MemoryCacheOptions()),
            _dateTimeProviderMock.Object);
    }

    private void VerifyNoOtherCalls()
    {
        _bggTesterMock.VerifyNoOtherCalls();
        _changeDetectionTesterMock.VerifyNoOtherCalls();
        _dateTimeProviderMock.VerifyNoOtherCalls();
    }

    private void VerifyTesterSetup()
    {
        _bggTesterMock.VerifyGet(x => x.Integration, Times.AtLeastOnce);
        _changeDetectionTesterMock.VerifyGet(x => x.Integration, Times.AtLeastOnce);
    }

    [Fact]
    public async Task GetAllAsync_ShouldTestEveryIntegration_InAStableOrder()
    {
        var statuses = await _service.GetAllAsync(_token);

        statuses.Should().HaveCount(2);
        statuses[0].Integration.Should().Be(IntegrationKind.Bgg);
        statuses[0].Status.Should().Be(IntegrationConnectionStatus.Ok);
        statuses[0].MessageKey.Should().Be(IntegrationMessageKeys.Ok);
        statuses[0].CheckedAt.Should().Be(Now);
        statuses[1].Integration.Should().Be(IntegrationKind.ChangeDetection);
        statuses[1].Status.Should().Be(IntegrationConnectionStatus.NotConfigured);
        _bggTesterMock.Verify(x => x.TestAsync(_token), Times.Once);
        _changeDetectionTesterMock.Verify(x => x.TestAsync(_token), Times.Once);
        _dateTimeProviderMock.VerifyGet(x => x.UtcNow, Times.Exactly(2));
        VerifyTesterSetup();
        VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetAllAsync_ShouldServeTheCachedStatus_OnTheSecondCall()
    {
        var first = await _service.GetAllAsync(_token);
        var second = await _service.GetAllAsync(_token);

        second.Should().Equal(first);
        _bggTesterMock.Verify(x => x.TestAsync(_token), Times.Once);
        _changeDetectionTesterMock.Verify(x => x.TestAsync(_token), Times.Once);
        _dateTimeProviderMock.VerifyGet(x => x.UtcNow, Times.Exactly(2));
        VerifyTesterSetup();
        VerifyNoOtherCalls();
    }

    [Fact]
    public async Task TestAsync_ShouldBypassTheCache_AndRefreshIt()
    {
        await _service.GetAllAsync(_token);
        _bggTesterMock.Setup(x => x.TestAsync(_token)).ReturnsAsync(IntegrationTestResult.Unauthorized);

        var tested = await _service.TestAsync(IntegrationKind.Bgg, _token);
        var all = await _service.GetAllAsync(_token);

        tested.Integration.Should().Be(IntegrationKind.Bgg);
        tested.Status.Should().Be(IntegrationConnectionStatus.Unauthorized);
        tested.MessageKey.Should().Be(IntegrationMessageKeys.Unauthorized);
        all[0].Should().BeSameAs(tested);
        _bggTesterMock.Verify(x => x.TestAsync(_token), Times.Exactly(2));
        _changeDetectionTesterMock.Verify(x => x.TestAsync(_token), Times.Once);
        _dateTimeProviderMock.VerifyGet(x => x.UtcNow, Times.Exactly(3));
        VerifyTesterSetup();
        VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Invalidate_ShouldForceANewTest_OnTheNextCall()
    {
        await _service.GetAllAsync(_token);

        _service.Invalidate();
        await _service.GetAllAsync(_token);

        _bggTesterMock.Verify(x => x.TestAsync(_token), Times.Exactly(2));
        _changeDetectionTesterMock.Verify(x => x.TestAsync(_token), Times.Exactly(2));
        _dateTimeProviderMock.VerifyGet(x => x.UtcNow, Times.Exactly(4));
        VerifyTesterSetup();
        VerifyNoOtherCalls();
    }

    [Fact]
    public void CacheDuration_ShouldBeShort()
    {
        IntegrationStatusService.CacheDuration.Should().Be(TimeSpan.FromMinutes(5));
        VerifyTesterSetup();
        VerifyNoOtherCalls();
    }

    [Fact]
    public async Task TestDraftAsync_ShouldNotReplaceTheCachedStatus()
    {
        var draft = new IntegrationTestDto { BaseUrl = "http://cd:5000", ApiKey = "draft-key" };
        _changeDetectionTesterMock.Setup(x => x.TestDraftAsync(draft, _token)).ReturnsAsync(IntegrationTestResult.Ok);

        var all = await _service.GetAllAsync(_token);
        var tested = await _service.TestDraftAsync(IntegrationKind.ChangeDetection, draft, _token);
        var cached = await _service.GetAllAsync(_token);

        tested.Integration.Should().Be(IntegrationKind.ChangeDetection);
        tested.Status.Should().Be(IntegrationConnectionStatus.Ok);
        tested.CheckedAt.Should().Be(Now);
        cached[1].Should().BeSameAs(all[1]);
        cached[1].Status.Should().Be(IntegrationConnectionStatus.NotConfigured);
        _bggTesterMock.Verify(x => x.TestAsync(_token), Times.Once);
        _changeDetectionTesterMock.Verify(x => x.TestAsync(_token), Times.Once);
        _changeDetectionTesterMock.Verify(x => x.TestDraftAsync(draft, _token), Times.Once);
        _dateTimeProviderMock.VerifyGet(x => x.UtcNow, Times.Exactly(3));
        VerifyTesterSetup();
        VerifyNoOtherCalls();
    }
}
