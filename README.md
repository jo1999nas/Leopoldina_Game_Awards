# Leopoldina Game Awards

Plataforma de premiação de videogames com votação em duas etapas.

## Requisitos
- Docker e Docker Compose

## Como executar
```bash
cp .env.example .env   # ajuste as senhas
docker compose up --build
```
- API: http://localhost:8080/api/health
- OpenAPI: http://localhost:8080/openapi/v1.json
- Frontend: http://localhost:5173

## Banco de dados
- O PostgreSQL utiliza dois papéis distintos, criados na primeira inicialização por `db/init/01-create-app-role.sh`:
  - `POSTGRES_USER` (`lga`): dono do schema, usado exclusivamente pelo serviço `migrate` para aplicar migrations.
  - `APP_DB_USER` (`lga_app`): usado pela API em tempo de execução, com privilégios mínimos (sem permissão para alterar o schema nem modificar/excluir votos).
- As migrations rodam automaticamente no serviço *one-shot* `migrate` antes de a API subir.
- Caso altere `POSTGRES_USER`, `POSTGRES_DB`, `APP_DB_USER` ou `APP_DB_PASSWORD` no `.env`, recrie o volume do banco para que o script de inicialização rode novamente:
  ```bash
  docker compose down -v
  ```

## Testes
```bash
docker compose run --rm -e TEST_DB_PASSWORD="$(grep'^POSTGRES_PASSWORD=' .env | cut -d= -f2-)" api dotnet test

```

## Convenções
- Comandos `dotnet` e `npm` devem ser executados via container.
- Commits seguem Conventional Commits.