/* CampusBite add-recipe page behavior. */
const apiPromise = import("./api.js").catch(error => {
  console.error("Recipe API unavailable:", error);
  return null;
});

(function () {
  const form = document.getElementById("recipe-form");
  if (!form) return;

  const status = document.getElementById("status");
  const previewEmpty = document.getElementById("preview-empty");
  const previewCard = document.getElementById("preview-card");
  const fields = {
    name: document.getElementById("recipe-name"),
    cost: document.getElementById("cost"),
    description: document.getElementById("description"),
    nutritionalInformation: document.getElementById("nutritionalInformation")
  };
  const preview = {
    name: document.getElementById("preview-name"),
    category: document.getElementById("preview-category"),
    cost: document.getElementById("preview-cost"),
    author: document.getElementById("preview-author"),
    time: document.getElementById("preview-time"),
    description: document.getElementById("preview-description")
  };

  function updatePreview() {
    const hasContent = Object.values(fields).some(field => field.value.trim());
    previewEmpty.hidden = hasContent;
    previewCard.hidden = !hasContent;
    preview.name.textContent = fields.name.value.trim() || "Recipe name";
    preview.category.textContent = "Community";
    preview.cost.textContent = fields.cost.value
      ? "~$" + Number(fields.cost.value).toFixed(2) + " / serving"
      : "~$0 / serving";
    preview.author.textContent = "CampusBite";
    preview.time.textContent = "Recipe";
    preview.description.textContent = fields.description.value.trim()
      || "A short description will appear here.";
  }

  function addIngredient(placeholder) {
    const row = document.createElement("div");
    row.className = "list-row";

    const input = document.createElement("input");
    input.name = "ingredient";
    input.type = "text";
    input.placeholder = placeholder;
    input.required = true;

    const remove = document.createElement("button");
    remove.className = "remove-row";
    remove.type = "button";
    remove.setAttribute("aria-label", "Remove ingredient");
    remove.textContent = "×";

    row.append(input, remove);
    document.getElementById("ingredients").append(row);
  }

  Object.values(fields).forEach(field => field.addEventListener("input", updatePreview));

  document.querySelectorAll('.add-row[data-list="ingredients"]').forEach(button => {
    button.addEventListener("click", () => addIngredient(button.dataset.placeholder));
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
      nutritionalInformation: String(formData.get("nutritionalInformation") || "").trim(),
      description: String(formData.get("description") || "").trim(),
      instructions: "",
      author: "",
      category: "other",
      time: ""
    };

    status.textContent = "Saving to the community recipe database...";
    status.style.color = "var(--green)";
    status.classList.add("show");

    const api = await apiPromise;
    if (!api) {
      status.textContent = "The recipe database is unavailable.";
      status.style.color = "var(--coral)";
      return;
    }

    try {
      await api.createRecipe(recipe);
      localStorage.removeItem("campusBiteDraftRecipe");
      status.textContent = "Saved! Your recipe is ready for the community board ✨";
      form.querySelectorAll(".invalid").forEach(input => input.classList.remove("invalid"));
    } catch (error) {
      status.textContent = "Could not save recipe: " + error.message;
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

  updatePreview();
})();
