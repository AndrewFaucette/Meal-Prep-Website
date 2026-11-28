VITE_API_URL='https://meal-budget-server.onrender.com'

const API_URL = import.meta.env.VITE_API_URL;

const response = await fetch(`${API_URL}/api/recipes`);
const result = await response.json();

console.log(result.data);