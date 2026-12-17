const state = {
  products: [],
  category: "All",
  cart: new Map(), // productId -> { product, quantity }
};

const money = (value) => `₹${Number(value).toLocaleString("en-IN")}`;
const el = (id) => document.getElementById(id);

async function loadProducts() {
  const response = await fetch("/api/products");
  state.products = await response.json();
  renderFilters();
  renderProducts();
}

function renderFilters() {
  const categories = ["All", ...new Set(state.products.map((p) => p.category))];
  el("filters").innerHTML = "";
  for (const category of categories) {
    const button = document.createElement("button");
    button.textContent = category;
    button.className = category === state.category ? "active" : "";
    button.onclick = () => {
      state.category = category;
      renderFilters();
      renderProducts();
    };
    el("filters").appendChild(button);
  }
}

function renderProducts() {
  const visible = state.products.filter((p) => state.category === "All" || p.category === state.category);
  el("products").innerHTML = "";

  for (const product of visible) {
    const card = document.createElement("article");
    card.className = "product-card";
    card.innerHTML = `
      <div class="emoji">${product.emoji}</div>
      <h3>${product.name}</h3>
      <p>${product.description}</p>
      <div class="row">
        <span class="price">${money(product.price)}</span>
        <button type="button">Add</button>
      </div>`;
    card.querySelector("button").onclick = () => addToCart(product);
    el("products").appendChild(card);
  }
}

function addToCart(product) {
  const entry = state.cart.get(product.id) ?? { product, quantity: 0 };
  entry.quantity = Math.min(entry.quantity + 1, 50);
  state.cart.set(product.id, entry);
  renderCart();
}

function changeQuantity(productId, delta) {
  const entry = state.cart.get(productId);
  if (!entry) return;
  entry.quantity += delta;
  if (entry.quantity < 1) {
    state.cart.delete(productId);
  }
  renderCart();
}

function renderCart() {
  const list = el("cart-items");
  list.innerHTML = "";
  let total = 0;
  let count = 0;

  for (const { product, quantity } of state.cart.values()) {
    total += product.price * quantity;
    count += quantity;

    const item = document.createElement("li");
    item.innerHTML = `
      <span>${product.emoji} ${product.name}</span>
      <span class="qty">
        <button type="button" data-delta="-1">−</button>
        ${quantity}
        <button type="button" data-delta="1">+</button>
      </span>`;
    item.querySelectorAll("button").forEach((btn) =>
      btn.addEventListener("click", () => changeQuantity(product.id, Number(btn.dataset.delta))));
    list.appendChild(item);
  }

  if (state.cart.size === 0) {
    list.innerHTML = `<li class="muted">Your cart is empty.</li>`;
  }

  el("cart-total").textContent = money(total);
  el("cart-count").textContent = `🛒 ${count}`;
}

function setMessage(text, type) {
  const message = el("message");
  message.textContent = text;
  message.className = `message ${type}`;
}

el("checkout-form").addEventListener("submit", async (event) => {
  event.preventDefault();
  if (state.cart.size === 0) {
    setMessage("Add something tasty to your cart first.", "error");
    return;
  }

  const payload = {
    customerName: el("customer-name").value,
    phone: el("customer-phone").value,
    items: [...state.cart.values()].map(({ product, quantity }) => ({ productId: product.id, quantity })),
  };

  el("place-order").disabled = true;
  try {
    const response = await fetch("/api/orders", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(payload),
    });
    const body = await response.json();

    if (!response.ok) {
      setMessage(body.error ?? "Could not place order.", "error");
      return;
    }

    setMessage(`Thank you! Order #${body.id} placed. Total ${money(body.total)}.`, "success");
    state.cart.clear();
    el("checkout-form").reset();
    renderCart();
  } catch {
    setMessage("Network error. Please try again.", "error");
  } finally {
    el("place-order").disabled = false;
  }
});

renderCart();
loadProducts().catch(() => {
  el("products").innerHTML = `<p class="muted">Could not load products. Is the API running?</p>`;
});
