# Leopoldina Game Awards — Registro de Decisões

> Complemento à [Especificação Técnica v1.0](./especificacao.md) (diretriz 13).

Legenda: ✅ decidido

---

## D1. Autenticação ✅

- Cookie do **ASP.NET Core Identity** (não JWT).
- Frontend e API na **mesma origem** via proxy do Vite (`/api` → `http://api:8080`). Elimina CORS em desenvolvimento.
- Cookie `HttpOnly`, `Secure` em produção, `SameSite=Strict`.
- Proteção CSRF (exigência da seção 13) — detalhada no passo de autenticação.

## D2. Ciclo de vida das eleições ✅

Apenas parte do estado é **persistida**; abertura e encerramento são **calculados** pelo relógio do servidor.

| Status persistido | Condição de tempo | Status efetivo (exibido) |
|---|---|---|
| `Scheduled` | agora < `OpensAt` | Agendada |
| `Scheduled` | `OpensAt` ≤ agora < `ClosesAt` | **Aberta** (aceita votos) |
| `Scheduled` | agora ≥ `ClosesAt` | Encerrada — aguardando apuração |
| `Tallied` | — | Apurada |
| `Published` | — | Resultados publicados |
| `Voided` | — | Impugnada (sem votos) |

```mermaid
stateDiagram-v2
    [*] --> Agendada
    Agendada --> Aberta: relógio atinge OpensAt
    Aberta --> Encerrada: relógio atinge ClosesAt
    Encerrada --> Apurada: apuração com votos
    Encerrada --> Impugnada: apuração sem votos
    Apurada --> Publicada: publicação
    Publicada --> [*]
    Impugnada --> [*]
```

- **Apuração:** botão do admin, habilitado somente após `ClosesAt`.
- **Publicação:** botão do admin, habilitado somente após a apuração.
- Na indicação, a apuração **cria as opções da eleição final** com os classificados. O admin define as datas da final depois disso.
- `Voided` é terminal: a categoria fica sem vencedor naquela edição.

## D3. Relógio ✅

- Referência única: **relógio do servidor em UTC** (nunca o do navegador).
- Interface converte para o horário local apenas na exibição.
- O tempo é obtido via `TimeProvider` (abstração nativa do .NET), injetado por DI. Permite testes com tempo simulado (ex.: "avançar o relógio até depois do encerramento").
- Datas só podem ser alteradas enquanto a eleição ainda não abriu.

## D4. Elegibilidade ✅

- **Edição = ano de lançamento.** A edição 2026 considera jogos com `ReleaseYear = 2026`.
- Tabela **`Genres`**; cada jogo pertence a **1 gênero** (`Games.GenreId`, FK obrigatória). Ex.: um jogo de Ação concorre em Melhor Jogo de Ação e nas categorias gerais.
- Categoria possui `GenreId` opcional (FK): com gênero (ex.: Melhor Jogo de Ação) ou **sem filtro** (ex.: Jogo do Ano, Melhor Trilha Sonora).
- Opções elegíveis da indicação = jogos **ativos** + ano da edição + gênero da categoria (se houver).
- **Snapshot:** as opções são geradas ao agendar a eleição e podem ser regeneradas até `OpensAt`; após a abertura ficam congeladas.

## D5. Regras de votação ✅

**Indicação**
- Cada votante **ordena** `min(5, nº de opções)` jogos distintos, do 1º ao 5º. *(Altera a seção 5.6 da especificação, que previa 1 escolha.)*
- **Pontuação:** 1º = 5 pts, 2º = 4, 3º = 3, 4º = 2, 5º = 1 (`pontos = 6 − posição`).
- Classificação por soma de pontos: 5 primeiros; empatados na 5ª posição também avançam.
- Jogo com **0 pontos nunca** é finalista.
- Nenhum voto na eleição → **Impugnada**.

**Final**
- Cada votante escolhe **1 finalista**.
- Mais votado vence; empate em 1º → co-vencedores (mantido da especificação).
- Nenhum voto → **Impugnada**.

## D6. Sigilo dos votos ✅

- `VoterParticipations` registra **quem** votou (com `SubmittedAt`).
- `Ballots` registra **o quê** foi votado — sem `UserId` e **sem horário** (remove a correlação por timestamp).
- IDs de cédulas gerados com **UUID v4 aleatório**. Atenção: o provedor Npgsql gera UUID v7 (ordenado por tempo) por padrão — será sobrescrito explicitamente.
- Nenhuma escolha individual em logs.
- Limitação aceita: ordem física de inserção no PostgreSQL e acesso privilegiado à infraestrutura ainda permitem correlação (não é anonimato criptográfico).

## D7. Imutabilidade no banco ✅

1. **Triggers** que rejeitam `UPDATE` e `DELETE` (por linha) e `TRUNCATE` (por instrução) em `Ballots`, `BallotSelections` e `VoterParticipations`. Criados via migration.
2. **Dois papéis no PostgreSQL:**
   - `lga` (dono do schema): executa migrations.
   - `lga_app` (usado pela API): sem `UPDATE`/`DELETE`/`TRUNCATE` nas tabelas de votos.
3. Chaves estrangeiras das tabelas de votos com `ON DELETE RESTRICT`.
4. Migrations executadas por um serviço *one-shot* no Compose; a API nunca recebe a credencial do dono.

Limitação documentada: um superusuário do banco ainda pode desabilitar triggers. A proteção é contra a aplicação, erros e acesso comum — não contra o dono da infraestrutura.

---

## Mudanças no modelo de dados (vs. especificação 6.x)

**Ballots** — uma cédula por participação

| Campo | Tipo | Observação |
|---|---|---|
| Id | UUID v4 | aleatório |
| VotingRoundId | UUID | FK VotingRounds |

**BallotSelections** — escolhas da cédula (até 5 ordenadas na indicação, 1 na final)

| Campo | Tipo | Observação |
|---|---|---|
| BallotId | UUID | FK composta (BallotId, VotingRoundId) → Ballots |
| VotingRoundId | UUID | garante que a opção é da mesma eleição |
| RoundOptionId | UUID | FK composta (VotingRoundId, RoundOptionId) → RoundOptions |
| Rank | SMALLINT | posição 1–5 (na final, sempre 1) |

- PK `(BallotId, RoundOptionId)` → o mesmo jogo não pode aparecer duas vezes na cédula.
- UNIQUE `(BallotId, Rank)` → a mesma posição não pode ser usada duas vezes.
- CHECK `Rank BETWEEN 1 AND 5`.
- Quantidade exata de escolhas validada no serviço (`min(5, n)` na indicação, 1 na final).

**VotingRounds.Status**: `Scheduled`, `Tallied`, `Published`, `Voided` (+ `TalliedAt`, `ResultsPublishedAt`).

**Genres** (Id, Name UNIQUE) · **Games**: o campo `Genre` (VARCHAR) da especificação vira `GenreId` (FK obrigatória → `Genres`). · **Categories**: + `GenreId` opcional (FK → `Genres`).

---

## Decisões complementares (rodada 2)

| # | Questão | Decisão |
|---|---|---|
| Q1 | Categoria com menos de 5 jogos elegíveis | `min(5, n)` escolhas |
| Q2 | Peso das escolhas da indicação | Ranking: 5, 4, 3, 2, 1 pontos |
| Q3 | Modelo de gênero | Tabela `Genres` (1 gênero por jogo via `Games.GenreId`; FK opcional na categoria) |
| Q4 | Quem dispara a apuração | Botão do admin após o encerramento |
| Q5 | Publicação separada da apuração | Sim, botão do admin |
| Q6 | Quando a final é agendada | Admin agenda após a apuração da indicação |
| Q7 | Contagem da indicação é pública? | Não; apenas a lista de finalistas |