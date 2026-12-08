/* CampusBite API helper.
 * The Express server exposes recipes under /api/recipes.
 * This is the deployed database/API server used by the CampusBite frontend.
 */
const API_URL = "https://meal-budget-server.onrender.com";

export async function apiRequest(endpoint, options) {
  const requestOptions = options || {};
  const response = await fetch(`${API_URL}${endpoint}`, {
    ...requestOptions,
    headers: {
      Accept: "application/json",
      ...(requestOptions.body ? { "Content-Type": "application/json" } : {}),
      ...(requestOptions.headers || {})
    }
  });

  const contentType = response.headers.get("content-type") || "";
  const body = contentType.includes("application/json")
    ? await response.json()
    : await response.text();

  if (!response.ok) {
    const message = typeof body === "object" && body !== null
      ? body.error || body.message
      : body;
    throw new Error(message || `Request failed with status ${response.status}.`);
  }

  return body;
}

export async function getHealth() {
  return apiRequest("/api/health");
}

export async function createRecipe(recipe) {
  return apiRequest("/api/recipes", {
    method: "POST",
    body: JSON.stringify(recipe)
  });
}

export async function getRecipes() {
  const result = await apiRequest("/api/recipes?page=1&limit=100");
  return Array.isArray(result) ? result : result.data || [];
}

export async function searchRecipes(searchText, category) {
  const query = String(searchText || "").trim().toLowerCase();
  const selectedCategory = String(category || "all").toLowerCase();
  const recipes = await getRecipes();

  return recipes.filter(recipe => {
    const searchableText = [
      recipe.name,
      recipe.description,
      recipe.ingredients,
      recipe.instructions,
      recipe.author,
      recipe.category,
      recipe.time
    ].join(" ").toLowerCase();

    const matchesText = !query || searchableText.includes(query);
    const matchesCategory = selectedCategory === "all"
      || String(recipe.category || "other").toLowerCase() === selectedCategory;

    return matchesText && matchesCategory;
  });
}

// Keeps the helper easy to inspect from the browser console.
window.CampusBiteApi = { apiRequest, getHealth, createRecipe, getRecipes, searchRecipes };
