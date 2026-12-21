using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Pure.Primitives.Abstractions.Serialization.System;
using Pure.RelationalSchema.Abstractions.Serialization.System;

namespace Pure.RelationalSchema.Abstractions.OpenAPI.Schema.Tests;

/// <summary>
/// An in-memory ASP.NET Core application set up as the README tells: the primitive and
/// relational schema converters registered, then the given JSON options, and the
/// relational schemas added, unless the OpenAPI options are configured otherwise. Its one
/// endpoint, <c>POST /request</c>, is the given handler.
/// </summary>
internal sealed record OpenApiApplication
{
    private readonly Delegate _handler;

    private readonly Action<JsonSerializerOptions> _json;

    private readonly Action<OpenApiOptions> _configure;

    public OpenApiApplication(Delegate handler)
        : this(handler, _ => { }) { }

    public OpenApiApplication(Delegate handler, Action<JsonSerializerOptions> json)
        : this(handler, json, options => options.AddRelationalSchema()) { }

    public OpenApiApplication(
        Delegate handler,
        Action<JsonSerializerOptions> json,
        Action<OpenApiOptions> configure
    )
    {
        _handler = handler;
        _json = json;
        _configure = configure;
    }

    public async Task<JsonObject> DocumentAsync()
    {
        string json = await RunAsync(client => client.GetStringAsync("/openapi/v1.json"));

        return JsonNode.Parse(json)!.AsObject();
    }

    public async Task<JsonNode> ResponseAsync()
    {
        string json = await RunAsync(async client =>
        {
            using HttpResponseMessage response = await client.PostAsync("/request", null);

            return await response.EnsureSuccessStatusCode().Content.ReadAsStringAsync();
        });

        return JsonNode.Parse(json)!;
    }

    private async Task<string> RunAsync(Func<HttpClient, Task<string>> request)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        _ = builder.WebHost.UseTestServer();
        _ = builder.Services.ConfigureHttpJsonOptions(options =>
        {
            foreach (JsonConverter converter in new PrimitiveConverters())
            {
                options.SerializerOptions.Converters.Add(converter);
            }

            foreach (JsonConverter converter in new RelationalSchemaConverters())
            {
                options.SerializerOptions.Converters.Add(converter);
            }

            _json(options.SerializerOptions);
        });
        _ = builder.Services.AddOpenApi(_configure);

        await using WebApplication application = builder.Build();
        _ = application.MapOpenApi();
        _ = application.MapPost("/request", _handler);

        await application.StartAsync();

        using HttpClient client = application.GetTestClient();
        string json = await request(client);

        await application.StopAsync();

        return json;
    }
}
