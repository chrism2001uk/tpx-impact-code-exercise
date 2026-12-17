namespace UrlShortener.Api.Middleware;

public class GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception for {Method} {Path}", context.Request.Method, context.Request.Path);
            await WriteErrorResponseAsync(context);
        }
    }

    private static Task WriteErrorResponseAsync(HttpContext context)
    {
        return Results.Problem(
            detail: "An unexpected error occurred. Please try again later.",
            statusCode: StatusCodes.Status500InternalServerError)
            .ExecuteAsync(context);
    }
}
