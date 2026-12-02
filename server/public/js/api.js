const API_URL = "https://meal-budget-server.onrender.com";

async function request(path, options = {}) {
  const headers = {
    ...options.headers
  };

  if (options.body) {
    headers["Content-Type"] = "application/json";
  }

  const response = await fetch(`${API_URL}${path}`, {
    ...options,
    headers
  });

  if (!response.ok) {
    const message = await response.text();
    throw new Error(`API request failed (${response.status}): ${message}`);
  }

  if (response.status === 204) return null;

  return response.json();
}

export function getHealth() {
  return request("/api/health");
}

export function getRecipes(page = 1, limit = 20) {
  return request(`/api/recipes?page=${page}&limit=${limit}`);
}

export function createRecipe(recipe) {
  return request("/api/recipes", {
    method: "POST",
    body: JSON.stringify(recipe)
  });
}

export function getWeeks(page = 1, limit = 20, userId = null) {
  const query = new URLSearchParams({ page, limit });
  if (userId) query.set("userId", userId);
  return request(`/api/weeks?${query}`);
}
