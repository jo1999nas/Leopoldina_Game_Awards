# Leopoldina Game Awards

Plataforma web Full Stack para organização de premiações de videogames com votação em duas etapas (**Indicação** e **Final**), com separação lógica entre identidade do votante e cédula, e imutabilidade dos votos garantida no banco de dados.

## Stack
- **Backend:** C# / .NET 10 (ASP.NET Core Web API, EF Core, ASP.NET Core Identity)
- **Frontend:** React 19, TypeScript, Vite, Tailwind CSS
- **Banco de dados:** PostgreSQL 17
- **Infraestrutura:** Docker e Docker Compose

## Requisitos
- Docker e Docker Compose

## Como executar
1. Crie o arquivo `.env` a partir do exemplo e ajuste as senhas:
   ```bash
   cp .env.example .env
   ```
2. Suba os serviços:
   ```bash
   docker compose up --build
   ```
3. Acesse:
   - **Frontend:** http://localhost:5173
   - **API Health:** http://localhost:8080/api/health
   - **OpenAPI:** http://localhost:8080/openapi/v1.json

> O administrador inicial é criado automaticamente na subida da API usando `SEED_ADMIN_EMAIL`, `SEED_ADMIN_USERNAME` e `SEED_ADMIN_PASSWORD` do `.env`.

## Banco de dados e segurança
- O PostgreSQL utiliza dois papéis criados na primeira inicialização por `db/init/01-create-app-role.sh`:
  - `POSTGRES_USER` (`lga`): dono do schema, usado exclusivamente pelo serviço *one-shot* `migrate` para aplicar migrations.
  - `APP_DB_USER` (`lga_app`): usado pela API em tempo de execução, com privilégios mínimos (sem permissão para alterar o schema e sem `UPDATE`, `DELETE` ou `TRUNCATE` em `VoterParticipations`, `Ballots` e `BallotSelections`).
- Caso altere as credenciais do banco no `.env`, recrie o volume:
  ```bash
  docker compose down -v
  ```

## Testes
Crie o banco de testes (apenas na primeira vez):
```bash
docker compose exec db createdb -U lga lga_test
```
Execute a suíte de testes de integração (`xUnit` + `WebApplicationFactory` + PostgreSQL):
```bash
docker compose run --rm -e TEST_DB_PASSWORD="$(grep '^POSTGRES_PASSWORD=' .env | cut -d= -f2-)" api dotnet test
```

## Documentação adicional
- [Especificação Técnica v1.0](docs/especificacao.md)
- [Registro de Decisões de Arquitetura](docs/decisoes.md)

## Convenções
- Comandos `dotnet` e `npm` devem ser executados via container.
- Commits seguem Conventional Commits.