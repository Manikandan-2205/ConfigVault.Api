using ConfigVault.Api.Extensions;
using ConfigVault.Api.Models;
using ConfigVault.Application.Common.Errors;
using FluentResults;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace ConfigVault.Tests.Api;

public sealed class ResultExtensionsTests
{
    [Fact]
    public void ToActionResult_MapsFluentResultsToCommonApiResponse()
    {
        var controller = new DummyController
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

        var okResult = Result.Ok("hello").ToActionResult(controller, "Created!", 201) as ObjectResult;
        Assert.NotNull(okResult);
        Assert.Equal(201, okResult.StatusCode);
        var okEnvelope = Assert.IsType<ApiResponse<string>>(okResult.Value);
        Assert.True(okEnvelope.Success);
        Assert.Equal("hello", okEnvelope.Data);
        Assert.Equal("Created!", okEnvelope.Message);

        var failResult = Result.Fail<string>(AppError.NotFound("Missing")).ToActionResult(controller) as ObjectResult;
        Assert.NotNull(failResult);
        Assert.Equal(404, failResult.StatusCode);
        var failEnvelope = Assert.IsType<ApiResponse<string>>(failResult.Value);
        Assert.False(failEnvelope.Success);
        Assert.Single(failEnvelope.Errors);
        Assert.Equal("NOT_FOUND", failEnvelope.Errors[0].Code);
    }

    private sealed class DummyController : ControllerBase;
}
