/* Replace only the existing bottom <script> block in recipes.html with:
 * <script type="module" src="/js/recipes-api.js"></script>
 */
import { createRecipe, getRecipes } from "./api.js";

(function () {
  const search = document.getElementById("search");
  const recipeGrid = document.getElementById("recipeGrid");
  const filters = [...document.querySelectorAll(".filter")];
  const empty = document.getElementById("empty");
  const shareForm = document.getElementById("shareForm");
  const formMessage = document.getElementById("formMessage");
  let activeFilter = "all";

  function escapeHTML(value) {
    return String(value ?? "").replace(/[&<>'"]/g, character => ({
      "&": "&amp;",
      "<": "&lt;",
      ">": "&gt;",
      "'": "&#39;",
      '"': "&quot;"
    }[character]));
  }

  function categoryLabel(category) {
    return ({
      quick: "Quick",
      budget: "Budget-friendly",
      vegetarian: "Vegetarian",
      other: "Community"
    }[String(category || "other").toLowerCase()] || "Community");
  }

  function categoryValue(category) {
    const value = String(category || "other").toLowerCase();
    return ["quick", "budget", "vegetarian"].includes(value) ? value : "other";
  }

  function emojiForCategory(category) {
    return ({ quick: "🍜", budget: "🥔", vegetarian: "🥗" }[category]) || "🍽️";
  }

  function searchableText(recipe) {
    return [
      recipe.name,
      recipe.description,
      recipe.ingredients,
      recipe.instructions,
      recipe.author,
      recipe.category,
      recipe.time
    ].join(" ").toLowerCase();
  }

  function createRecipeCard(recipe) {
    const category = categoryValue(recipe.category);
    const cost = Number(recipe.cost);
    const costText = Number.isFinite(cost) && cost > 0
      ? `~$${cost.toFixed(2)} / serving`
      : "Community recipe";
    const card = document.createElement("article");
    card.className = "recipe-card";
    card.dataset.category = category;
    card.dataset.search = searchableText(recipe);
    card.dataset.databaseRecipe = "true";
    card.innerHTML = `
      <div class="recipe-top">
        <span class="food-emoji">${emojiForCategory(category)}</span>
        <button class="heart" aria-label="Save ${escapeHTML(recipe.name)}">♡</button>
      </div>
      <h3>${escapeHTML(recipe.name || "Untitled recipe")}</h3>
      <p>${escapeHTML(recipe.description || "A recipe shared by the CampusBite community.")}</p>
      <div class="recipe-meta">
        <span class="tag">${escapeHTML(categoryLabel(category))}</span>
        <span class="tag budget">${escapeHTML(costText)}</span>
      </div>
      <div class="recipe-footer">
        <span>by ${escapeHTML(recipe.author || "CampusBite student")} · Community</span>
        <span>${escapeHTML(recipe.time || "Ready when you are")}</span>
      </div>`;
    return card;
  }

  function visibleCards() {
    const query = search.value.toLowerCase().trim();
    let visible = 0;

    recipeGrid.querySelectorAll(".recipe-card").forEach(card => {
      const matchesSearch = (card.dataset.search || "").includes(query);
      const matchesFilter = activeFilter === "all"
        || (card.dataset.category || "").split(" ").includes(activeFilter);
      const show = matchesSearch && matchesFilter;
      card.style.display = show ? "flex" : "none";
      if (show) visible += 1;
    });

    empty.classList.toggle("show", visible === 0);
  }

  async function loadDatabaseRecipes() {
    recipeGrid.querySelectorAll('[data-database-recipe="true"]').forEach(card => card.remove());

    try {
      const recipes = await getRecipes();
      recipes.reverse().forEach(recipe => recipeGrid.prepend(createRecipeCard(recipe)));
      visibleCards();
    } catch (error) {
      empty.textContent = `Could not load community recipes: ${error.message}`;
      empty.classList.add("show");
    }
  }

  search.addEventListener("input", visibleCards);

  filters.forEach(filter => filter.addEventListener("click", () => {
    filters.forEach(item => item.classList.remove("active"));
    filter.classList.add("active");
    activeFilter = filter.dataset.filter;
    visibleCards();
  }));

  document.addEventListener("click", event => {
    if (event.target.matches(".heart")) {
      event.target.textContent = event.target.textContent === "♡" ? "♥" : "♡";
    }
  });

  shareForm.addEventListener("submit", async event => {
    event.preventDefault();
    formMessage.textContent = "Saving to the community recipe database...";
    formMessage.classList.add("show");

    const recipe = {
      name: document.getElementById("recipeName").value.trim(),
      author: document.getElementById("recipeAuthor").value.trim(),
      category: categoryValue(document.getElementById("recipeCategory").value),
      time: document.getElementById("recipeTime").value.trim(),
      description: document.getElementById("recipeDescription").value.trim(),
      cost: 0,
      ingredients: "",
      nutritionalInformation: "",
      instructions: ""
    };

    try {
      const savedRecipe = await createRecipe(recipe);
      recipeGrid.prepend(createRecipeCard(savedRecipe));
      event.target.reset();
      formMessage.textContent = "Posted! Your recipe is now on the community board ✨";
      visibleCards();
    } catch (error) {
      formMessage.textContent = `Could not post recipe: ${error.message}`;
    }
  });

  visibleCards();
  loadDatabaseRecipes();
})();
