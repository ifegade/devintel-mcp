using System.Net;
using System.Text;
using DevIntel.Providers.WorldBank.Clients;
using DevIntel.Providers.WorldBank.Configurations;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace DevIntel.Providers.WorldBank.Tests;


public sealed class WorldBankApiClientTests
{
    [Fact]
    public async Task GetObservationsAsync_ShouldPreserveNullValues()
    {
        const string response = """
        [
          {
            "page": 1,
            "pages": 1,
            "per_page": "500",
            "total": 1,
            "sourceid": "2"
          },
          [
            {
              "countryiso3code": "NGA",
              "country": {
                "id": "NG",
                "value": "Nigeria"
              },
              "indicator": {
                "id": "NY.GDP.MKTP.CD",
                "value": "GDP"
              },
              "date": "2025",
              "value": null
            }
          ]
        ]
        """;

        var handler = new FakeHttpMessageHandler(
            _ => CreateResponse(response));

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri(
                "https://api.worldbank.org/v2/")
        };

        var client = CreateClient(httpClient);

        var result = await client.GetObservationsAsync(
            ["NGA"],
            "NY.GDP.MKTP.CD",
            2025,
            2025);

        var observation = Assert.Single(result.Observations);

        Assert.Null(observation.Value);
        Assert.Equal("NGA", observation.CountryCode);
        Assert.Equal("2025", observation.Period);
    }

    [Fact]
    public async Task GetCountriesAsync_ShouldRetrieveAllPages()
    {
        var requestCount = 0;

        var handler = new FakeHttpMessageHandler(request =>
        {
            requestCount++;

            var response = request.RequestUri!
                .Query.Contains("page=2&")
                    ? """
                      [
                        {"page":2,"pages":2,"total":2},
                        [{"id":"GHA","name":"Ghana"}]
                      ]
                      """
                    : """
                      [
                        {"page":1,"pages":2,"total":2},
                        [{"id":"NGA","name":"Nigeria"}]
                      ]
                      """;

            return CreateResponse(response);
        });

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri(
                "https://api.worldbank.org/v2/")
        };

        var client = CreateClient(httpClient);

        var countries = await client.GetCountriesAsync();

        Assert.Equal(2, requestCount);
        Assert.Equal(2, countries.Count);

        Assert.Contains(countries, c => c.Code == "NGA");
        Assert.Contains(countries, c => c.Code == "GHA");
    }

    private static WorldBankApiClient CreateClient(
        HttpClient httpClient)
    {
        return new WorldBankApiClient(
            httpClient,
            Options.Create(new WorldBankOptions()),
            NullLogger<WorldBankApiClient>.Instance);
    }

    private static HttpResponseMessage CreateResponse(
        string json)
    {
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(
                json,
                Encoding.UTF8,
                "application/json")
        };
    }
}
