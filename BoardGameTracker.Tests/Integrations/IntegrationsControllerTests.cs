using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BoardGameTracker.Api.Controllers;
using BoardGameTracker.Common.DTOs;
using BoardGameTracker.Common.Enums;
using BoardGameTracker.Core.Integrations.Interfaces;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace BoardGameTracker.Tests.Integrations;

public class IntegrationsControllerTests
{
    private readonly Mock<IIntegrationStatusService> _serviceMock = new();
    private readonly IntegrationsController _controller;
    private readonly CancellationToken _token = new CancellationTokenSource().Token;

    public IntegrationsControllerTests()
    {
        _controller = new IntegrationsController(_serviceMock.Object);
    }

    private void VerifyNoOtherCalls()
    {
        _serviceMock.VerifyNoOtherCalls();
    }

    private static IntegrationStatusDto Status(IntegrationKind integration, IntegrationConnectionStatus status) => new()
    {
        Integration = integration,
        Status = status,
        CheckedAt = new DateTime(2026, 10, 16, 9, 30, 0, DateTimeKind.Utc),
        MessageKey = "ok"
    };

    [Fact]
    public async Task GetStatus_ShouldReturnEveryIntegration()
    {
        var statuses = new List<IntegrationStatusDto>
        {
            Status(IntegrationKind.Bgg, IntegrationConnectionStatus.Ok),
            Status(IntegrationKind.ChangeDetection, IntegrationConnectionStatus.NotConfigured)
        };
        _serviceMock.Setup(x => x.GetAllAsync(_token)).ReturnsAsync(statuses);

        var result = await _controller.GetStatus(_token);

        result.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeSameAs(statuses);
        _serviceMock.Verify(x => x.GetAllAsync(_token), Times.Once);
        VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("bgg", IntegrationKind.Bgg)]
    [InlineData("BGG", IntegrationKind.Bgg)]
    [InlineData("changedetection", IntegrationKind.ChangeDetection)]
    [InlineData("changeDetection", IntegrationKind.ChangeDetection)]
    public async Task Test_ShouldTestTheRequestedIntegration(string integration, IntegrationKind expected)
    {
        var status = Status(expected, IntegrationConnectionStatus.Unauthorized);
        _serviceMock.Setup(x => x.TestAsync(expected, _token)).ReturnsAsync(status);

        var result = await _controller.Test(integration, null, _token);

        result.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeSameAs(status);
        _serviceMock.Verify(x => x.TestAsync(expected, _token), Times.Once);
        VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("1")]
    [InlineData("0")]
    [InlineData("openai")]
    public async Task Test_ShouldReturnNotFound_ForAnUnknownIntegration(string integration)
    {
        var result = await _controller.Test(integration, null, _token);

        result.Should().BeOfType<NotFoundResult>();
        VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Test_ShouldTestTheDraft_WhenOneIsPosted()
    {
        var draft = new IntegrationTestDto { BaseUrl = "http://cd:5000", ApiKey = "draft-key" };
        var status = Status(IntegrationKind.ChangeDetection, IntegrationConnectionStatus.Ok);
        _serviceMock.Setup(x => x.TestDraftAsync(IntegrationKind.ChangeDetection, draft, _token)).ReturnsAsync(status);

        var result = await _controller.Test("changeDetection", draft, _token);

        result.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeSameAs(status);
        _serviceMock.Verify(x => x.TestDraftAsync(IntegrationKind.ChangeDetection, draft, _token), Times.Once);
        VerifyNoOtherCalls();
    }
}
