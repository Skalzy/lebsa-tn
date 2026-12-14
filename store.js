/* ============================================================
   lebsa.tn — shop page: product grid, filters, cart drawer
   ============================================================ */

const grid = document.getElementById('productsGrid');
const filtersBar = document.getElementById('filters');
const pieceCount = document.getElementById('pieceCount');
const cartBtn = document.getElementById('cartBtn');
const cartCount = document.getElementById('cartCount');
const cartOverlay = document.getElementById('cartOverlay');
const cartDrawer = document.getElementById('cartDrawer');
const cartList = document.getElementById('cartList');
const cartEmpty = document.getElementById('cartEmpty');
const cartFooter = document.getElementById('cartFooter');
const cartSubtotal = document.getElementById('cartSubtotal');
const cartNote = document.getElementById('cartNote');
const checkoutLink = document.getElementById('checkoutLink');
const toast = document.getElementById('toast');

let activeCategory = 'All';
const chosenSize = new Map(); // product id -> selected size

/* ---------- Products ---------- */

const stockOf = (product, size) => product.stock[size] || 0;

// Prefer the second size (usually M) if it is in stock, else the first size that is.
function defaultSize(product) {
  const available = product.sizes.filter(size => stockOf(product, size) > 0);
  if (available.length === 0) return product.sizes[0];
  const preferred = product.sizes[Math.min(1, product.sizes.length - 1)];
  return available.includes(preferred) ? preferred : available[0];
}

function productCard(product, index) {
  const card = el('article', 'product-card');
  card.style.setProperty('--i', index);

  const soldOut = product.sizes.every(size => stockOf(product, size) === 0);
  if (soldOut) card.classList.add('is-sold-out');

  const media = el('div', 'product-media');
  media.append(productImage(product, 'product-img'));
  if (soldOut) media.append(el('span', 'product-tag', 'Sold out'));
  else if (product.tag) media.append(el('span', 'product-tag', product.tag));

  const info = el('div', 'product-info');
  info.append(el('h3', 'product-name', product.name), el('p', 'product-sub', product.sub));

  if (!chosenSize.has(product.id)) chosenSize.set(product.id, defaultSize(product));

  const footer = el('div', 'product-footer');
  const addBtn = el('button', 'add-btn', 'Add to cart');
  addBtn.type = 'button';
  const note = el('p', 'stock-note');

  // Button and "only N left" note follow the size that is selected.
  function refreshStock() {
    const left = stockOf(product, chosenSize.get(product.id));
    addBtn.disabled = left === 0;
    addBtn.textContent = left === 0 ? 'Sold out' : 'Add to cart';
    addBtn.classList.remove('added');
    note.textContent = left > 0 && left <= 3 ? `Only ${left} left` : '';
  }

  const sizes = el('div', 'sizes');
  if (product.sizes.length > 1) {
    sizes.setAttribute('role', 'group');
    sizes.setAttribute('aria-label', `Size for ${product.name}`);
    for (const size of product.sizes) {
      const chip = el('button', 'size-chip', size);
      chip.type = 'button';
      chip.setAttribute('aria-pressed', String(chosenSize.get(product.id) === size));
      if (stockOf(product, size) === 0) {
        chip.disabled = true;
        chip.title = 'Sold out';
      }
      chip.addEventListener('click', () => {
        chosenSize.set(product.id, size);
        for (const other of sizes.children) {
          other.setAttribute('aria-pressed', String(other === chip));
        }
        refreshStock();
      });
      sizes.append(chip);
    }
  } else {
    sizes.append(el('span', 'size-single', product.sizes[0]));
  }

  addBtn.addEventListener('click', () => addToCart(product, addBtn, refreshStock));
  footer.append(el('span', 'product-price', money(product.price)), addBtn);

  refreshStock();
  info.append(sizes, note, footer);
  card.append(media, info);
  return card;
}

function renderProducts() {
  const list = activeCategory === 'All'
    ? PRODUCTS
    : PRODUCTS.filter(p => p.category === activeCategory);
  grid.replaceChildren(...list.map(productCard));
  pieceCount.textContent = `${list.length} ${list.length === 1 ? 'piece' : 'pieces'}`;
}

function renderFilters() {
  for (const category of CATEGORIES) {
    const chip = el('button', 'filter-chip', category);
    chip.type = 'button';
    chip.setAttribute('aria-pressed', String(category === activeCategory));
    chip.addEventListener('click', () => {
      activeCategory = category;
      for (const other of filtersBar.children) {
        other.setAttribute('aria-pressed', String(other === chip));
      }
      renderProducts();
    });
    filtersBar.append(chip);
  }
}

/* ---------- Cart ---------- */

function addToCart(product, button, refreshStock) {
  const size = chosenSize.get(product.id);
  if (!Cart.add(product.id, size)) {
    const label = product.sizes.length > 1 ? `${product.name} (${size})` : product.name;
    showToast(`You already have all the available ${label} in your cart`);
    return;
  }
  renderCart();

  cartCount.classList.remove('bump');
  void cartCount.offsetWidth; // restart the animation
  cartCount.classList.add('bump');

  button.textContent = 'Added ✓';
  button.classList.add('added');
  clearTimeout(button.resetTimer);
  button.resetTimer = setTimeout(refreshStock, 1200);

  showToast(`${product.name} added to your cart`);
}

function cartLine(line) {
  const product = productById(line.id);
  const item = el('li', 'cart-line');

  const info = el('div', 'cart-line-info');
  info.append(
    el('div', 'cart-line-name', product.name),
    el('div', 'cart-line-meta', `${line.size} · ${money(product.price)}`)
  );

  const actions = el('div', 'cart-line-actions');
  const qty = el('div', 'qty');
  const minus = el('button', 'qty-btn', '−');
  const plus = el('button', 'qty-btn', '+');
  minus.type = plus.type = 'button';
  minus.setAttribute('aria-label', `One less ${product.name}`);
  plus.setAttribute('aria-label', `One more ${product.name}`);
  if (line.qty >= Cart.stockLeft(line.id, line.size)) {
    plus.disabled = true;
    plus.title = 'No more in stock';
  }
  minus.addEventListener('click', () => { Cart.setQty(line.id, line.size, line.qty - 1); renderCart(); });
  plus.addEventListener('click', () => { Cart.setQty(line.id, line.size, line.qty + 1); renderCart(); });
  qty.append(minus, el('span', 'qty-value', String(line.qty)), plus);

  const removeBtn = el('button', 'remove-btn', 'Remove');
  removeBtn.type = 'button';
  removeBtn.addEventListener('click', () => { Cart.remove(line.id, line.size); renderCart(); });

  actions.append(qty, removeBtn);
  info.append(actions);

  // Name on the left, photo on its right.
  item.append(info, productImage(product, 'cart-line-img'));
  return item;
}

function renderCart() {
  const lines = Cart.read();
  const subtotal = Cart.subtotal();
  const isEmpty = lines.length === 0;

  cartCount.textContent = String(Cart.count());
  cartList.replaceChildren(...lines.map(cartLine));
  cartEmpty.hidden = !isEmpty;
  cartList.hidden = isEmpty;
  cartFooter.hidden = isEmpty;
  cartSubtotal.textContent = money(subtotal);
  checkoutLink.href = 'checkout.html' + Cart.toHash();

  const missing = SHOP.freeDeliveryFrom - subtotal;
  cartNote.textContent = missing > 0
    ? `Add ${money(missing)} more for free delivery.`
    : 'You get free delivery on this order.';
}

function openCart() {
  renderCart();
  cartOverlay.classList.add('open');
  cartDrawer.classList.add('open');
  cartDrawer.setAttribute('aria-hidden', 'false');
  document.body.classList.add('no-scroll');
  document.getElementById('cartClose').focus();
}

function closeCart() {
  cartOverlay.classList.remove('open');
  cartDrawer.classList.remove('open');
  cartDrawer.setAttribute('aria-hidden', 'true');
  document.body.classList.remove('no-scroll');
}

let toastTimer;
function showToast(message) {
  toast.textContent = message;
  toast.classList.add('show');
  clearTimeout(toastTimer);
  toastTimer = setTimeout(() => toast.classList.remove('show'), 2200);
}

/* ---------- Start ---------- */

// Coming back from a finished order: start with an empty cart.
if (location.hash === '#ordered') {
  Cart.clear();
  history.replaceState(null, '', location.pathname);
}

cartBtn.addEventListener('click', openCart);
cartOverlay.addEventListener('click', closeCart);
document.getElementById('cartClose').addEventListener('click', closeCart);
document.getElementById('cartKeepShopping').addEventListener('click', closeCart);
document.addEventListener('keydown', event => { if (event.key === 'Escape') closeCart(); });
// Refresh the counter when navigating back to this page.
window.addEventListener('pageshow', () => { if (PRODUCTS.length) renderCart(); });

async function start() {
  try {
    await loadProducts();
  } catch (error) {
    pieceCount.textContent = '';
    grid.replaceChildren(el('p', 'load-error',
      'The shop could not load its products. Start the server with "dotnet run --project LebsaWeb" and open http://localhost:8000/lebsa.tn'));
    return;
  }
  renderFilters();
  renderProducts();
  renderCart();
}

start();
