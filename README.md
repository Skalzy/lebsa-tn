# lebsa.tn — Tunisian clothing shop

An online clothing store for Tunisia: customers browse the collection, pick a size, and order with **cash on delivery** to any of the 24 governorates. The shop owner manages orders, prices and stock from an admin page or a console tool.

Built with **C# / ASP.NET Core (.NET 10)**, **SQLite** and plain **HTML, CSS and JavaScript** (no framework).

![Shop home page](docs/screenshots/shop.png)

## Screenshots

| The collection | Checkout |
|---|---|
| ![Product grid with size picker](docs/screenshots/collection.png) | ![Checkout form and order summary](docs/screenshots/checkout.png) |

| Admin dashboard | On a phone |
|---|---|
| ![Admin page with orders and stats](docs/screenshots/admin.png) | <img src="docs/screenshots/mobile.png" alt="Shop on a phone" width="260"/> |

## Features

**Shop**
- Product grid with category filters, size picker and "only N left" stock notes
- Cart drawer that survives page changes (saved in the browser)
- Free delivery from 200 DT, otherwise an 8 DT fee (stored in the database)
- Checkout form with Tunisian phone numbers, the 24 governorates and 4-digit postal codes
- Works on phones and desktops

**Admin page** (`/admin.html`)
- Dashboard: number of orders, new orders, revenue, pieces in stock, low-stock sizes
- Change an order's status: new → confirmed → shipped → delivered, or cancelled
- Edit prices, stock per size, and hide or show products

**Console back office** (`LebsaAdmin`)
- The same tasks from a terminal menu, plus a sales report (best sellers, low stock)

## What happens behind the scenes

- **The server sets the prices.** The browser only sends product codes, sizes and quantities. Prices and totals always come from the database, so they can't be changed from the browser.
- **Stock can't be oversold.** Each order lowers the stock in a single SQL statement (`... WHERE stock >= quantity`) inside a transaction. If two customers buy the last piece at the same moment, only one of them gets it. Tested with 15 parallel orders on 10 pieces: 10 accepted, 5 refused.
- **Cancelling an order puts the pieces back** in stock. Reopening it takes them out again (refused if they sold in the meantime).
- **No lost updates in the admin.** A stock edit is only saved if the stock is still what the admin saw. Otherwise the admin is asked to reload.
- **Every input is checked again on the server**, and all SQL uses parameters (no SQL injection). The pages build HTML with `textContent`, never `innerHTML` (no XSS).
- **Only public files are served.** The database, the `.sql` files and the C# code can't be downloaded.

## Run it

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```powershell
git clone https://github.com/Skalzy/lebsa-tn.git
cd lebsa-tn
dotnet run --project LebsaWeb
```

Then open **http://localhost:8000/lebsa.tn**.

On the first run, `lebsa.db` is created from `schema.sql` and `seed.sql` (20 products, 10 pieces per size).

- Admin page: http://localhost:8000/admin.html, default password **`admin123`**
- Start again with a fresh database: `dotnet run --project LebsaWeb -- --reset`
- Console back office: `dotnet run --project LebsaAdmin`

### Settings (environment variables, all optional)

| Variable | What it does | Default |
|---|---|---|
| `LEBSA_ADMIN_PASSWORD` | Admin password | `admin123` |
| `PORT` | Port the website listens on | `8000` |
| `LEBSA_DB` | Path of the database file | `lebsa.db` next to `store.html` |

```powershell
$env:LEBSA_ADMIN_PASSWORD = "choose-a-long-password"
dotnet run --project LebsaWeb
```

## Project structure

```
Lebsa.Core/         shared C# library
  Models/           Product, Order, OrderItem, OrderStatus, ...
  Data/             SQLite repositories (products, orders, settings)
  Services/         business rules: CatalogService, OrderService, ReportService
LebsaWeb/           ASP.NET Core website: serves the pages and the JSON API
LebsaAdmin/         console back-office tool
store.html  store.js  cart.js  products.js     shop page
checkout.html  checkout.js                     checkout page
admin.html  admin.js                           admin page
style.css                                      all the styling
schema.sql  seed.sql                           database tables and starting data
docs/                                          UML class diagram, screenshots
```

The UML class diagram is in [`docs/uml-class-diagram.svg`](docs/uml-class-diagram.svg).

### JSON API

| Method | Address | What it does |
|---|---|---|
| `GET` | `/api/products` | Shop settings, categories and visible products with stock |
| `POST` | `/api/orders` | Place an order (checked and priced on the server) |
| `GET` | `/api/admin/orders` | All orders and stats *(admin)* |
| `PATCH` | `/api/admin/orders/{id}` | Change an order's status *(admin)* |
| `GET` | `/api/admin/products` | All products, hidden ones too *(admin)* |
| `PATCH` | `/api/admin/products/{id}` | Change price, visibility and stock *(admin)* |

Admin requests need the `X-Admin-Password` header.

## Status and next steps

This is a learning project that runs on your own computer (it listens on `localhost` only). Before it could be a real public shop, it would need:

- hosting with a domain and HTTPS
- stronger admin login: limit wrong password attempts, never start with the default password
- a limit on how many orders one visitor can place, so fake orders can't empty the stock
- database backups
- real product photos, plus privacy, returns and contact pages
- automated tests

## Credits

Product and banner photos other than the two hoodies are from [Unsplash](https://unsplash.com). Fonts: Cormorant Garamond and Jost from Google Fonts.
