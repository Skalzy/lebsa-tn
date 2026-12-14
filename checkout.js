/* ============================================================
   lebsa.tn — checkout page: order summary and delivery form
   ============================================================ */

const GOVERNORATES = [
  'Ariana', 'Béja', 'Ben Arous', 'Bizerte', 'Gabès', 'Gafsa', 'Jendouba', 'Kairouan',
  'Kasserine', 'Kébili', 'Le Kef', 'Mahdia', 'La Manouba', 'Médenine', 'Monastir', 'Nabeul',
  'Sfax', 'Sidi Bouzid', 'Siliana', 'Sousse', 'Tataouine', 'Tozeur', 'Tunis', 'Zaghouan'
];

const checkoutView = document.getElementById('checkoutView');
const emptyView = document.getElementById('emptyView');
const successView = document.getElementById('successView');
const form = document.getElementById('checkoutForm');

/* ---------- Order summary ---------- */

function summaryLine(line) {
  const product = productById(line.id);
  const item = el('li', 'summary-line');

  const info = el('div', 'summary-line-info');
  info.append(
    el('div', 'summary-line-name', product.name),
    el('div', 'summary-line-meta', `${line.size} · Qty ${line.qty}`)
  );

  item.append(
    productImage(product, 'summary-line-img'),
    info,
    el('div', 'summary-line-price', money(product.price * line.qty))
  );
  return item;
}

function renderSummary() {
  const subtotal = Cart.subtotal();
  const delivery = Cart.delivery(subtotal);
  document.getElementById('summaryList').replaceChildren(...Cart.read().map(summaryLine));
  document.getElementById('sumSubtotal').textContent = money(subtotal);
  document.getElementById('sumDelivery').textContent = delivery === 0 ? 'Free' : money(delivery);
  document.getElementById('sumTotal').textContent = money(subtotal + delivery);
}

/* ---------- Form ---------- */

// Accepts "20 123 456", "+216 20 123 456", "0021620123456"… and returns the 8 digits.
function normalizePhone(value) {
  let digits = value.replace(/\D/g, '');
  if (digits.length > 8 && digits.startsWith('00216')) digits = digits.slice(5);
  else if (digits.length > 8 && digits.startsWith('216')) digits = digits.slice(3);
  return digits;
}

const RULES = {
  fullName: value => value.split(/\s+/).filter(Boolean).length >= 2
    ? '' : 'Please enter your first and last name.',
  phone: value => /^\d{8}$/.test(normalizePhone(value))
    ? '' : 'Enter a Tunisian phone number with 8 digits.',
  address: value => value.length >= 5
    ? '' : 'Please enter your street address.',
  governorate: value => GOVERNORATES.includes(value)
    ? '' : 'Please choose your governorate.',
  city: value => value.length >= 2
    ? '' : 'Please enter your city or delegation.',
  postalCode: value => /^\d{4}$/.test(value)
    ? '' : 'The postal code has 4 digits.'
};

function checkField(name) {
  const input = form.elements[name];
  const message = RULES[name](input.value.trim());
  document.getElementById(name + 'Error').textContent = message;
  input.closest('.field').classList.toggle('invalid', message !== '');
  input.setAttribute('aria-invalid', String(message !== ''));
  return message === '';
}

function formatPhone(digits) {
  return `+216 ${digits.slice(0, 2)} ${digits.slice(2, 5)} ${digits.slice(5)}`;
}

function showSuccess(order) {
  const firstName = order.fullName.split(/\s+/)[0];
  document.getElementById('successText').textContent =
    `Thank you, ${firstName}! We'll call you at ${order.phone} to confirm your order before it ships.`;

  const receipt = document.getElementById('receipt');
  const rows = [
    ['Order number', order.number],
    ['Items', `${order.itemCount} ${order.itemCount === 1 ? 'piece' : 'pieces'}`],
    ['Deliver to', `${order.address}, ${order.city}, ${order.governorate} ${order.postalCode}`],
    ['To pay on delivery', money(order.total)]
  ];
  receipt.replaceChildren();
  for (const [label, value] of rows) {
    receipt.append(el('dt', '', label), el('dd', '', value));
  }

  checkoutView.hidden = true;
  successView.hidden = false;
  window.scrollTo({ top: 0 });
}

const formError = document.getElementById('formError');
const submitBtn = form.querySelector('button[type="submit"]');

form.addEventListener('submit', async event => {
  event.preventDefault();
  formError.textContent = '';

  const names = Object.keys(RULES);
  const results = names.map(checkField);
  const firstBad = names[results.indexOf(false)];
  if (firstBad) {
    form.elements[firstBad].focus();
    return;
  }

  const order = {
    fullName: form.elements.fullName.value.trim(),
    phone: formatPhone(normalizePhone(form.elements.phone.value)),
    address: form.elements.address.value.trim(),
    governorate: form.elements.governorate.value,
    city: form.elements.city.value.trim(),
    postalCode: form.elements.postalCode.value.trim()
  };

  // Save the order in the database through the server.
  submitBtn.disabled = true;
  submitBtn.textContent = 'Sending…';
  try {
    const response = await fetch('/api/orders', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ ...order, items: Cart.read() })
    });
    const data = await response.json().catch(() => ({}));
    if (!response.ok) throw new Error(data.error || 'We could not save your order. Please try again.');

    Cart.clear();
    showSuccess({ ...order, number: data.orderNumber, itemCount: data.itemCount, total: data.total });
  } catch (error) {
    formError.textContent = error instanceof TypeError
      ? 'Could not reach the server. Check that it is running and try again.'
      : error.message;
  } finally {
    submitBtn.disabled = false;
    submitBtn.textContent = 'Confirm order';
  }
});

// Clear a field's error as soon as the shopper fixes it.
for (const name of Object.keys(RULES)) {
  const input = form.elements[name];
  input.addEventListener(input.tagName === 'SELECT' ? 'change' : 'input', () => {
    if (input.closest('.field').classList.contains('invalid')) checkField(name);
  });
}

/* ---------- Start ---------- */

for (const name of GOVERNORATES) {
  const option = el('option', '', name);
  option.value = name;
  form.elements.governorate.append(option);
}

async function start() {
  try {
    await loadProducts();
  } catch (error) {
    emptyView.querySelector('h1').textContent = 'The shop could not load';
    emptyView.querySelector('p').textContent =
      'Start the server with "dotnet run --project LebsaWeb" and open http://localhost:8000/lebsa.tn';
    emptyView.hidden = false;
    return;
  }

  if (Cart.read().length === 0) Cart.loadFromHash(location.hash);
  if (location.hash) history.replaceState(null, '', location.pathname);

  if (Cart.read().length === 0) {
    emptyView.hidden = false;
  } else {
    renderSummary();
    checkoutView.hidden = false;
  }
}

start();
