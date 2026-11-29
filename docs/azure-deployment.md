# Azure Deployment Guide: XYZ Events Management System

This document outlines the step-by-step provisioning and configuration checklist for hosting the XYZ Events Platform on Microsoft Azure.

## 1. Prerequisites and Resource Group

1. Azure Subscription (Free, Student, or Pay-As-You-Go).
2. Azure CLI or Azure Portal access.
3. Create Resource Group:
   ```bash
   az group create --name rg-xyzevents-prod --location eastus
   ```

## 2. Azure SQL Database Provisioning

1. Create Azure SQL Logical Server:
   ```bash
   az sql server create \
     --name sql-xyzevents-prod \
     --resource-group rg-xyzevents-prod \
     --location eastus \
     --admin-user sqladminuser \
     --admin-password 'YourComplexSqlPassword2026!'
   ```
2. Configure Firewall to allow Azure Services:
   ```bash
   az sql server firewall-rule create \
     --resource-group rg-xyzevents-prod \
     --server sql-xyzevents-prod \
     --name AllowAzureServices \
     --start-ip-address 0.0.0.0 \
     --end-ip-address 0.0.0.0
   ```
3. Create Database (Basic/Free tier friendly):
   ```bash
   az sql db create \
     --resource-group rg-xyzevents-prod \
     --server sql-xyzevents-prod \
     --name XyzEventsDb \
     --edition Basic
   ```

## 3. Azure App Service Provisioning

1. Create App Service Plan (Free F1 or Basic B1):
   ```bash
   az appservice plan create \
     --name plan-xyzevents-prod \
     --resource-group rg-xyzevents-prod \
     --sku B1 \
     --is-linux false
   ```
2. Create Web App:
   ```bash
   az webapp create \
     --name xyz-events-api \
     --resource-group rg-xyzevents-prod \
     --plan plan-xyzevents-prod
   ```

## 4. Application Settings Configuration (Never in Source Control)

Set all secrets and production variables in Azure App Service Configuration:

| Setting Name | Purpose | Example Value |
| :--- | :--- | :--- |
| `ConnectionStrings:DefaultConnection` | Azure SQL Connection String | `Server=tcp:sql-xyzevents-prod.database.windows.net,1433;Initial Catalog=XyzEventsDb;Persist Security Info=False;User ID=sqladminuser;Password=...;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;` |
| `Jwt:Secret` | 256-bit HMAC signing key | `[Secure-Random-Key-At-Least-64-Characters]` |
| `Jwt:Issuer` | JWT Issuer Claim | `XyzEventsAPI` |
| `Jwt:Audience` | JWT Audience Claim | `XyzEventsClient` |
| `SuperAdmin:Email` | Seed SuperAdmin login | `admin@xyzevents.com` |
| `SuperAdmin:Password` | Seed SuperAdmin password | `[SecureAdminPassword]` |
| `Cors:AllowedOrigins__0` | Production UI Domain | `https://xyz-events-api.azurewebsites.net` |
| `APPLICATIONINSIGHTS_CONNECTION_STRING` | App Insights telemetry key | `InstrumentationKey=...` |

## 5. Deployment Verification Checklist

- [ ] Database migrations applied successfully on startup
- [ ] `/health` endpoint returns `200 OK`
- [ ] Swagger UI accessible at `/swagger`
- [ ] React SPA root `/` loads index.html without errors
- [ ] SuperAdmin login verifies with seed credentials
- [ ] Custom domain and SSL certificate bound to Azure Web App
