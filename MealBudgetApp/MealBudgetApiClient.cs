using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// HTTP client for the deployed meal-budget API.
/// The client talks to the API; it never connects directly to MongoDB Atlas.
/// </summary>
public sealed class MealBudgetApiClient : IDisposable
{
    public const string DefaultBaseUrl = "https://meal-budget-server.onrender.com/";

    private readonly HttpClient httpClient;
    private readonly bool ownsHttpClient;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public MealBudgetApiClient(string baseUrl = DefaultBaseUrl)
    {
        httpClient = new HttpClient
        {
            BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/")
        };
        ownsHttpClient = true;
    }

    public MealBudgetApiClient(HttpClient httpClient)
    {
        this.httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        if (this.httpClient.BaseAddress is null)
            this.httpClient.BaseAddress = new Uri(DefaultBaseUrl);
    }

    // ---------- Health ----------

    public async Task<bool> IsHealthyAsync(CancellationToken cancellationToken = default)
    {
        ApiHealthResponse response = await SendJsonAsync<ApiHealthResponse>(
            HttpMethod.Get,
            "api/health",
            null,
            cancellationToken);

        return string.Equals(response.Status, "ok", StringComparison.OrdinalIgnoreCase);
    }

    // ---------- Recipes ----------

    public Task<ApiPage<RecipeDto>> GetRecipesAsync(
        int page = 1,
        int limit = 20,
        string? userId = null,
        CancellationToken cancellationToken = default)
    {
        ValidatePage(page, limit);
        string path = $"api/recipes?page={page}&limit={limit}";
        if (!string.IsNullOrWhiteSpace(userId))
            path += $"&userId={Uri.EscapeDataString(userId)}";

        return SendJsonAsync<ApiPage<RecipeDto>>(
            HttpMethod.Get, path, null, cancellationToken);
    }

    public Task<RecipeDto> GetRecipeAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        return SendJsonAsync<RecipeDto>(
            HttpMethod.Get, $"api/recipes/{RequireId(id)}", null, cancellationToken);
    }

    public Task<RecipeDto> CreateRecipeAsync(
        RecipeRequest recipe,
        CancellationToken cancellationToken = default)
    {
        return SendJsonAsync<RecipeDto>(
            HttpMethod.Post, "api/recipes", recipe, cancellationToken);
    }

    public Task<RecipeDto> ReplaceRecipeAsync(
        string id,
        RecipeRequest recipe,
        CancellationToken cancellationToken = default)
    {
        return SendJsonAsync<RecipeDto>(
            HttpMethod.Put, $"api/recipes/{RequireId(id)}", recipe, cancellationToken);
    }

    public Task<RecipeDto> UpdateRecipeAsync(
        string id,
        RecipePatch patch,
        CancellationToken cancellationToken = default)
    {
        return SendJsonAsync<RecipeDto>(
            HttpMethod.Patch, $"api/recipes/{RequireId(id)}", patch, cancellationToken);
    }

    public Task DeleteRecipeAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        return SendNoContentAsync(
            HttpMethod.Delete, $"api/recipes/{RequireId(id)}", cancellationToken);
    }

    // ---------- Weeks ----------

    public Task<ApiPage<WeekDto>> GetWeeksAsync(
        int page = 1,
        int limit = 20,
        string? userId = null,
        CancellationToken cancellationToken = default)
    {
        ValidatePage(page, limit);
        string path = $"api/weeks?page={page}&limit={limit}";
        if (!string.IsNullOrWhiteSpace(userId))
            path += $"&userId={Uri.EscapeDataString(userId)}";

        return SendJsonAsync<ApiPage<WeekDto>>(
            HttpMethod.Get, path, null, cancellationToken);
    }

    public async Task<List<Week>> GetDomainWeeksAsync(
        int page = 1,
        int limit = 20,
        string? userId = null,
        CancellationToken cancellationToken = default)
    {
        ApiPage<WeekDto> response = await GetWeeksAsync(page, limit, userId, cancellationToken);
        return response.Data.Select(ToDomainWeek).ToList();
    }

    public Task<WeekDto> GetWeekAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        return SendJsonAsync<WeekDto>(
            HttpMethod.Get, $"api/weeks/{RequireId(id)}", null, cancellationToken);
    }

    public Task<WeekDto> CreateWeekAsync(
        WeekRequest week,
        CancellationToken cancellationToken = default)
    {
        return SendJsonAsync<WeekDto>(
            HttpMethod.Post, "api/weeks", week, cancellationToken);
    }

    public Task<WeekDto> ReplaceWeekAsync(
        string id,
        WeekRequest week,
        CancellationToken cancellationToken = default)
    {
        return SendJsonAsync<WeekDto>(
            HttpMethod.Put, $"api/weeks/{RequireId(id)}", week, cancellationToken);
    }

    public Task<WeekDto> UpdateWeekAsync(
        string id,
        WeekPatch patch,
        CancellationToken cancellationToken = default)
    {
        return SendJsonAsync<WeekDto>(
            HttpMethod.Patch, $"api/weeks/{RequireId(id)}", patch, cancellationToken);
    }

    public Task DeleteWeekAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        return SendNoContentAsync(
            HttpMethod.Delete, $"api/weeks/{RequireId(id)}", cancellationToken);
    }

    // ---------- Users ----------

    public Task<ApiPage<UserDto>> GetUsersAsync(
        int page = 1,
        int limit = 20,
        CancellationToken cancellationToken = default)
    {
        ValidatePage(page, limit);
        return SendJsonAsync<ApiPage<UserDto>>(
            HttpMethod.Get, $"api/users?page={page}&limit={limit}", null, cancellationToken);
    }

    public Task<UserDto> GetUserAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        return SendJsonAsync<UserDto>(
            HttpMethod.Get, $"api/users/{RequireId(id)}", null, cancellationToken);
    }

    public Task<UserDto> CreateUserAsync(
        UserCreateRequest user,
        CancellationToken cancellationToken = default)
    {
        return SendJsonAsync<UserDto>(
            HttpMethod.Post, "api/users", user, cancellationToken);
    }

    public Task<UserDto> UpdateUserAsync(
        string id,
        UserPatch patch,
        CancellationToken cancellationToken = default)
    {
        return SendJsonAsync<UserDto>(
            HttpMethod.Patch, $"api/users/{RequireId(id)}", patch, cancellationToken);
    }

    public Task DeleteUserAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        return SendNoContentAsync(
            HttpMethod.Delete, $"api/users/{RequireId(id)}", cancellationToken);
    }

    // ---------- Mapping to the existing domain classes ----------

    /// <summary>Converts one API week into the existing Week domain object.</summary>
    public static Week ToDomainWeek(WeekDto dto)
    {
        if (dto.Days is null || dto.Days.Count != 7)
            throw new InvalidOperationException("The API week must contain exactly seven days.");

        Week week = new(dto.Name);
        string[] dayNames = { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" };

        for (int index = 0; index < dayNames.Length; index++)
        {
            WeekDayDto dayDto = dto.Days.FirstOrDefault(
                day => string.Equals(day.Name, dayNames[index], StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidOperationException($"The API week is missing {dayNames[index]}.");

            Day day = week.GetDay(index);
            day.SetBudget((double)dayDto.Planned.Amount);
            day.SetSpent((double)dayDto.Spent.Amount);
            day.SetMeal(
                dayDto.PlannedMeal.Name,
                (double)dayDto.PlannedMeal.Cost,
                dayDto.PlannedMeal.Ingredients,
                dayDto.PlannedMeal.NutritionalInformation);
        }

        week.SetTotalBudget();
        return week;
    }

    public static Meal ToDomainMeal(RecipeDto recipe)
    {
        return new Meal(
            recipe.Name,
            (double)recipe.Cost,
            recipe.Ingredients,
            recipe.NutritionalInformation,
            recipe.Description,
            recipe.Instructions,
            recipe.Author,
            recipe.Category,
            recipe.Time);
    }

    /// <summary>Converts the existing Week object into the API's week request shape.</summary>
    public static WeekRequest FromDomainWeek(Week week, string? userId = null)
    {
        string[] dayNames = { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" };
        List<WeekDayDto> days = new();

        for (int index = 0; index < dayNames.Length; index++)
        {
            Day day = week.GetDay(index);
            Meal meal = day.GetPlannedMeal();
            days.Add(new WeekDayDto
            {
                Name = dayNames[index],
                Planned = new BudgetDto { Amount = (decimal)day.GetPlannedBudget().GetAmount() },
                Spent = new BudgetDto { Amount = (decimal)day.GetSpent().GetAmount() },
                PlannedMeal = new PlannedMealDto
                {
                    Name = meal.GetName(),
                    Cost = (decimal)meal.GetCost(),
                    Ingredients = meal.GetIngredients(),
                    NutritionalInformation = meal.GetNutritionalInformation()
                }
            });
        }

        return new WeekRequest
        {
            Name = week.GetName(),
            Days = days,
            UserId = userId
        };
    }

    // ---------- HTTP helpers ----------

    private async Task<T> SendJsonAsync<T>(
        HttpMethod method,
        string path,
        object? body,
        CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = new(method, path);
        if (body is not null)
            request.Content = JsonContent.Create(body, options: JsonOptions);

        using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);

        T? result = await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken);
        return result ?? throw new InvalidOperationException("The API returned an empty JSON response.");
    }

    private async Task SendNoContentAsync(
        HttpMethod method,
        string path,
        CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = new(method, path);
        using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    private static async Task EnsureSuccessAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode) return;

        string body = await response.Content.ReadAsStringAsync(cancellationToken);
        throw new HttpRequestException(
            $"Meal-budget API returned {(int)response.StatusCode} ({response.StatusCode}): {body}",
            null,
            response.StatusCode);
    }

    private static string RequireId(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("An API document ID is required.", nameof(id));
        return Uri.EscapeDataString(id);
    }

    private static void ValidatePage(int page, int limit)
    {
        if (page < 1) throw new ArgumentOutOfRangeException(nameof(page));
        if (limit < 1 || limit > 100) throw new ArgumentOutOfRangeException(nameof(limit));
    }

    public void Dispose()
    {
        if (ownsHttpClient) httpClient.Dispose();
    }
}

// ---------- JSON response/request types ----------

public sealed class ApiHealthResponse
{
    public string Status { get; set; } = "";
}

public sealed class ApiPage<T>
{
    public List<T> Data { get; set; } = new();
    public int Page { get; set; }
    public int Limit { get; set; }
}

public sealed class RecipeDto
{
    [JsonPropertyName("_id")]
    public string Id { get; set; } = "";

    public string Name { get; set; } = "";
    public decimal Cost { get; set; }
    public string Ingredients { get; set; } = "";
    public string NutritionalInformation { get; set; } = "";
    public string Description { get; set; } = "";
    public string Instructions { get; set; } = "";
    public string Author { get; set; } = "";
    public string Category { get; set; } = "";
    public string Time { get; set; } = "";
    public string? UserId { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public sealed class RecipeRequest
{
    public string Name { get; set; } = "";
    public decimal Cost { get; set; }
    public string Ingredients { get; set; } = "";
    public string NutritionalInformation { get; set; } = "";
    public string Description { get; set; } = "";
    public string Instructions { get; set; } = "";
    public string Author { get; set; } = "";
    public string Category { get; set; } = "other";
    public string Time { get; set; } = "";
    public string? UserId { get; set; }
}

public sealed class RecipePatch
{
    public string? Name { get; set; }
    public decimal? Cost { get; set; }
    public string? Ingredients { get; set; }
    public string? NutritionalInformation { get; set; }
    public string? Description { get; set; }
    public string? Instructions { get; set; }
    public string? Author { get; set; }
    public string? Category { get; set; }
    public string? Time { get; set; }
    public string? UserId { get; set; }
}

public sealed class WeekDto
{
    [JsonPropertyName("_id")]
    public string Id { get; set; } = "";

    public string Name { get; set; } = "";
    public bool PlanComplete { get; set; }
    public string? UserId { get; set; }
    public List<WeekDayDto> Days { get; set; } = new();
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public sealed class WeekRequest
{
    public string Name { get; set; } = "";
    public bool PlanComplete { get; set; }
    public string? UserId { get; set; }
    public List<WeekDayDto> Days { get; set; } = new();
}

public sealed class WeekPatch
{
    public string? Name { get; set; }
    public bool? PlanComplete { get; set; }
    public string? UserId { get; set; }
    public List<WeekDayDto>? Days { get; set; }
}

public sealed class WeekDayDto
{
    public string Name { get; set; } = "";
    public BudgetDto Planned { get; set; } = new();
    public BudgetDto Spent { get; set; } = new();
    public PlannedMealDto PlannedMeal { get; set; } = new();
}

public sealed class BudgetDto
{
    public decimal Amount { get; set; }
}

public sealed class PlannedMealDto
{
    public string Name { get; set; } = "";
    public decimal Cost { get; set; }
    public string Ingredients { get; set; } = "";
    public string NutritionalInformation { get; set; } = "";
}

public sealed class UserDto
{
    [JsonPropertyName("_id")]
    public string Id { get; set; } = "";

    public string Username { get; set; } = "";
    public string Email { get; set; } = "";
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public sealed class UserCreateRequest
{
    public string Username { get; set; } = "";
    public string Email { get; set; } = "";
    public string Password { get; set; } = "";
}

public sealed class UserPatch
{
    public string? Username { get; set; }
    public string? Email { get; set; }
    public string? Password { get; set; }
}
