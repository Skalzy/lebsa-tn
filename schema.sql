-- ============================================================
--  lebsa.tn — database schema (SQLite)
--
--  categories ──< products ──< product_sizes
--                    │
--                    └──< order_items >── orders
--  settings (key / value)
-- ============================================================

PRAGMA foreign_keys = ON;

-- Shop-wide values: currency, delivery fee, free-delivery limit.
CREATE TABLE settings (
  key    TEXT PRIMARY KEY,
  value  TEXT NOT NULL
);

-- Product categories (Hoodies, Shoes, ...).
CREATE TABLE categories (
  id          INTEGER PRIMARY KEY AUTOINCREMENT,
  name        TEXT    NOT NULL UNIQUE,
  sort_order  INTEGER NOT NULL DEFAULT 0
);

-- What the shop sells. "id" is a short readable code, e.g. 'hoodie-black'.
CREATE TABLE products (
  id           TEXT    PRIMARY KEY,
  category_id  INTEGER NOT NULL REFERENCES categories(id),
  name         TEXT    NOT NULL,
  subtitle     TEXT    NOT NULL DEFAULT '',
  price_dt     INTEGER NOT NULL CHECK (price_dt >= 0),
  image_url    TEXT    NOT NULL,
  tag          TEXT,                                   -- 'New', 'Best seller' or NULL
  is_active    INTEGER NOT NULL DEFAULT 1 CHECK (is_active IN (0, 1))
);

-- The sizes each product comes in (one row per product + size),
-- with how many pieces are left in stock. Buying a piece lowers "stock";
-- stock can never go below 0 (see the CHECK).
CREATE TABLE product_sizes (
  product_id  TEXT    NOT NULL REFERENCES products(id) ON DELETE CASCADE,
  size        TEXT    NOT NULL,
  sort_order  INTEGER NOT NULL DEFAULT 0,
  stock       INTEGER NOT NULL DEFAULT 0 CHECK (stock >= 0),
  PRIMARY KEY (product_id, size)
);

-- One row per customer order, with the delivery details.
-- The order number shown to customers is 'LB-' + the id padded to 5 digits.
CREATE TABLE orders (
  id               INTEGER PRIMARY KEY AUTOINCREMENT,
  full_name        TEXT    NOT NULL,
  phone            TEXT    NOT NULL,
  address          TEXT    NOT NULL,
  governorate      TEXT    NOT NULL,
  city             TEXT    NOT NULL,
  postal_code      TEXT    NOT NULL CHECK (length(postal_code) = 4),
  subtotal_dt      INTEGER NOT NULL CHECK (subtotal_dt >= 0),
  delivery_fee_dt  INTEGER NOT NULL CHECK (delivery_fee_dt >= 0),
  total_dt         INTEGER NOT NULL CHECK (total_dt >= 0),
  status           TEXT    NOT NULL DEFAULT 'new'
                   CHECK (status IN ('new', 'confirmed', 'shipped', 'delivered', 'cancelled')),
  created_at       TEXT    NOT NULL DEFAULT CURRENT_TIMESTAMP   -- UTC
);

-- The products inside each order. The name and price are copied at the
-- time of purchase, so old orders stay correct if a product changes later.
CREATE TABLE order_items (
  id             INTEGER PRIMARY KEY AUTOINCREMENT,
  order_id       INTEGER NOT NULL REFERENCES orders(id) ON DELETE CASCADE,
  product_id     TEXT    NOT NULL REFERENCES products(id),
  product_name   TEXT    NOT NULL,
  size           TEXT    NOT NULL,
  quantity       INTEGER NOT NULL CHECK (quantity BETWEEN 1 AND 20),
  unit_price_dt  INTEGER NOT NULL CHECK (unit_price_dt >= 0)
);

CREATE INDEX idx_products_category ON products(category_id);
CREATE INDEX idx_order_items_order ON order_items(order_id);
CREATE INDEX idx_orders_status     ON orders(status);
