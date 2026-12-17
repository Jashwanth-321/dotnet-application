using System.Net.Http.Headers;

var builder = WebApplication.CreateBuilder(args);

// In docker-compose this points to the private api-server service.
var apiUrl = Environment.GetEnvironmentVariable("API_URL") ?? "http://localhost:8080";
builder.Services.AddHttpClient("api", client =>
    client.BaseAddress = new Uri(apiUrl.TrimEnd('/') + "/"));

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

// Forwards /api/* from the browser to the API server, so the browser only talks to this app.
app.Map("/api/{**path}", async (HttpContext context, IHttpClientFactory clientFactory, string path) =>
{
    var client = clientFactory.CreateClient("api");
    var request = new HttpRequestMessage(
        new HttpMethod(context.Request.Method),
        $"api/{path}{context.Request.QueryString}");

    if (context.Request.ContentLength > 0)
    {
        request.Content = new StreamContent(context.Request.Body);
        request.Content.Headers.ContentType = MediaTypeHeaderValue.Parse(context.Request.ContentType ?? "application/json");
    }

    using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, context.RequestAborted);
    context.Response.StatusCode = (int)response.StatusCode;
    context.Response.ContentType = response.Content.Headers.ContentType?.ToString() ?? "application/json";
    await response.Content.CopyToAsync(context.Response.Body, context.RequestAborted);
});

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.Run();

