import { createRecipe, getHealth, getRecipes } from "./api.js";

const healthStatus = document.querySelector("#health-status");
const recipeList = document.querySelector("#recipe-list");
const recipeError = document.querySelector("#recipe-error");
const recipeForm = document.querySelector("#recipe-form");
const formMessage = document.querySelector("#form-message");

async function showHealth() {
  try {
    const result = await getHealth();
    healthStatus.textContent = result.status === "ok"
      ? "API and database are connected."
      : "API responded, but health status was unexpected.";
  } catch (error) {
    healthStatus.textContent = `API connection failed: ${error.message}`;
  }
}

async function showRecipes() {
  recipeError.hidden = true;
  recipeList.replaceChildren();

  try {
    const result = await getRecipes();

    if (result.data.length === 0) {
      recipeList.innerHTML = "<li>No recipes found.</li>";
      return;
    }

    for (const recipe of result.data) {
      const item = document.createElement("li");
      item.textContent = `${recipe.name} — $${recipe.cost}`;
      recipeList.append(item);
    }
  } catch (error) {
    recipeError.hidden = false;
    recipeError.textContent = error.message;
  }
}

recipeForm.addEventListener("submit", async event => {
  event.preventDefault();
  formMessage.textContent = "Saving...";

  const formData = new FormData(recipeForm);
  const recipe = {
    name: formData.get("name"),
    cost: Number(formData.get("cost")),
    ingredients: formData.get("ingredients"),
    nutritionalInformation: formData.get("nutritionalInformation"),
    category: formData.get("category")
  };

  try {
    await createRecipe(recipe);
    formMessage.textContent = "Recipe saved.";
    recipeForm.reset();
    await showRecipes();
  } catch (error) {
    formMessage.textContent = `Could not save recipe: ${error.message}`;
  }
});

document.querySelector("#load-recipes").addEventListener("click", showRecipes);

showHealth();
showRecipes();
