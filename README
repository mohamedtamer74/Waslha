# Wasalha (وصلها)

Delivery management platform for merchants, couriers, accountants and admins. ASP.NET Core 8 Web API with a layered architecture, plus an Angular 19 web app with an Arabic (RTL) interface.

## What it does

The web app has a separate workspace per role:

- **Admin**: delivery areas (governorates, cities, areas), order dispatch to couriers, order tracking, operational reports, collections and settlements, wallets, company delivery profit, users, roles, businesses and business fields.
- **Merchant**: manage businesses, create orders, follow orders and returns, reports, financial account, business fields, employees.
- **Merchant employee**: create and follow orders and returns for the businesses assigned to them.
- **Accountant**: wallets, collections and settlements, financial reports, company profit.
- **Courier**: assigned orders, returns, live location, earnings and cash collection.

Order and delivery flow:

- Order statuses: Pending, Out For Delivery (assigned to a courier), In Progress, Delivered, Returned To Merchant, Cancelled.
- Payment methods per order: Online, full cash to the courier, or cash for the delivery fee only.
- Courier earning methods: wallet system or per order.
- Delivery attempts, return orders with their own attempts, and order transfers.
- Order status history and wallet transactions.
- Push notifications through an FCM service.

## Tech stack

| Layer | Technology |
|-------|------------|
| API | ASP.NET Core 8, JWT bearer authentication, Swagger, Mapster |
| Data | Entity Framework Core 9, SQL Server, migrations |
| Frontend | Angular 19, TanStack Query, Chart.js, Leaflet, Angular CDK |
| UI language | Arabic (RTL), with a language switch |

## Project structure

```
Wasalha.Api              Web API: controllers, JWT, Swagger, localization
Wasalha.Web              Angular app
Templete.Application     Services, DTOs, mapping, localization
Templete.Domain          Entities and interfaces
Templete.Infrastructure  EF Core, repositories, migrations, seed data, middleware
Templete.core            Shared enums and constants
```

## Getting started

Requirements: .NET 8 SDK, SQL Server, Node.js and npm.

### Backend

1. Create `Wasalha.Api/appsettings.json` with these keys (the real values are not committed):
   - `ConnectionStrings:DefaultConnection`
   - `JWT:Key`, `JWT:Issuer`, `JWT:Audience`, `JWT:DurationInMinutes`
2. Apply the migrations and run:

```bash
dotnet ef database update --project Templete.Infrastructure --startup-project Wasalha.Api
dotnet run --project Wasalha.Api
```

Locally the API listens on `https://localhost:7080` and `http://localhost:5055`.

### Frontend

```bash
cd Wasalha.Web
npm ci
npm start
```

The app runs on `http://localhost:4200` and proxies `/api` to `https://localhost:7080`. To use another backend address, set `WASALHA_API_TARGET` before `npm start`.

## Notes

- Never commit real connection strings or JWT keys. Use user secrets or environment variables.
