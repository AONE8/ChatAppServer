using System.Net;
using System.Net.Mime;
using System.Text.Json;


namespace ChatAppServer.Middlewares;

public class ExceptionHandlingMiddleware : IMiddleware
{
    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            await HandleException(context, ex);
        }
    }

    private static Task HandleException(HttpContext context, Exception ex)
    {
        context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
        context.Response.ContentType = MediaTypeNames.Application.Json;

        return context.Response.WriteAsync(JsonSerializer.Serialize(new {  context.Response.StatusCode, ex.Message }));
    }
}
