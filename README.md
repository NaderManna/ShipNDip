# ShipNDip 🛳️

**ShipNDip** is a full-featured e-commerce website for a Jordanian online store, built with **ASP.NET Core 10 MVC**, **Entity Framework Core** and **SQL Server**, following **Clean Architecture** and **SOLID** principles.

Customers can browse and search products, keep a cart and wishlist, apply coupons, choose a shipping method, pay, track their orders and review products they bought. Admins get a dedicated dashboard to run the store: products, categories, orders, coupons, shipping rates, reviews and users.

All prices are in **Jordanian Dinars (JD)**, using JOD's 3 decimal places (1 JD = 1000 fils).

---

## Features

### Customers
- Product catalog with categories, full-text search, price / stock / sale filters, sorting and pagination
- Product pages with ratings, verified-buyer reviews and related products
- Shopping cart that works **without signing in** and is merged into the account on sign-in
- Wishlist
- Checkout with Jordanian address validation, shipping-method selection and coupon codes
- Payment through **Stripe Checkout**, or a built-in **test payment page** when no Stripe key is configured
- Order history, order tracking timeline and cancellation of unpaid orders
- Registration, sign-in, profile and password management (ASP.NET Core Identity)

### Admins
- Dashboard: revenue, orders, customers, a 7-day sales chart, low-stock alerts and recent orders
- Products: create, edit, delete, image upload, quick stock updates, hide or feature products
- Categories, coupons (percentage or fixed, minimum order, expiry, usage limit) and shipping methods (with free-shipping thresholds)
- Orders: search, filter by status, and move orders through a validated status workflow
- Reviews: hide or delete
- Users: grant or remove the Admin role, lock or unlock accounts

---

## Tech stack

| Area | Technology |
|---|---|
| Framework | ASP.NET Core 10 MVC (Razor views, partial views, view components, Areas) |
| Data | Entity Framework Core 10, SQL Server (LocalDB for development), code-first migrations |
| Auth | ASP.NET Core Identity with two roles: **Admin** and **Customer** |
| Payments | Stripe Checkout (Stripe.net) behind an `IPaymentGateway` interface |
| Front end | Hand-written CSS design system (no Bootstrap), vanilla JS, jQuery Unobtrusive Validation |
| Logging | Built-in `ILogger` with structured log messages |

---

## Architecture

The solution is split into four projects. **Dependencies only point inward**: the core business rules know nothing about the database, the web or Stripe.

```mermaid
flowchart LR
    Web["ShipNDip.Web<br/>(MVC: controllers, views)"] --> Application
    Web --> Infrastructure
    Infrastructure["ShipNDip.Infrastructure<br/>(EF Core, Identity, Stripe, files)"] --> Application
    Application["ShipNDip.Application<br/>(use cases, interfaces, DTOs)"] --> Domain["ShipNDip.Domain<br/>(entities, business rules)"]
```

| Layer | Responsibility | Depends on |
|---|---|---|
| **Domain** | Entities (`Product`, `Order`, `Cart`, `Coupon`…), value objects (`Address`), enums and business rules such as "stock can't go negative" or "a shipped order can't go back to pending". | Nothing |
| **Application** | Use-case services (`CheckoutService`, `CartService`…), the **interfaces** the outside world must implement (repositories, `IPaymentGateway`, `IFileStorage`, `IAuthService`) and DTOs. | Domain |
| **Infrastructure** | Implements those interfaces: EF Core `DbContext`, repositories, Identity, Stripe, local file storage and database seeding. | Application |
| **Web** | MVC controllers, view models, Razor views, middleware. It is also the *composition root* where everything is wired together with DI. | Application, Infrastructure |

Because the Application layer only talks to interfaces, you could replace SQL Server, Stripe or the file storage without touching any business logic.

---

## Design decisions (where to look)

### SOLID
| Principle | Example in the code |
|---|---|
| **S**ingle responsibility | Each service does one job: [`CartService`](src/ShipNDip.Application/Features/Cart/CartService.cs), [`PriceCalculator`](src/ShipNDip.Application/Features/Pricing/PriceCalculator.cs), [`OrderNumberGenerator`](src/ShipNDip.Application/Features/Checkout/OrderNumberGenerator.cs). Controllers only translate HTTP ↔ service calls. |
| **O**pen/closed | Coupon discounts use the **Strategy pattern**: [`IDiscountStrategy`](src/ShipNDip.Application/Features/Pricing/DiscountStrategies.cs). A new coupon type is a new class; no existing code changes. |
| **L**iskov substitution | [`TestPaymentGateway`](src/ShipNDip.Infrastructure/Payments/PaymentGateways.cs) and `StripePaymentGateway` are fully interchangeable behind `IPaymentGateway`. |
| **I**nterface segregation | Small, focused interfaces: `ICatalogService` (read-only browsing) is separate from `IProductManagementService` (admin writes). `IAuthService` is separate from `IUserService`. |
| **D**ependency inversion | Services depend on abstractions (`IProductRepository`, `IDateTimeProvider`, `IFileStorage`…). Implementations are registered in [`AddApplication()`](src/ShipNDip.Application/DependencyInjection.cs) and [`AddInfrastructure()`](src/ShipNDip.Infrastructure/DependencyInjection.cs). |

### Repository pattern
- A generic [`IRepository<T>`](src/ShipNDip.Application/Common/Interfaces/Repositories/IRepository.cs) gives `GetByIdAsync`, `AddAsync`, `Remove`, `SaveChangesAsync`.
- Specific repositories add their own queries, for example [`IProductRepository.SearchAsync`](src/ShipNDip.Infrastructure/Persistence/Repositories/ProductRepository.cs).
- All repositories in one HTTP request share the same scoped `DbContext`, so a single `SaveChangesAsync()` saves every change together in one transaction. For example, placing an order saves the order, reduces stock, uses the coupon and empties the cart all at once.

### Rich domain model
Entities protect their own rules. Properties have private setters and change only through methods, for example [`Order.ChangeStatus`](src/ShipNDip.Domain/Entities/Order.cs) (which enforces an allowed-transitions table) and `Product.DecreaseStock` (which never goes below zero).

### Validation (three levels)
1. **Client side**: jQuery Unobtrusive Validation, generated automatically from the view models.
2. **Server side (input)**: Data Annotations, custom attributes ([`JordanPhone`, `AllowedImage`, `FutureDate`](src/ShipNDip.Web/Validation/ValidationAttributes.cs)) and `IValidatableObject` for cross-field rules (for example "compare-at price must be higher than price").
3. **Business rules**: enforced in the Application and Domain layers (stock, coupon eligibility, verified-buyer reviews). They return a [`Result`](src/ShipNDip.Application/Common/Result.cs) whose message is shown to the user.

Plus anti-forgery tokens on every POST, through a global `AutoValidateAntiforgeryToken` filter.

### Error handling and logging
- [`ExceptionHandlingMiddleware`](src/ShipNDip.Web/Middleware/ExceptionHandlingMiddleware.cs) catches any unhandled exception, logs it with a trace ID, and shows a friendly error page, or JSON for AJAX requests.
- `UseStatusCodePagesWithReExecute` gives styled 404 and 403 pages.
- Services log important events (orders placed, payments, admin actions) with structured `ILogger` messages.

### Views
- Two layouts: [`_Layout`](src/ShipNDip.Web/Views/Shared/_Layout.cshtml) for the store and [`_AdminLayout`](src/ShipNDip.Web/Areas/Admin/Views/Shared/_AdminLayout.cshtml) for the admin area.
- Reusable **partial views**: `_ProductCard`, `_Price`, `_Rating`, `_Pagination`, `_OrderItems`, `_EmptyState`, `_DeleteButton`…
- **View components** for parts of the layout that need data: `CartBadge` and `CategoryMenu`.

### Security
- Role-based authorization: the whole Admin area inherits `[Authorize(Roles = "Admin")]` from [`AdminControllerBase`](src/ShipNDip.Web/Areas/Admin/Controllers/AdminControllerBase.cs).
- Customers can only see and act on **their own** orders. Every order query checks ownership.
- Uploaded files get a server-generated name and an extension allow-list, and are protected against path traversal.
- Accounts lock after 5 failed sign-ins. An admin can't remove their own admin role or lock themselves out.

---

## Getting started

### Requirements
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- SQL Server LocalDB (installed with Visual Studio), or any SQL Server instance

### Run it
```bash
git clone https://github.com/NaderManna/ShipNDip.git
cd ShipNDip
dotnet run --project src/ShipNDip.Web --launch-profile http
```
Then open **http://localhost:5066**.

On first start the app **creates the database, applies migrations and seeds sample data** automatically: 6 categories, 21 products, shipping methods, coupons, demo orders and reviews.

You can also open `ShipNDip.sln` in Visual Studio and press **F5**.

### Demo accounts (development only)
Defined in [`appsettings.Development.json`](src/ShipNDip.Web/appsettings.Development.json):

| Role | Email | Password |
|---|---|---|
| Admin | `admin@shipndip.test` | `ShipNDip#Admin2026` |
| Customer | `lina@shipndip.test` | `ShipNDip#Demo2026` |

### Coupons to try
| Code | Effect |
|---|---|
| `WELCOME10` | 10% off |
| `SAVE5` | 5 JD off orders over 30 JD |
| `SUMMER25` | Expired, to demonstrate validation |

---

## Configuration

### Database
Change `ConnectionStrings:DefaultConnection` in `appsettings.json`.

### Stripe (optional)
Without a key, checkout uses the built-in simulated payment page. To use real **Stripe Checkout in test mode**, keep the key out of source control with user secrets:

```bash
cd src/ShipNDip.Web
dotnet user-secrets set "Payments:StripeSecretKey" "sk_test_..."
```
Use Stripe's test card `4242 4242 4242 4242` with any future date and any CVC.

### Migrations
```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/ShipNDip.Infrastructure --startup-project src/ShipNDip.Web --output-dir Persistence/Migrations
```

---

## Project structure

```
ShipNDip/
├── src/
│   ├── ShipNDip.Domain/            Entities, value objects, enums, domain rules
│   ├── ShipNDip.Application/
│   │   ├── Common/                 Result, PagedResult, interfaces (repositories, payments, files)
│   │   └── Features/               One folder per use case: Catalog, Cart, Checkout, Orders, Coupons…
│   ├── ShipNDip.Infrastructure/
│   │   ├── Identity/               ApplicationUser, AuthService, UserService
│   │   ├── Persistence/            DbContext, configurations, repositories, migrations, seeding
│   │   ├── Payments/               Stripe + test payment gateways
│   │   └── Services/               Clock, local file storage
│   └── ShipNDip.Web/
│       ├── Areas/Admin/            Admin controllers, view models and views
│       ├── Controllers/            Storefront controllers
│       ├── Middleware/             Global exception handling
│       ├── ViewComponents/         Cart badge, category menu
│       ├── Validation/             Custom validation attributes
│       ├── Views/                  Razor views, layouts and partials
│       └── wwwroot/                ShipNDip CSS design system, JS, uploads
└── ShipNDip.sln
```

---

## Possible next steps
- Stripe **webhooks**, so payment confirmation doesn't depend on the customer returning to the site
- Optimistic concurrency (row versions) on stock for very high traffic
- Order confirmation emails
- Automated tests (unit tests for pricing and coupons, integration tests for checkout)
- Arabic / RTL localisation
