-- ============================================================
--  lebsa.tn — starting data (settings, categories, products)
--  Photos: your two hoodie files, the rest are Unsplash links.
-- ============================================================

INSERT INTO settings (key, value) VALUES
  ('currency',              'DT'),
  ('delivery_fee_dt',       '8'),
  ('free_delivery_from_dt', '200');

INSERT INTO categories (name, sort_order) VALUES
  ('Hoodies',     1),
  ('Tops',        2),
  ('Jackets',     3),
  ('Pants',       4),
  ('Shoes',       5),
  ('Accessories', 6);

INSERT INTO products (id, category_id, name, subtitle, price_dt, image_url, tag) VALUES
  -- Hoodies
  ('hoodie-black',  (SELECT id FROM categories WHERE name = 'Hoodies'), 'Black Hoodie', 'Black · Oversized', 40, 'black h.webp', 'Best seller'),
  ('hoodie-green',  (SELECT id FROM categories WHERE name = 'Hoodies'), 'Green Hoodie', 'Green · Oversized', 40, 'green h.avif', 'New'),
  ('hoodie-grey',   (SELECT id FROM categories WHERE name = 'Hoodies'), 'Grey Hoodie', 'Heather grey · Regular fit', 45,
     'https://images.unsplash.com/photo-1556821840-3a63f95609a7?auto=format&fit=crop&w=700&h=933&q=75', NULL),

  -- Tops
  ('tee-white',     (SELECT id FROM categories WHERE name = 'Tops'), 'Essential White Tee', 'White · 100% cotton', 25,
     'https://images.unsplash.com/photo-1581655353564-df123a1eb820?auto=format&fit=crop&w=700&h=933&q=75', NULL),
  ('tee-black',     (SELECT id FROM categories WHERE name = 'Tops'), 'Essential Black Tee', 'Black · 100% cotton', 25,
     'https://images.unsplash.com/photo-1666358777322-a25eda95848f?auto=format&fit=crop&w=700&h=933&q=75', NULL),
  ('knit-brown',    (SELECT id FROM categories WHERE name = 'Tops'), 'Knit Sweater', 'Brown · Chunky knit', 55,
     'https://images.unsplash.com/photo-1773747310662-e7cc9e681226?auto=format&fit=crop&w=700&h=933&q=75', 'New'),

  -- Jackets
  ('jacket-denim',   (SELECT id FROM categories WHERE name = 'Jackets'), 'Denim Jacket', 'Indigo · Corduroy collar', 89,
     'https://images.unsplash.com/photo-1611312449408-fcece27cdbb7?auto=format&fit=crop&w=700&h=933&q=75', NULL),
  ('jacket-leather', (SELECT id FROM categories WHERE name = 'Jackets'), 'Leather Jacket', 'Black · Zip-up', 149,
     'https://images.unsplash.com/photo-1551028719-00167b16eac5?auto=format&fit=crop&w=700&h=933&q=75', 'Best seller'),
  ('jacket-bomber',  (SELECT id FROM categories WHERE name = 'Jackets'), 'Bomber Jacket', 'Rust · Lightweight', 99,
     'https://images.unsplash.com/photo-1591047139829-d91aecb6caea?auto=format&fit=crop&w=700&h=933&q=75', 'New'),

  -- Pants
  ('jeans-blue',    (SELECT id FROM categories WHERE name = 'Pants'), 'Straight Jeans', 'Blue denim · Straight leg', 65,
     'https://images.unsplash.com/photo-1714143136372-ddaf8b606da7?auto=format&fit=crop&w=700&h=933&q=75', NULL),
  ('chino-beige',   (SELECT id FROM categories WHERE name = 'Pants'), 'Chino Pants', 'Beige · Slim fit', 55,
     'https://images.unsplash.com/photo-1473966968600-fa801b869a1a?auto=format&fit=crop&w=700&h=933&q=75', NULL),
  ('cargo-black',   (SELECT id FROM categories WHERE name = 'Pants'), 'Cargo Pants', 'Black · Relaxed fit', 59,
     'https://images.unsplash.com/photo-1548883354-7622d03aca27?auto=format&fit=crop&w=700&h=933&q=75', NULL),

  -- Shoes
  ('sneakers-retro', (SELECT id FROM categories WHERE name = 'Shoes'), 'Retro Sneakers', 'White & sand · Low-top', 95,
     'https://images.unsplash.com/photo-1603808033192-082d6919d3e1?auto=format&fit=crop&w=700&h=933&q=75', 'Best seller'),
  ('sneakers-black', (SELECT id FROM categories WHERE name = 'Shoes'), 'Black Sneakers', 'All black · Low-top', 85,
     'https://images.unsplash.com/photo-1632497775901-50ba4637399f?auto=format&fit=crop&w=700&h=933&q=75', NULL),
  ('boots-leather',  (SELECT id FROM categories WHERE name = 'Shoes'), 'Leather Boots', 'Brown · Lace-up', 135,
     'https://images.unsplash.com/photo-1608256246200-53e635b5b65f?auto=format&fit=crop&w=700&h=933&q=75', NULL),
  ('loafers-brown',  (SELECT id FROM categories WHERE name = 'Shoes'), 'Leather Loafers', 'Brown · Slip-on', 99,
     'https://images.unsplash.com/photo-1616406432452-07bc5938759d?auto=format&fit=crop&w=700&h=933&q=75', NULL),

  -- Accessories
  ('cap-white',        (SELECT id FROM categories WHERE name = 'Accessories'), 'Classic Cap', 'White · Adjustable', 20,
     'https://images.unsplash.com/photo-1588850561407-ed78c282e89b?auto=format&fit=crop&w=700&h=933&q=75', NULL),
  ('backpack-leather', (SELECT id FROM categories WHERE name = 'Accessories'), 'Leather Backpack', 'Brown · Everyday carry', 75,
     'https://images.unsplash.com/photo-1622560480605-d83c853bc5c3?auto=format&fit=crop&w=700&h=933&q=75', NULL),
  ('sunglasses-gold',  (SELECT id FROM categories WHERE name = 'Accessories'), 'Round Sunglasses', 'Gold frame · UV400', 30,
     'https://images.unsplash.com/photo-1511499767150-a48a237f0083?auto=format&fit=crop&w=700&h=933&q=75', NULL),
  ('tote-canvas',      (SELECT id FROM categories WHERE name = 'Accessories'), 'Canvas Tote Bag', 'Natural · Heavy cotton', 18,
     'https://images.unsplash.com/photo-1574365569389-a10d488ca3fb?auto=format&fit=crop&w=700&h=933&q=75', NULL);

-- Sizes: S-XL for clothes, 39-44 for shoes, one size for accessories.
-- Every size starts with 10 pieces in stock (change it in the admin page).
INSERT INTO product_sizes (product_id, size, sort_order, stock)
SELECT p.id, s.size, s.sort_order, 10
FROM products p
JOIN categories c ON c.id = p.category_id
JOIN (SELECT 'S' AS size, 1 AS sort_order
      UNION ALL SELECT 'M', 2
      UNION ALL SELECT 'L', 3
      UNION ALL SELECT 'XL', 4) s
WHERE c.name IN ('Hoodies', 'Tops', 'Jackets', 'Pants');

INSERT INTO product_sizes (product_id, size, sort_order, stock)
SELECT p.id, s.size, s.sort_order, 10
FROM products p
JOIN categories c ON c.id = p.category_id
JOIN (SELECT '39' AS size, 1 AS sort_order
      UNION ALL SELECT '40', 2
      UNION ALL SELECT '41', 3
      UNION ALL SELECT '42', 4
      UNION ALL SELECT '43', 5
      UNION ALL SELECT '44', 6) s
WHERE c.name = 'Shoes';

INSERT INTO product_sizes (product_id, size, sort_order, stock)
SELECT p.id, 'One size', 1, 10
FROM products p
JOIN categories c ON c.id = p.category_id
WHERE c.name = 'Accessories';
