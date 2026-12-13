using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Kiota.Http.HttpClientLibrary;
using Soenneker.Extensions.Configuration;
using Soenneker.Extensions.ValueTask;
using Soenneker.PlanetScale.HttpClients.Abstract;
using Soenneker.PlanetScale.OpenApiClientUtil.Abstract;
using Soenneker.PlanetScale.OpenApiClient;
using Soenneker.Kiota.GenericAuthenticationProvider;
using Soenneker.Utils.AsyncSingleton;

namespace Soenneker.PlanetScale.OpenApiClientUtil;

public sealed class PlanetScaleOpenApiClientUtil : IPlanetScaleOpenApiClientUtil
{
    private readonly AsyncSingleton<PlanetScaleOpenApiClient> _client;

    public PlanetScaleOpenApiClientUtil(IPlanetScaleOpenApiHttpClient httpClientUtil, IConfiguration configuration)
    {
        _client = new AsyncSingleton<PlanetScaleOpenApiClient>((httpClientUtil, configuration), static async (state, token) =>
        {
            var (clientProvider, config) = ((IPlanetScaleOpenApiHttpClient, IConfiguration))state;
            HttpClient httpClient = await clientProvider.Get(token).NoSync();

            var apiKey = config.GetStringStrict("PlanetScale:ApiKey");
            string authHeaderName = config["PlanetScale:AuthHeaderName"] ?? "Authorization";
            string authHeaderValueTemplate = config["PlanetScale:AuthHeaderValueTemplate"] ?? "{token}";
            string authHeaderValue = authHeaderValueTemplate.Replace("{token}", apiKey, StringComparison.Ordinal);

            var requestAdapter = new HttpClientRequestAdapter(new GenericAuthenticationProvider(headerName: authHeaderName, headerValue: authHeaderValue),
                httpClient: httpClient)
            {
                BaseUrl = httpClient.BaseAddress!.AbsoluteUri.TrimEnd('/')
            };

            return new PlanetScaleOpenApiClient(requestAdapter);
        });
    }

    public ValueTask<PlanetScaleOpenApiClient> Get(CancellationToken cancellationToken = default)
    {
        return _client.Get(cancellationToken);
    }

    public void Dispose()
    {
        _client.Dispose();
    }

    public ValueTask DisposeAsync()
    {
        return _client.DisposeAsync();
    }
}
