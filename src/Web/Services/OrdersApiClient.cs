using System.Net;
using System.Net.Http.Json;
using Web.Contracts;

namespace Web.Services;

// Усі запити Web до Api — лише тут. HttpClient з адресою Api:BaseUrl дає AddHttpClient у Program.cs.
public sealed class OrdersApiClient(HttpClient http)
{
    // Список замовлень (до 100). Пошук і сортування робить Api — тут лише query-параметри.
    // Api недоступний -> HttpRequestException, його ловить сторінка.
    public async Task<List<OrderModel>> ListAsync(string? search = null, string? sort = null, bool desc = false,
        CancellationToken ct = default)
    {
        var url = "api/orders?pageSize=100";
        if (!string.IsNullOrWhiteSpace(search))
            url += "&search=" + Uri.EscapeDataString(search.Trim());
        if (!string.IsNullOrEmpty(sort))
            url += "&sort=" + sort;
        if (desc)
            url += "&desc=true";

        var page = await http.GetFromJsonAsync<PagedResult<OrderModel>>(url, ct);
        return page?.Items ?? [];
    }

    // Одне замовлення; 404 -> null ("немає такого", а не виняток).
    public async Task<OrderModel?> FindAsync(string id, CancellationToken ct = default)
    {
        using var response = await http.GetAsync($"api/orders/{id}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<OrderModel>(ct);
    }

    public Task<ApiResult> CreateAsync(OrderModel model, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Post, "api/orders", model, ct);

    public Task<ApiResult> UpdateAsync(OrderModel model, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Put, $"api/orders/{model.Id}", model, ct);

    public Task<ApiResult> DeleteAsync(string id, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Delete, $"api/orders/{id}", null, ct);

    // POST/PUT/DELETE і розбір відповіді: успіх, 400, 404, 409, інші коди, Api недоступний.
    private async Task<ApiResult> SendAsync(HttpMethod method, string url, OrderModel? model, CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url)
            {
                Content = model is null ? null : JsonContent.Create(model)   // DELETE — без тіла
            };
            using var response = await http.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
                return new ApiResult(true);

            if (response.StatusCode == HttpStatusCode.NotFound)
                return new ApiResult(false, "Замовлення не знайдено — можливо, його вже видалили.");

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