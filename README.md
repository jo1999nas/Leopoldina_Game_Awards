# Leopoldina Game Awards

Plataforma de premiação de videogames com votação em duas etapas.

## Requisitos
- Docker e Docker Compose

## Como executar
```bash
cp .env.example .env   # ajuste a senha
docker compose up --build
```
- API: http://localhost:8080/api/health
- OpenAPI: http://localhost:8080/openapi/v1.json
- Frontend: http://localhost:5173

## Testes
```bash
docker compose run --rm --no-deps api dotnet test
```

## Convenções
- Comandos `dotnet` e `npm` devem ser executados via container.
- Commits seguem Conventional Commits.