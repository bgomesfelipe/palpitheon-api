using Microsoft.AspNetCore.Mvc;

namespace Palpitheon.Api.Common;

public enum ResultStatus
{
    Ok,
    NotFound,
    Conflict,
    Forbidden
}

public class Result
{
    public ResultStatus Status { get; }
    public string? Error { get; }

    protected Result(ResultStatus status, string? error)
    {
        Status = status;
        Error = error;
    }

    public static Result Ok() => new(ResultStatus.Ok, null);
    public static Result NotFound(string? message = null) => new(ResultStatus.NotFound, message);
    public static Result Conflict(string message) => new(ResultStatus.Conflict, message);
    public static Result Forbidden(string message) => new(ResultStatus.Forbidden, message);
}

public sealed class Result<T> : Result
{
    public T? Value { get; }

    private Result(ResultStatus status, T? value, string? error) : base(status, error)
    {
        Value = value;
    }

    public static Result<T> Ok(T value) => new(ResultStatus.Ok, value, null);
    public static new Result<T> NotFound(string? message = null) => new(ResultStatus.NotFound, default, message);
    public static new Result<T> Conflict(string message) => new(ResultStatus.Conflict, default, message);
    public static new Result<T> Forbidden(string message) => new(ResultStatus.Forbidden, default, message);
}

public static class ResultExtensions
{
    /// <summary>Traduz um Result de falha em ProblemDetails. Use só quando Status != Ok.</summary>
    public static IActionResult ToProblem(this ControllerBase controller, Result result) =>
        result.Status switch
        {
            ResultStatus.NotFound => controller.Problem(statusCode: StatusCodes.Status404NotFound, detail: result.Error),
            ResultStatus.Conflict => controller.Problem(statusCode: StatusCodes.Status409Conflict, detail: result.Error),
            // Problem(403) em vez de Forbid(): com cookie, o Forbid() passa pelo handler de autenticação.
            ResultStatus.Forbidden => controller.Problem(statusCode: StatusCodes.Status403Forbidden, detail: result.Error),
            _ => throw new InvalidOperationException("Result de sucesso não vira ProblemDetails.")
        };

    /// <summary>204 quando Ok; ProblemDetails caso contrário.</summary>
    public static IActionResult ToNoContent(this ControllerBase controller, Result result) =>
        result.Status == ResultStatus.Ok ? controller.NoContent() : controller.ToProblem(result);

    /// <summary>200 com o valor quando Ok; ProblemDetails caso contrário.</summary>
    public static IActionResult ToOk<T>(this ControllerBase controller, Result<T> result) =>
        result.Status == ResultStatus.Ok ? controller.Ok(result.Value) : controller.ToProblem(result);
}
