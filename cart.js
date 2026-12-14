/* ============================================================
   lebsa.tn — cart storage, shared by store.html and checkout.html
   The cart is saved in the browser so it survives page changes.
   ============================================================ */

const Cart = (() => {
  const KEY = 'lebsa_cart';
  const MAX_QTY = 20;
  let memory = [];

  // How many of this product + size can still be bought (limited by stock).
  function stockLeft(id, size) {
    const product = productById(id);
    return product ? Math.min(MAX_QTY, product.stock[size] || 0) : 0;
  }

  // Keep only lines that match a real product, a real size and a sane quantity,
  // and never more than what is in stock.
  function clean(list) {
    if (!Array.isArray(list)) return [];
    const out = [];
    for (const line of list) {
      if (!line) continue;
      const product = productById(line.id);
      const qty = Math.floor(Number(line.qty));
      if (!product || !product.sizes.includes(line.size) || !(qty >= 1)) continue;
      const limit = stockLeft(product.id, line.size);
      if (limit < 1) continue;
      out.push({ id: product.id, size: line.size, qty: Math.min(qty, limit) });
    }
    return out;
  }

  function read() {
    try {
      memory = clean(JSON.parse(localStorage.getItem(KEY) || '[]'));
    } catch (e) {
      /* storage unavailable: keep the in-memory cart */
    }
    return memory.map(line => ({ ...line }));
  }

  function write(list) {
    memory = clean(list);
    try {
      localStorage.setItem(KEY, JSON.stringify(memory));
    } catch (e) {
      /* storage unavailable: the cart lives in memory for this page */
    }
  }

  // Returns false when there is no more stock to add.
  function add(id, size) {
    const list = read();
    const line = list.find(l => l.id === id && l.size === size);
    if ((line ? line.qty : 0) >= stockLeft(id, size)) return false;
    if (line) line.qty += 1;
    else list.push({ id, size, qty: 1 });
    write(list);
    return true;
  }

  function setQty(id, size, qty) {
    const list = read();
    const index = list.findIndex(l => l.id === id && l.size === size);
    if (index === -1) return;
    if (qty <= 0) list.splice(index, 1);
    else list[index].qty = Math.min(qty, stockLeft(id, size));
    write(list);
  }

  const remove = (id, size) => setQty(id, size, 0);
  const clear = () => write([]);
  const count = () => read().reduce((sum, l) => sum + l.qty, 0);
  const subtotal = () => read().reduce((sum, l) => sum + productById(l.id).price * l.qty, 0);

  function delivery(amount) {
    if (amount === 0 || amount >= SHOP.freeDeliveryFrom) return 0;
    return SHOP.deliveryFee;
  }

  // The cart is also passed in the checkout link, for browsers that
  // do not share saved data between local files.
  const toHash = () => '#cart=' + encodeURIComponent(JSON.stringify(read()));

  function loadFromHash(hash) {
    if (!hash.startsWith('#cart=')) return;
    try {
      write(JSON.parse(decodeURIComponent(hash.slice(6))));
    } catch (e) {
      /* unreadable link: ignore it */
    }
  }

  return { read, add, setQty, remove, clear, count, subtotal, delivery, toHash, loadFromHash, stockLeft };
})();

// Small DOM helper used by both pages.
function el(tag, className, text) {
  const node = document.createElement(tag);
  if (className) node.className = className;
  if (text !== undefined) node.textContent = text;
  return node;
}

// Product photo that quietly hides itself if it cannot load.
function productImage(product, className) {
  const img = el('img', className);
  img.src = product.img;
  img.alt = product.name;
  img.loading = 'lazy';
  img.addEventListener('error', () => { img.style.visibility = 'hidden'; });
  return img;
}
