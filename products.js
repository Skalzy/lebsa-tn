/* ============================================================
   lebsa.tn — shop data, loaded from the database (lebsa.db)
   through the server. To change products or prices, use the
   admin page or edit seed.sql — not this file.
   ============================================================ */

const SHOP = { currency: 'DT', deliveryFee: 8, freeDeliveryFrom: 200 };
let CATEGORIES = ['All'];
let PRODUCTS = [];

async function loadProducts() {
  const response = await fetch('/api/products');
  if (!response.ok) throw new Error('Could not load the products.');
  const data = await response.json();
  Object.assign(SHOP, data.shop);
  CATEGORIES = ['All', ...data.categories];
  PRODUCTS = data.products;
}

const productById = id => PRODUCTS.find(p => p.id === id);
const money = n => `${n} ${SHOP.currency}`;
