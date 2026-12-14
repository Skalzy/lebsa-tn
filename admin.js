/* ============================================================
   lebsa.tn — admin page: orders and products from the database
   ============================================================ */

const STATUSES = ['new', 'confirmed', 'shipped', 'delivered', 'cancelled'];
const STORAGE_KEY = 'lebsa_admin_password';

const $ = id => document.getElementById(id);
const loginView = $('loginView');
const dashView = $('dashView');
const logoutBtn = $('logoutBtn');
const adminMsg = $('adminMsg');
const statusFilter = $('statusFilter');

let password = '';
let orders = [];

function el(tag, className, text) {
  const node = document.createElement(tag);
  if (className) node.className = className;
  if (text !== undefined) node.textContent = text;
  return node;
}

function cell(...children) {
  const td = el('td');
  td.append(...children);
  return td;
}

function say(message, isError = false) {
  adminMsg.textContent = message;
  adminMsg.classList.toggle('error', isError);
}

async function api(path, method = 'GET', body) {
  const response = await fetch(path, {
    method,
    headers: { 'Content-Type': 'application/json', 'X-Admin-Password': password },
    body: body === undefined ? undefined : JSON.stringify(body)
  });
  const data = await response.json().catch(() => ({}));
  if (!response.ok) {
    const error = new Error(data.error || 'Request failed.');
    error.status = response.status;
    throw error;
  }
  return data;
}

/* ---------- Orders ---------- */

const LOW_STOCK = 3;

function renderStats(stats, products) {
  const sizes = products.flatMap(p => p.sizes);
  const units = sizes.reduce((sum, s) => sum + s.stock, 0);
  const low = sizes.filter(s => s.stock <= LOW_STOCK).length;
  const cards = [
    ['Orders', stats.orders_total],
    ['New orders', stats.orders_new],
    ['Revenue', `${stats.revenue_dt} DT`],
    ['Pieces in stock', units],
    [`Sizes low or sold out (${LOW_STOCK} or fewer)`, low]
  ];
  $('stats').replaceChildren(...cards.map(([label, value]) => {
    const card = el('div', 'stat');
    card.append(el('div', 'stat-value', String(value)), el('div', 'stat-label', label));
    return card;
  }));
}

function formatDate(sqlUtc) {
  return new Date(sqlUtc.replace(' ', 'T') + 'Z').toLocaleString([], {
    day: '2-digit', month: 'short', year: 'numeric', hour: '2-digit', minute: '2-digit'
  });
}

function statusSelect(order) {
  const select = el('select', `status-select status-${order.status}`);
  select.setAttribute('aria-label', `Status of ${order.order_number}`);
  for (const status of STATUSES) {
    const option = el('option', '', status);
    option.value = status;
    option.selected = status === order.status;
    select.append(option);
  }
  select.addEventListener('change', async () => {
    const previous = order.status;
    select.disabled = true;
    try {
      const result = await api(`/api/admin/orders/${order.id}`, 'PATCH', { status: select.value });
      const stockNote = result.stock === 'returned' ? ' The pieces were put back in stock.'
        : result.stock === 'taken' ? ' The pieces were taken out of stock again.' : '';
      await refresh();
      say(`${order.order_number} is now "${select.value}".${stockNote}`);
    } catch (error) {
      select.value = previous;
      select.disabled = false;
      say(error.message, true);
    }
  });
  return select;
}

function orderRow(order) {
  const tr = el('tr');

  const items = el('ul', 'cell-list');
  for (const item of order.items) {
    items.append(el('li', '', `${item.quantity}× ${item.name} (${item.size})`));
  }

  const customer = el('div');
  customer.append(el('strong', '', order.full_name), el('div', 'cell-sub', order.phone));

  tr.append(
    cell(el('strong', '', order.order_number)),
    cell(formatDate(order.created_at)),
    cell(customer),
    cell(`${order.address}, ${order.city}, ${order.governorate} ${order.postal_code}`),
    cell(items),
    cell(`${order.total_dt} DT`),
    cell(statusSelect(order))
  );
  return tr;
}

function renderOrders() {
  const filter = statusFilter.value;
  const list = filter === 'all' ? orders : orders.filter(o => o.status === filter);
  $('ordersBody').replaceChildren(...list.map(orderRow));
  $('ordersEmpty').hidden = list.length > 0;
}

/* ---------- Products ---------- */

function productRow(product) {
  const tr = el('tr');

  const price = el('input', 'price-input');
  price.type = 'number';
  price.min = '0';
  price.step = '1';
  price.value = product.price_dt;
  price.setAttribute('aria-label', `Price of ${product.name}`);

  const active = el('input');
  active.type = 'checkbox';
  active.checked = Boolean(product.is_active);
  active.setAttribute('aria-label', `Show ${product.name} in the shop`);

  // One number box per size, showing the pieces left.
  const stockInputs = new Map();
  const grid = el('div', 'stock-grid');
  for (const { size, stock } of product.sizes) {
    const input = el('input', 'stock-input');
    input.type = 'number';
    input.min = '0';
    input.step = '1';
    input.value = stock;
    input.setAttribute('aria-label', `Stock of ${product.name}, size ${size}`);
    const paint = () => {
      const n = Number(input.value);
      input.classList.toggle('out', input.value !== '' && n === 0);
      input.classList.toggle('low', input.value !== '' && n > 0 && n <= LOW_STOCK);
    };
    input.addEventListener('input', paint);
    paint();
    stockInputs.set(size, { input, original: stock });

    const label = el('label', 'stock-item');
    label.append(el('span', '', size), input);
    grid.append(label);
  }

  const save = el('button', 'btn-outline btn-small', 'Save');
  save.type = 'button';
  save.addEventListener('click', async () => {
    const value = Number(price.value);
    if (price.value === '' || !Number.isInteger(value) || value < 0) {
      say('The price must be a whole number of DT.', true);
      return;
    }
    const stock = {};
    for (const [size, { input, original }] of stockInputs) {
      const to = Number(input.value);
      if (input.value === '' || !Number.isInteger(to) || to < 0) {
        say(`Stock of size ${size} must be a whole number, 0 or more.`, true);
        return;
      }
      if (to !== original) stock[size] = { from: original, to };
    }
    save.disabled = true;
    try {
      await api(`/api/admin/products/${product.id}`, 'PATCH', { price: value, active: active.checked, stock });
      await refresh();
      say(`${product.name} saved.`);
    } catch (error) {
      say(error.message, true);
      if (error.status === 409) await refresh().catch(() => {});   // show the new stock numbers
    } finally {
      save.disabled = false;
    }
  });

  tr.append(
    cell(el('strong', '', product.name)),
    cell(product.category),
    cell(price),
    cell(grid),
    cell(active),
    cell(save)
  );
  return tr;
}

/* ---------- Loading ---------- */

async function refresh() {
  const [orderData, productData] = await Promise.all([
    api('/api/admin/orders'),
    api('/api/admin/products')
  ]);
  orders = orderData.orders;
  renderStats(orderData.stats, productData.products);
  renderOrders();
  $('productsBody').replaceChildren(...productData.products.map(productRow));
}

async function login(candidate, silent) {
  password = candidate;
  try {
    await refresh();
  } catch (error) {
    password = '';
    sessionStorage.removeItem(STORAGE_KEY);
    if (!silent) {
      $('loginError').textContent = error.status === 401 ? 'Wrong password.' : error.message;
    }
    return;
  }
  sessionStorage.setItem(STORAGE_KEY, candidate);
  loginView.hidden = true;
  dashView.hidden = false;
  logoutBtn.hidden = false;
}

function logout() {
  password = '';
  sessionStorage.removeItem(STORAGE_KEY);
  dashView.hidden = true;
  logoutBtn.hidden = true;
  loginView.hidden = false;
  $('adminPassword').value = '';
  say('');
}

/* ---------- Start ---------- */

for (const value of ['all', ...STATUSES]) {
  const option = el('option', '', value === 'all' ? 'All orders' : value);
  option.value = value;
  statusFilter.append(option);
}
statusFilter.addEventListener('change', renderOrders);

function showTab(name) {
  const ordersTab = name === 'orders';
  $('ordersPanel').hidden = !ordersTab;
  $('productsPanel').hidden = ordersTab;
  $('tabOrders').setAttribute('aria-selected', String(ordersTab));
  $('tabProducts').setAttribute('aria-selected', String(!ordersTab));
}
$('tabOrders').addEventListener('click', () => showTab('orders'));
$('tabProducts').addEventListener('click', () => {
  showTab('products');
  refresh().catch(() => {});   // always show the latest stock (customers may have ordered)
});

$('loginForm').addEventListener('submit', event => {
  event.preventDefault();
  $('loginError').textContent = '';
  login($('adminPassword').value, false);
});
logoutBtn.addEventListener('click', logout);

const saved = sessionStorage.getItem(STORAGE_KEY);
if (saved) login(saved, true);
