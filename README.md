# Balcão

SaaS multiempresa para pequenos negócios. Cada empresa (hamburgueria, academia, loja de material de construção, imobiliária) tem a sua conta, liga só os módulos que usa (pedidos, estoque, agenda, financeiro, relatórios) e vê só os próprios dados, mesmo com todas as empresas no mesmo banco.

Projeto de portfólio full stack com foco em C#/.NET.

**Status:** em construção, etapa 1 de 8 (empresa, login e clientes).

## Stack

- **API:** ASP.NET Core (.NET 10) em camadas (Api, Application, Domain, Infrastructure)
- **Banco:** PostgreSQL com EF Core
- **Front:** Next.js, TypeScript, Tailwind, shadcn/ui e TanStack Query
- **Infra:** Docker, docker-compose e GitHub Actions

## Como rodar (até aqui)

Pré-requisitos: Docker Desktop e .NET SDK 10.

```powershell
Copy-Item .env.example .env
docker compose up -d
docker compose ps
```

O PostgreSQL fica disponível em `localhost:5433`.
