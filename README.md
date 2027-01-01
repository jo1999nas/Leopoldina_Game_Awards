# Leopoldina Game Awards

[![CI](https://github.com/jo1999nas/Leopoldina_Game_Awards/actions/workflows/ci.yml/badge.svg)](https://github.com/jo1999nas/Leopoldina_Game_Awards/actions/workflows/ci.yml)

Plataforma web Full Stack para organização de premiações de videogames com votação em duas etapas (**Indicação** e **Final**), com separação lógica entre identidade do votante e cédula, e imutabilidade dos votos garantida no banco de dados.

## Como funciona a premiação
1. **Indicação (1ª etapa):** votantes cadastrados escolhem e ordenam até 5 jogos elegíveis (por ano da edição e gênero da categoria), atribuindo de 5 a 1 pontos. Os 5 jogos mais bem pontuados (e eventuais empatados na 5ª posição) avançam para a final.
2. **Final (2ª etapa):** votantes escolhem 1 jogo entre os finalistas. Após a apuração e publicação pelo administrador, o mais votado (ou co-vencedores em caso de empate) é declarado campeão.
3. **Separação de papéis:** administradores organizam o catálogo, edições, datas e apurações, mas não participam das votações; apenas contas com papel `Voter` podem votar.

## Stack
- **Backend:** C# / .NET 10 (ASP.NET Core Web API, EF Core, ASP.NET Core Identity)
- **Frontend:** React 19, TypeScript, Vite, Tailwind CSS
- **Banco de dados:** PostgreSQL 17
- **Infraestrutura:** Docker e Docker Compose

## Requisitos
- Docker e Docker Compose

## Como executar

### Início rápido (recomendado)
```bash
./start.sh
```
O script verifica o Docker, gera o `.env` automaticamente (se ainda não existir) com senhas aleatórias e UID/GID locais, sobe os containers e exibe as URLs de acesso e as credenciais do administrador inicial.

### Passo a passo manual
1. Crie o arquivo `.env` a partir do exemplo e ajuste as senhas:
   ```bash
   cp .env.example .env
   ```
2. Suba os serviços:
   ```bash
   docker compose up --build
   ```

### URLs locais
- **Frontend:** http://localhost:5173
- **API Health:** http://localhost:8080/api/health
- **OpenAPI:** http://localhost:8080/openapi/v1.json

> O administrador inicial é criado automaticamente na subida da API usando `SEED_ADMIN_EMAIL`, `SEED_ADMIN_USERNAME` e `SEED_ADMIN_PASSWORD` do `.env`.

## Banco de dados e segurança
- **Autenticação e CSRF:** cookies `HttpOnly` e `SameSite=Strict` do ASP.NET Core Identity, com proteção antiforgery (`X-XSRF-TOKEN`) e proxy do Vite em desenvolvimento.
- **Sigilo lógico e imutabilidade:** `VoterParticipations` registra apenas *quem* votou e *quando*; `Ballots` e `BallotSelections` registram *o que* foi votado (sem `UserId`, sem timestamp e com UUID v4 aleatório), gravados na mesma transação atômica. Triggers no PostgreSQL bloqueiam `UPDATE`, `DELETE` e `TRUNCATE` nessas tabelas.
- **Privilégios mínimos:** `db/init/01-create-app-role.sh` cria dois papéis no Postgres:
  - `POSTGRES_USER` (`lga`): dono do schema, usado exclusivamente pelo serviço *one-shot* `migrate` para aplicar migrations.
  - `APP_DB_USER` (`lga_app`): usado pela API em tempo de execução, sem permissão de alterar o schema e sem `UPDATE`, `DELETE` ou `TRUNCATE` nas tabelas de votos.
- Caso altere as credenciais do banco no `.env`, recrie o volume:
  ```bash
  docker compose down -v
  ```

## Testes e build

### Backend (xUnit + WebApplicationFactory + PostgreSQL)
Crie o banco de testes (apenas na primeira vez):
```bash
docker compose exec db createdb -U lga lga_test
```
Execute a suíte de testes de integração:
```bash
docker compose run --rm -e TEST_DB_PASSWORD="$(grep '^POSTGRES_PASSWORD=' .env | cut -d= -f2-)" api dotnet test
```

### Frontend (lint e build)
```bash
docker compose run --rm web npm run lint
docker compose run --rm web npm run build
```

## Documentação adicional
- [Especificação Técnica v1.0](docs/especificacao.md)
- [Registro de Decisões de Arquitetura](docs/decisoes.md)

## Convenções
- Comandos `dotnet` e `npm` devem ser executados via container.
- Commits seguem Conventional Commits.