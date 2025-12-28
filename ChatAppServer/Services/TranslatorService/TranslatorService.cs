using System.Text;
using System.Text.Json;

using ChatAppServer.Models.Dtos.Translator;

namespace ChatAppServer.Services.TranslatorService;

public class TranslatorService : ITranslatorService
{
    private readonly IConfiguration _config;

    private string Key => _config.GetSection("AzureTranslator").GetValue<string>("Key")!;
    private string Endpoint => _config.GetSection("AzureTranslator").GetValue<string>("Endpoint")!;
    private string Location => _config.GetSection("AzureTranslator").GetValue<string>("Location")!;

    public TranslatorService(IConfiguration config)
    {
        _config = config;
    }

    public async Task<string> TranslateText(string langFrom, string langTo, string text)
    {
        var options = new JsonSerializerOptions() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        var requestBody =  JsonSerializer.Serialize<object[]>([new {Text = text}], options);

        using var client = new HttpClient();
        using var request = new HttpRequestMessage();

        request.Method = HttpMethod.Post;
        request.RequestUri = GetUri(langFrom, langTo);
        request.Content = new StringContent(requestBody, Encoding.UTF8, "application/json");
        request.Headers.Add("Ocp-Apim-Subscription-Key", Key);

        request.Headers.Add("Ocp-Apim-Subscription-Region", Location);

        
        HttpResponseMessage response = await client.SendAsync(request).ConfigureAwait(false);

        var jsonContent = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
        var result = JsonSerializer.Deserialize<List<TranslatorTextResult>>(jsonContent, options);

        if (result != null && result.Count != 0)
        {
            return result.First().Translations.First().Text;
        }

        return string.Empty;
    }
    public async Task<IEnumerable<string>> TranslateTextBulk(string langTo, IEnumerable<string> texts)
    {
        var options = new JsonSerializerOptions() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

        var textsToSerialize = texts.Select(t =>  new {Text = t}).ToArray();

        var requestBody = JsonSerializer.Serialize<object[]>(textsToSerialize, options);

        using var client = new HttpClient();
        using var request = new HttpRequestMessage();

        request.Method = HttpMethod.Post;
        request.RequestUri = GetDetectiveUri(langTo);
        request.Content = new StringContent(requestBody, Encoding.UTF8, "application/json");
        request.Headers.Add("Ocp-Apim-Subscription-Key", Key);

        request.Headers.Add("Ocp-Apim-Subscription-Region", Location);


        HttpResponseMessage response = await client.SendAsync(request).ConfigureAwait(false);

        var jsonContent = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
        var result = JsonSerializer.Deserialize<List<TranslateTextBulkResult>>(jsonContent, options);

        if (result != null && result.Count != 0)
        {
            return result.Select(t => t.Translations.First().Text);
        }

        return [];
    }

    private Uri GetUri(string langFrom, string langTo) => new ($"{Endpoint}/translate?api-version=3.0&from={langFrom}&to={langTo}");
    private Uri GetDetectiveUri(string langTo) => new($"{Endpoint}/translate?api-version=3.0&to={langTo}");

}
