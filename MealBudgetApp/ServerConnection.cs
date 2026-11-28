using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;

public static class ServerConnection
{
    private const string ApiUrl = "https://meal-budget-server.onrender.com";
    private static readonly HttpClient Client = new();

    public static async Task<List<Recipe>> GetRecipesAsync()
    {
        RecipeResponse response =
            await Client.GetFromJsonAsync<RecipeResponse>($"{ApiUrl}/api/recipes")
            ?? throw new InvalidOperationException("The recipes API returned no data.");

        return response.Data;
    }
}

public class RecipeResponse
{
    public List<Recipe> Data { get; set; } = new();
    public int Page { get; set; }
    public int Limit { get; set; }
}

public class Recipe
{
    public string Name { get; set; } = "";
    public decimal Cost { get; set; }
    public string Ingredients { get; set; } = "";
    public string NutritionalInformation { get; set; } = "";
}