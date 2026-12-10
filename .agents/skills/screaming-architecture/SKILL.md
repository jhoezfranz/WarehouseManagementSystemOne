---
name: screaming-architecture
description: Enforce and maintain screaming architecture folder structure. Use when creating new features, refactoring existing code, or reviewing project organization. Organizes code around business use cases/features instead of technical layers (Controllers, Services, Repositories).
---

# Screaming Architecture Skill

This skill helps you organize your .NET solution using **screaming architecture** — where the folder structure communicates *what the system does* (business domain), not *how it's built* (technical layers).

## Core Principle

> **Top-level folders = Business capabilities / Bounded contexts / Features**
> **Nested folders = Use cases (user goals/tasks)**

A new developer should instantly understand the system's purpose from the folder structure alone.

---

## Folder Structure Rules

### ✅ DO: Organize by Feature / Use Case

```
src/
├── Modules/                    # Bounded contexts (optional for larger systems)
│   ├── Inventory/
│   │   ├── Application/        # Use cases (vertical slices)
│   │   │   ├── Products/
│   │   │   │   ├── CreateProduct/
│   │   │   │   ├── UpdateProduct/
│   │   │   │   ├── GetProduct/
│   │   │   │   └── ListProducts/
│   │   │   ├── Stock/
│   │   │   │   ├── AdjustStock/
│   │   │   │   └── ReserveStock/
│   │   │   └── Categories/
│   │   ├── Domain/             # Domain models, entities, value objects
│   │   │   ├── Products/
│   │   │   ├── Stock/
│   │   │   └── Categories/
│   │   └── Infrastructure/     # External concerns (DB, APIs, etc.)
│   │       ├── Persistence/
│   │       ├── Messaging/
│   │       └── ExternalApis/
│   ├── Warehousing/
│   │   ├── Application/
│   │   │   ├── Locations/
│   │   │   ├── Transfers/
│   │   │   └── PickLists/
│   │   ├── Domain/
│   │   └── Infrastructure/
│   └── Shipping/
│       ├── Application/
│       ├── Domain/
│       └── Infrastructure/
```

### ✅ ALSO ACCEPTABLE: Flat Feature Folders (Vertical Slices)

For smaller modules or simpler projects, skip the Clean Architecture layers inside the module:

```
src/
├── Features/
│   ├── Products/
│   │   ├── CreateProduct/
│   │   │   ├── CreateProductCommand.cs
│   │   │   ├── CreateProductHandler.cs
│   │   │   ├── CreateProductValidator.cs
│   │   │   └── CreateProductEndpoint.cs
│   │   ├── UpdateProduct/
│   │   ├── GetProduct/
│   │   └── ListProducts/
│   ├── Stock/
│   │   ├── AdjustStock/
│   │   └── ReserveStock/
│   ├── Locations/
│   │   ├── CreateLocation/
│   │   └── GetLocation/
│   └── Shipments/
│       ├── CreateShipment/
│       └── TrackShipment/
```

### ❌ DON'T: Organize by Technical Layer

```
src/                            # ❌ SCREAMS "ASP.NET CORE", NOT BUSINESS
├── Controllers/
├── Services/
├── Repositories/
├── Models/
├── Entities/
├── DTOs/
└── Exceptions/
```

---

## Use Case Folder Structure (Inside a Feature)

Each use case (vertical slice) contains **everything it needs** — no crossing folders:

```
Features/Products/CreateProduct/
├── CreateProductCommand.cs         # Input (CQRS command / request)
├── CreateProductHandler.cs         # Business logic (handler)
├── CreateProductValidator.cs       # Validation (FluentValidation)
├── CreateProductEndpoint.cs        # API endpoint (Minimal API / Controller)
├── CreateProductMapper.cs          # Mapping (if needed)
├── CreateProductTests.cs           # Unit/integration tests
└── CreateProductResponse.cs        # Output / result
```

**Benefits:**
- High cohesion: all related code in one place
- Low coupling: changing one use case doesn't touch others
- Easy to delete: remove the folder, feature is gone
- Easy to find: navigate by business intent, not technical role

---

## Naming Conventions

| Element | Convention | Example |
|---------|------------|---------|
| Module/Bounded Context | PascalCase, noun (domain concept) | `Inventory`, `Warehousing`, `Shipping` |
| Feature | PascalCase, noun (aggregate/domain area) | `Products`, `Stock`, `Locations` |
| Use Case | PascalCase, verb+noun (user goal) | `CreateProduct`, `AdjustStock`, `TransferInventory` |
| Command/Request | `VerbNounCommand` / `VerbNounRequest` | `CreateProductCommand` |
| Handler | `VerbNounHandler` | `CreateProductHandler` |
| Endpoint | `VerbNounEndpoint` | `CreateProductEndpoint` |
| Validator | `VerbNounValidator` | `CreateProductValidator` |
| Response/Result | `VerbNounResponse` / `VerbNounResult` | `CreateProductResponse` |

---

## When to Use Which Structure

| Project Size / Complexity | Recommended Structure |
|---------------------------|----------------------|
| Small / Simple (< 10 features) | Flat `Features/` with vertical slices |
| Medium (10–30 features, clear domains) | `Modules/` with Clean Architecture layers inside each |
| Large / Modular Monolith (30+ features, team-owned) | `Modules/` + separate deployable units, strict bounded contexts |

---

## Refactoring Checklist (Traditional → Screaming)

When migrating an existing codebase:

- [ ] Identify bounded contexts / high-level modules (Event Storming helps)
- [ ] Group related features under each module
- [ ] For each feature, list all use cases (commands + queries)
- [ ] Create use case folders with all related files
- [ ] Move Controllers → Endpoints inside use case folders
- [ ] Move Services → Handlers inside use case folders
- [ ] Move Repositories → Persistence inside Infrastructure (or keep in use case if simple)
- [ ] Move Entities/Domain models → Domain layer (or keep in use case if vertical slice)
- [ ] Delete empty technical folders (`Controllers/`, `Services/`, `Repositories/`)
- [ ] Update namespaces to match folder structure
- [ ] Run tests to verify nothing broke

---

## Code Review Guidelines

When reviewing PRs, check:

1. **Does the folder structure scream the business domain?**
   - ❌ `Services/OrderService.cs` → ✅ `Features/Orders/PlaceOrder/PlaceOrderHandler.cs`

2. **Is each use case self-contained?**
   - No reaching across use case folders for shared logic (extract to shared kernel or domain if truly shared)

3. **Are technical concerns at the right level?**
   - Infrastructure (EF config, external API clients) → `Infrastructure/`
   - Domain logic (entities, value objects, domain events) → `Domain/`
   - Use case orchestration → `Application/` or use case folder directly

4. **Is the namespace aligned with folders?**
   - `MyApp.Modules.Inventory.Application.Products.CreateProduct`

---

## Quick Commands

```bash
# Create a new use case folder structure (example)
mkdir -p src/Modules/Inventory/Application/Products/CreateProduct
mkdir -p src/Modules/Inventory/Domain/Products
mkdir -p src/Modules/Inventory/Infrastructure/Persistence/Products

# Or for vertical slice style
mkdir -p src/Features/Products/CreateProduct
```

---

## References

- [Original Article: Screaming Architecture](https://milanjovanovic.tech/blog/screaming-architecture)
- [Uncle Bob's Original Post](https://blog.cleancoder.com/uncle-bob/2011/09/30/Screaming-Architecture.html)
- [Feature Folders in .NET](https://milanjovanovic.tech/blog/feature-folders-dotnet)
- [Vertical Slice Architecture](https://milanjovanovic.tech/blog/vertical-slice-architecture)
- [Bounded Contexts Explained](https://milanjovanovic.tech/blog/bounded-context-ddd-explained)
- [Modular Monolith Architecture Course](https://milanjovanovic.tech/modular-monolith-architecture)

---

## Usage

Invoke this skill when:
- Creating a new feature or use case
- Refactoring existing code to follow screaming architecture
- Reviewing PRs for architectural compliance
- Setting up a new .NET project structure
- Explaining the folder structure to new team members

**Command:** `/skill:screaming-architecture [your request]`