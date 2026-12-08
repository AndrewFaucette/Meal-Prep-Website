/* Replace only the existing bottom <script> block in add-recipe.html with:
 * <script type="module" src="/js/add-recipe-api.js"></script>
 */
import { createRecipe } from "./api.js";

(function () {
  const form = document.getElementById("recipe-form");
  if (!form) return;

  const status = document.getElementById("status");
  const previewEmpty = document.getElementById("preview-empty");
  const previewCard = document.getElementById("preview-card");
  const fields = {
    name: document.getElementById("recipe-name"),
    author: document.getElementById("author"),
    category: document.getElementById("category"),
    cost: document.getElementById("cost"),
    time: document.getElementById("time"),
    description: document.getElementById("description")
  };
  const preview = {
    name: document.getElementById("preview-name"),
    author: document.getElementById("preview-author"),
    category: document.getElementById("preview-category"),
    cost: document.getElementById("preview-cost"),
    time: document.getElementById("preview-time"),
    description: document.getElementById("preview-description")
  };

  function updatePreview() {
    const hasContent = Object.values(fields).some(field => field.value.trim());
    previewEmpty.hidden = hasContent;
    previewCard.hidden = !hasContent;
    preview.name.textContent = fields.name.value.trim() || "Recipe name";
    preview.author.textContent = fields.author.value.trim() || "you";
    preview.category.textContent = fields.category.value || "Category";
    preview.cost.textContent = fields.cost.value
      ? `~$${Number(fields.cost.value).toFixed(2)} / serving`
      : "~$0 / serving";
    preview.time.textContent = fields.time.value.trim() || "15 min";
    preview.description.textContent = fields.description.value.trim()
      || "A short description will appear here.";
  }

  function categoryForApi(value) {
    const category = String(value || "").toLowerCase();
    if (category === "quick") return "quick";
    if (category === "budget-friendly") return "budget";
    if (category === "vegetarian") return "vegetarian";
    return "other";
  }

  function addRow(listId, placeholder) {
    const row = document.createElement("div");
    row.className = "list-row";

    const input = document.createElement("input");
    input.name = listId === "ingredients" ? "ingredient" : "step";
    input.type = "text";
    input.placeholder = placeholder;
    input.required = true;

    const remove = document.createElement("button");
    remove.className = "remove-row";
    remove.type = "button";
    remove.setAttribute("aria-label", `Remove ${listId === "ingredients" ? "ingredient" : "step"}`);
    remove.textContent = "×";

    row.append(input, remove);
    document.getElementById(listId).append(row);
  }

  Object.values(fields).forEach(field => field.addEventListener("input", updatePreview));

  document.querySelectorAll(".add-row").forEach(button => {
    button.addEventListener("click", () => {
      addRow(button.dataset.list, button.dataset.placeholder);
    });
  });

  document.addEventListener("click", event => {
    if (!event.target.matches(".remove-row")) return;

    const list = event.target.closest("fieldset");
    const rows = list ? list.querySelectorAll(".list-row") : [];
    if (rows.length > 1) event.target.closest(".list-row").remove();
  });

  form.addEventListener("submit", async event => {
    event.preventDefault();

    let valid = true;
    form.querySelectorAll("[required]").forEach(input => {
      const empty = !input.value.trim();
      input.classList.toggle("invalid", empty);
      if (empty) valid = false;
    });

    if (!valid) {
      form.querySelector(".invalid")?.focus();
      status.textContent = "Please complete the highlighted fields.";
      status.style.color = "var(--coral)";
      status.classList.add("show");
      return;
    }

    const formData = new FormData(form);
    const recipe = {
      name: String(formData.get("name") || "").trim(),
      cost: Number(formData.get("cost")),
      ingredients: [...form.querySelectorAll('[name="ingredient"]')]
        .map(input => input.value.trim())
        .filter(Boolean)
        .join("\n"),
      nutritionalInformation: "",
      description: String(formData.get("description") || "").trim(),
      instructions: [...form.querySelectorAll('[name="step"]')]
        .map(input => input.value.trim())
        .filter(Boolean)
        .join("\n"),
      author: String(formData.get("author") || "").trim(),
      category: categoryForApi(formData.get("category")),
      time: String(formData.get("time") || "").trim()
    };

    status.textContent = "Saving to the community recipe database...";
    status.style.color = "var(--green)";
    status.classList.add("show");

    try {
      await createRecipe(recipe);
      localStorage.removeItem("campusBiteDraftRecipe");
      status.textContent = "Saved! Your recipe is ready for the community board ✨";
      form.querySelectorAll(".invalid").forEach(input => input.classList.remove("invalid"));
    } catch (error) {
      status.textContent = `Could not save recipe: ${error.message}`;
      status.style.color = "var(--coral)";
    }
  });

  form.addEventListener("reset", () => {
    window.setTimeout(() => {
      form.querySelectorAll(".invalid").forEach(input => input.classList.remove("invalid"));
      status.classList.remove("show");
      updatePreview();
    }, 0);
  });

  const saved = localStorage.getItem("campusBiteDraftRecipe");
  if (saved) {
    try {
      const data = JSON.parse(saved);
      Object.entries(fields).forEach(([key, field]) => {
        if (data[key] !== undefined) field.value = data[key];
      });
    } catch {
      localStorage.removeItem("campusBiteDraftRecipe");
    }
  }

  updatePreview();
})();
