using System.Net.Http.Json;

namespace ApiServices;

// Her yayın yalnızca kendi Api:BaseUrl adresindeki controller uç noktalarını çağırır.
public sealed class ApiService(IHttpClientFactory factory, IConfiguration configuration, ApiSessionState session)
{
    public async Task<T> SendAsync<T>(
        HttpMethod method,
        string path,
        HttpContent? content = null,
        CancellationToken token = default)
    {
        if (!Uri.TryCreate(configuration["Api:BaseUrl"], UriKind.Absolute, out var address)
            || address.Scheme is not ("http" or "https"))
        {
            throw new InvalidOperationException("Api:BaseUrl ayarlanmalıdır.");
        }

        var baseAddress = new Uri(address.AbsoluteUri.TrimEnd('/') + "/");
        var requestAddress = new Uri(baseAddress, path);
        if (!baseAddress.IsBaseOf(requestAddress) || requestAddress.UserInfo.Length > 0)
            throw new InvalidOperationException("API isteği uygulamanın kendi API adresine gönderilmelidir.");
        if (string.IsNullOrEmpty(session.CookieHeader))
            throw new UnauthorizedAccessException("API işlemi için yeniden giriş yapın.");

        using var client = factory.CreateClient("GivingApi");
        using var request = new HttpRequestMessage(method, requestAddress);
        request.Headers.Add("Cookie", session.CookieHeader);
        request.Content = content;
        using var response = await client.SendAsync(request, token);
        if (!response.IsSuccessStatusCode)
        {
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                throw new UnauthorizedAccessException("API oturumu geçersiz veya süresi dolmuş. Yeniden giriş yapın.");
            if (response.StatusCode == System.Net.HttpStatusCode.Forbidden)
                throw new UnauthorizedAccessException("API erişim yetkisi bulunmuyor.");

            var message = $"API yanıtı: {(int)response.StatusCode}. ({requestAddress.AbsolutePath})";
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                message += " Kayıt veya API adresi bulunamadı; aynı A/B sitesini ve kayıt kimliğini kontrol edin.";
            if ((int)response.StatusCode is >= 300 and < 400
                && response.Headers.Location is { } location)
            {
                var target = new Uri(request.RequestUri!, location);
                if (target.AbsolutePath.EndsWith("/Account/Login", StringComparison.OrdinalIgnoreCase))
                    throw new UnauthorizedAccessException("API oturumu geçersiz veya süresi dolmuş. Yeniden giriş yapın.");
                message += $" İstek {target.GetLeftPart(UriPartial.Path)} adresine yönlendiriliyor. Api:BaseUrl ayarını doğrudan hedef adresle eşleştirin.";
            }

            if (response.StatusCode == System.Net.HttpStatusCode.BadRequest
                && response.Content.Headers.ContentType?.MediaType == "application/json")
            {
                try
                {
                    var error = await response.Content.ReadFromJsonAsync<ApiResult>(cancellationToken: token);
                    if (!string.IsNullOrWhiteSpace(error?.Message))
                    {
                        message += " " + error.Message;
                    }
                }
                catch (System.Text.Json.JsonException)
                {
                }
            }

            if (response.StatusCode == System.Net.HttpStatusCode.BadRequest
                && response.Content.Headers.ContentType?.MediaType == "application/problem+json")
            {
                try
                {
                    var problem = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>(cancellationToken: token);
                    if (problem.TryGetProperty("errors", out var errors) && errors.ValueKind == System.Text.Json.JsonValueKind.Object)
                    {
                        var details = errors.EnumerateObject()
                            .Where(field => field.Value.ValueKind == System.Text.Json.JsonValueKind.Array)
                            .SelectMany(field => field.Value.EnumerateArray())
                            .Where(value => value.ValueKind == System.Text.Json.JsonValueKind.String)
                            .Select(value => value.GetString()).Take(5);
                        message += " " + string.Join(" | ", details);
                    }
                }
                catch (System.Text.Json.JsonException) { }
            }
            throw new HttpRequestException(message, null, response.StatusCode);
        }

        return await response.Content.ReadFromJsonAsync<T>(cancellationToken: token)
            ?? throw new InvalidOperationException("API yanıtı boş.");
    }

    public Task<T> GetAsync<T>(string path) => SendAsync<T>(HttpMethod.Get, path);

    public Task<T> PostAsync<T>(string path, object value) =>
        SendAsync<T>(HttpMethod.Post, path, JsonContent.Create(value));
}
