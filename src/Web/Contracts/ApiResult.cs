namespace Web.Contracts;

// Результат запису (POST/PUT): вдалося чи ні, повідомлення для людини, помилки полів з 400.
public sealed record ApiResult(bool Ok, string? Message = null, Dictionary<string, string[]>? Errors = null);

// Тіло помилки від Api (ProblemDetails / ValidationProblem): title, detail, errors.
public sealed record ProblemResponse(string? Title, string? Detail, Dictionary<string, string[]>? Errors);

// Відповідь списку з Api: { items, total }.
public sealed record PagedResult<T>(List<T> Items, int Total);