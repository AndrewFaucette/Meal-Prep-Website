const API_URL = "https://meal-budget-server.onrender.com";

const response = await fetch(`${API_URL}/api/recipes`);
const result = await response.json();

console.log(result.data);