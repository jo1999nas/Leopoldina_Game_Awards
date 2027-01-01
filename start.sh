#!/usr/bin/env bash
set -euo pipefail

echo "=== Leopoldina Game Awards ==="

if ! command -v docker >/dev/null 2>&1; then
  echo "Erro: Docker não encontrado. Instale o Docker antes de continuar."
  exit 1
fi

if ! docker compose version >/dev/null 2>&1; then
  echo "Erro: Docker Compose (plugin) não encontrado."
  exit 1
fi

if ! docker info >/dev/null 2>&1; then
  echo "Erro: O daemon do Docker não está rodando. Inicie o Docker e tente novamente."
  exit 1
fi

gen_pass() {
  local raw
  raw=$(LC_ALL=C tr -dc 'A-Za-z0-9' </dev/urandom 2>/dev/null | head -c 14 || true)
  echo "Lga1${raw}"
}

created_env=false
if [ ! -f .env ]; then
  echo "Criando arquivo .env a partir de .env.example..."
  cp .env.example .env

  pg_pass=$(gen_pass)
  app_pass=$(gen_pass)
  admin_pass=$(gen_pass)
  uid=$(id -u)
  gid=$(id -g)

  sed -i "s|^POSTGRES_PASSWORD=.*|POSTGRES_PASSWORD=${pg_pass}|" .env
  sed -i "s|^APP_DB_PASSWORD=.*|APP_DB_PASSWORD=${app_pass}|" .env
  sed -i "s|^SEED_ADMIN_PASSWORD=.*|SEED_ADMIN_PASSWORD=${admin_pass}|" .env
  sed -i "s|^HOST_UID=.*|HOST_UID=${uid}|" .env
  sed -i "s|^HOST_GID=.*|HOST_GID=${gid}|" .env
  created_env=true
fi

echo "Subindo containers (db, migrate, api, web)..."
docker compose up --build -d

echo "Aguardando a API ficar saudável..."
for i in $(seq 1 40); do
  if curl -fsS http://localhost:8080/api/health >/dev/null 2>&1; then
    break
  fi
  sleep 2
done

echo ""
echo "Aplicação pronta!"
echo "  Frontend: http://localhost:5173"
echo "  API Health: http://localhost:8080/api/health"
echo "  OpenAPI: http://localhost:8080/openapi/v1.json"

if [ "$created_env" = true ]; then
  admin_email=$(grep '^SEED_ADMIN_EMAIL=' .env | cut -d= -f2-)
  echo ""
  echo "Credenciais do Administrador inicial (salvas em .env):"
  echo "  E-mail: ${admin_email}"
  echo "  Senha:  ${admin_pass}"
fi

echo ""
echo "Comandos úteis:"
echo "  Ver logs:  docker compose logs -f"
echo "  Parar:     docker compose down"