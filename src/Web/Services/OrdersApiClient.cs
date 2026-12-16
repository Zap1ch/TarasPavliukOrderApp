using System.Net;
using TarasPavliukOrderApp.Contracts;
using Web.Contracts;

namespace Web.Services;

// Усі запити Web до Api — лише тут. HttpClient з адресою Api:BaseUrl дає AddHttpClient у Program.cs.
// По мережі — спільні з Api DTO (src/Contracts); сторінки працюють з OrderModel.
public sealed class OrdersApiClient(HttpClient http)
{
    // Список замовлень (до 100). Пошук і сортування робить Api — тут лише query-параметри.
    // Api недоступний -> HttpRequestException, його ловить сторінка.
    public async Task<List<OrderModel>> ListAsync(string? search = null, string? sort = null, bool desc = false,
        CancellationToken ct = default)
    {
        var url = "api/v1/orders?pageSize=100";
        if (!string.IsNullOrWhiteSpace(search))
            url += "&search=" + Uri.EscapeDataString(search.Trim());
        if (!string.IsNullOrEmpty(sort))
            url += "&sort=" + sort;
        if (desc)
            url += "&desc=true";

        var page = await http.GetFromJsonAsync<PagedResponse<OrderResponse>>(url, ct);
        return page?.Items.Select(OrderModel.FromResponse).ToList() ?? [];
    }

    // Одне замовлення; 404 -> null ("немає такого", а не виняток).
    public async Task<OrderModel?> FindAsync(string id, CancellationToken ct = default)
    {
        using var response = await http.GetAsync($"api/v1/orders/{id}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        var dto = await response.Content.ReadFromJsonAsync<OrderResponse>(ct);
        return dto is null ? null : OrderModel.FromResponse(dto);
    }

    public Task<ApiResult> CreateAsync(OrderModel model, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Post, "api/v1/orders", model.ToRequest(), ct);

    public Task<ApiResult> UpdateAsync(OrderModel model, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Put, $"api/v1/orders/{model.Id}", model.ToRequest(), ct);

    public Task<ApiResult> DeleteAsync(string id, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Delete, $"api/v1/orders/{id}", null, ct);

    // Зміна статусу: POST /api/v1/orders/{id}/confirm і /cancel, тіла немає
    public Task<ApiResult> ConfirmAsync(string id, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Post, $"api/v1/orders/{id}/confirm", null, ct);

    public Task<ApiResult> CancelAsync(string id, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Post, $"api/v1/orders/{id}/cancel", null, ct);

    // POST/PUT/DELETE і розбір відповіді: успіх, 400, 404, 409, інші коди, Api недоступний.
    private async Task<ApiResult> SendAsync(HttpMethod method, string url, SaveOrderRequest? body, CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url)
            {
                Content = body is null ? null : JsonContent.Create(body)   // DELETE — без тіла
            };
            using var response = await http.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
                return new ApiResult(true);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                // Лаба 13: пояснення беру з ProblemDetails (detail), свій текст — запасний
                var problem = await response.Content.ReadFromJsonAsync<ProblemResponse>(ct);
                return new ApiResult(false, problem?.Detail ?? "Замовлення не знайдено — можливо, його вже видалили.");
            }

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                var problem = await response.Content.ReadFromJsonAsync<ProblemResponse>(ct);
                return new ApiResult(false, "Дані не пройшли перевірку.", problem?.Errors);
            }

            if (response.StatusCode == HttpStatusCode.Conflict)
            {
                var problem = await response.Content.ReadFromJsonAsync<ProblemResponse>(ct);
                return new ApiResult(false, problem?.Detail ?? problem?.Title ?? "Операцію заборонено правилами.");
            }

            return new ApiResult(false, $"Сервер повернув {(int)response.StatusCode}.");
        }
        catch (HttpRequestException)   // Api не запущений або недоступний
        {
            return new ApiResult(false, "Api недоступний. Перевірте, чи запущено src/Api.");
        }
    }
}
