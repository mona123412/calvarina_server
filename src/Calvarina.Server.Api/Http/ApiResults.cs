using Calvarina.Domain.Common;
using Microsoft.AspNetCore.Http;

namespace Calvarina.Server.Api.Http;

public static class ApiResults
{
    public static IResult From(ActionResult result) =>
        result.Ok ? Results.Ok(new ApiMessage(true, result.Message)) : Results.BadRequest(new ApiMessage(false, result.Message));

    public static IResult Ok(string message = "") => Results.Ok(new ApiMessage(true, message));

    public static IResult Fail(string message, int status = StatusCodes.Status400BadRequest) =>
        Results.Json(new ApiMessage(false, message), statusCode: status);
}
