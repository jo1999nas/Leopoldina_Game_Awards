# Leopoldina Game Awards
## Documento de Especificação Técnica e Arquitetura

**Versão:** 1.0  
**Status:** Documento inicial do projeto  
**Tipo:** Sistema Web Full Stack  
**Objetivo:** Gerenciamento de premiações de videogames com votação democrática, sigilosa e em duas etapas.

---

# 1. Visão geral do projeto

O Leopoldina Game Awards (LGA) é uma plataforma web para organização de premiações de videogames.

O sistema permitirá o cadastro de jogos, personagens, categorias e usuários, além do gerenciamento de eleições para determinar os vencedores de cada categoria.

A premiação funcionará por meio de duas etapas de votação:

1. **Indicação:** os usuários votam nos jogos que consideram merecedores de concorrer em determinada categoria. Os cinco jogos mais votados avançam para a final.
2. **Votação final:** os usuários escolhem um dos cinco finalistas. O jogo com mais votos é declarado vencedor da categoria.

O sistema deverá preservar o sigilo dos votos, impedir votos duplicados e garantir que nenhum usuário, incluindo administradores, consiga alterar votos já registrados por meio da aplicação.

O projeto também deverá servir como demonstração de conhecimentos de desenvolvimento Full Stack, engenharia de software, modelagem relacional, APIs REST, autenticação, autorização, Docker e desenvolvimento de interfaces modernas.

# 2. Objetivos do sistema

## 2.1. Objetivos funcionais

- Manter um catálogo de videogames.
- Manter um catálogo de personagens associados aos respectivos jogos.
- Permitir o cadastro de categorias de premiação.
- Permitir a criação de edições anuais da premiação.
- Permitir o agendamento de votações.
- Realizar eleições de indicação e votação final.
- Selecionar automaticamente os cinco jogos mais votados na primeira etapa.
- Impedir que um usuário vote mais de uma vez na mesma etapa.
- Preservar o sigilo das escolhas individuais.
- Exibir os vencedores de cada categoria.
- Permitir o gerenciamento do sistema por administradores.

## 2.2. Objetivos não funcionais

- Código organizado, legível e de fácil manutenção.
- Separação entre frontend, backend e banco de dados.
- API REST com validações no servidor.
- Persistência relacional e integridade referencial.
- Autenticação e autorização.
- Ambiente reproduzível utilizando Docker.
- Interface responsiva.
- Possibilidade de expansão para futuras edições.
- Testabilidade das regras de negócio.

# 3. Stack tecnológica

A stack inicial será composta pelas seguintes tecnologias:

| Camada | Tecnologia |
|---|---|
| Backend | C# / ASP.NET Core Web API |
| Framework | .NET 10 |
| Frontend | React |
| Linguagem frontend | TypeScript |
| Build frontend | Vite |
| Estilização | Tailwind CSS |
| Componentes visuais | shadcn/ui |
| Banco de dados | PostgreSQL |
| ORM | Entity Framework Core |
| Autenticação | ASP.NET Core Identity |
| Infraestrutura local | Docker |
| Orquestração | Docker Compose |
| Versionamento | Git |
| Padrão de commits | Conventional Commits |

O backend será responsável por todas as regras de negócio. O frontend não deverá implementar regras de autorização ou validações críticas de votação.

# 4. Perfis de usuário

O sistema terá inicialmente dois perfis.

## 4.1. Votante (Voter)

Usuário comum, responsável por participar das eleições.

Permissões:

- Criar uma conta.
- Realizar login e logout.
- Consultar jogos e categorias.
- Consultar eleições disponíveis.
- Participar das votações abertas.
- Consultar os indicados.
- Consultar os resultados publicados.

Restrições:

- Não pode cadastrar ou editar jogos.
- Não pode cadastrar ou editar categorias.
- Não pode criar ou administrar eleições.
- Não pode consultar votos individuais de outros usuários.
- Não pode modificar ou excluir um voto já registrado.

## 4.2. Administrador (Admin)

Responsável pelo gerenciamento da plataforma.

Permissões:

- Cadastrar, consultar, editar e desativar jogos.
- Cadastrar, consultar, editar e desativar personagens.
- Cadastrar e gerenciar categorias.
- Criar edições da premiação.
- Criar e agendar eleições.
- Configurar datas de abertura e encerramento.
- Encerrar e apurar eleições.
- Publicar resultados.
- Consultar informações administrativas e estatísticas agregadas.

Restrições:

- Não pode modificar votos registrados.
- Não pode excluir votos registrados.
- Não pode consultar a identidade associada a uma escolha.
- Não pode votar em nome de outros usuários.

A autorização deverá ser aplicada no backend, independentemente da interface apresentada ao usuário.

# 5. Regras de negócio

## 5.1. Catálogo de jogos

Cada jogo deverá possuir:

- Identificador único.
- Nome.
- Ano do primeiro lançamento.
- Gênero.
- Status (ativo/inativo).

O ano de lançamento deverá representar o primeiro lançamento comercial do jogo, independentemente de relançamentos, remakes ou versões posteriores.

Um jogo inativo não poderá ser incluído em novas eleições, mas deverá continuar disponível para consultas históricas.

Jogos associados a eleições ou votos históricos não deverão ser excluídos fisicamente do banco.

## 5.2. Catálogo de personagens

Cada personagem deverá possuir:

- Identificador único.
- Nome.
- Identificador do jogo de origem.

Relacionamento:

- Um jogo pode possuir vários personagens.
- Um personagem pertence a exatamente um jogo.

A funcionalidade será prevista na modelagem, mas não será obrigatória no primeiro MVP.

## 5.3. Categorias

Exemplos:

- Melhor Jogo do Ano.
- Melhor Jogo de Ação.
- Melhor RPG.
- Melhor Jogo de Aventura.
- Melhor Personagem.
- Melhor Trilha Sonora.

Cada categoria possuirá identificador, nome, descrição e status.

Uma categoria poderá existir em diversas edições da premiação.

## 5.4. Edições da premiação

O sistema deverá permitir diferentes edições anuais.

Exemplo:

- Leopoldina Game Awards 2025.
- Leopoldina Game Awards 2026.
- Leopoldina Game Awards 2027.

Cada edição poderá possuir diversas categorias.

Uma categoria poderá participar de várias edições.

A combinação entre edição e categoria deverá ser única.

## 5.5. Eleições

Cada categoria de uma edição terá duas eleições independentes:

- NOMINATION: votação de indicação.
- FINAL: votação para escolha do vencedor.

Cada eleição deverá possuir:

- Identificador.
- Categoria e edição associadas.
- Tipo de eleição.
- Data e hora de abertura.
- Data e hora de encerramento.
- Status.

As datas serão armazenadas em UTC. A interface poderá apresentá-las no horário local do usuário.

### Estados de uma eleição

- SCHEDULED: agendada.
- OPEN: aberta.
- CLOSED: encerrada.
- RESULTS_PUBLISHED: resultados publicados.

Uma eleição somente aceitará votos quando:

- Seu status permitir participação.
- A data e hora atual forem iguais ou posteriores à abertura.
- A data e hora atual forem anteriores ao encerramento.

O backend deverá verificar essas condições em toda tentativa de votação.

Não será necessário depender de um processo automático para abrir ou encerrar eleições: a elegibilidade poderá ser calculada a partir das datas e do status persistido.

## 5.6. Primeira etapa: indicação

Durante a etapa de indicação:

1. Todos os jogos ativos e elegíveis estarão disponíveis para votação.
2. Cada votante poderá escolher exatamente um jogo por eleição.
3. O voto será registrado de maneira definitiva.
4. O votante não poderá alterar sua escolha.
5. O sistema contabilizará os votos.
6. Após o encerramento, os cinco jogos mais votados serão classificados como finalistas.

O conjunto de jogos disponíveis deverá ser registrado como uma fotografia (snapshot) no momento da preparação da eleição, evitando alterações nas opções durante uma votação em andamento.

### Classificação

A classificação deverá considerar a quantidade de votos recebidos por cada jogo.

Os cinco jogos mais votados avançarão para a final.

Em caso de empate na quinta posição, todos os jogos empatados nessa posição avançarão. Portanto, excepcionalmente, a final poderá ter mais de cinco concorrentes.

A apuração somente poderá ocorrer depois do encerramento da eleição.

## 5.7. Segunda etapa: votação final

Após a apuração da indicação:

1. O sistema criará as opções da eleição final com os jogos classificados.
2. A eleição final poderá ser agendada pelo administrador.
3. Cada votante poderá escolher exatamente um finalista.
4. O voto será definitivo e imutável.
5. Após o encerramento, o sistema calculará a classificação final.

O jogo com mais votos será declarado vencedor.

Em caso de empate na primeira posição, os jogos empatados serão declarados co-vencedores. Essa regra evita decisões discricionárias posteriores.

## 5.8. Sigilo e integridade dos votos

Esta é uma das regras mais importantes do projeto.

O sistema deverá impedir a associação direta entre um usuário e sua escolha.

A arquitetura deverá separar duas informações:

**Participação:**

Registra que um usuário participou de determinada eleição.

**Cédula de votação (Ballot):**

Registra qual opção recebeu um voto, sem armazenar o identificador do usuário.

As duas informações deverão ser persistidas na mesma transação do banco de dados.

Deverá existir uma restrição de unicidade para a combinação de usuário e eleição na tabela de participações.

O registro da participação deverá ocorrer antes ou em conjunto com a gravação da cédula, dentro de uma transação atômica.

Caso qualquer operação falhe, toda a transação deverá sofrer rollback.

Isso garante que:

- Um usuário não consiga votar duas vezes na mesma eleição.
- Um voto não seja registrado sem a participação correspondente.
- Uma participação não seja registrada sem o voto correspondente.
- Não exista uma relação direta entre usuário e opção escolhida.

**Limitação importante:** essa arquitetura fornece separação lógica entre identidade e voto, mas não constitui anonimato criptográfico absoluto. Logs, horários, metadados, acesso direto ao banco e comprometimento da infraestrutura ainda podem permitir correlação. O sistema não deverá registrar escolhas individuais em logs.

# 6. Modelo de dados

O banco será relacional, utilizando PostgreSQL.

O modelo inicial deverá contemplar as seguintes entidades.

## 6.1. Games

| Campo | Tipo | Descrição |
|---|---|---|
| Id | UUID | Identificador |
| Name | VARCHAR | Nome do jogo |
| ReleaseYear | INTEGER | Ano do primeiro lançamento |
| Genre | VARCHAR | Gênero |
| IsActive | BOOLEAN | Status |

## 6.2. Characters

| Campo | Tipo | Descrição |
|---|---|---|
| Id | UUID | Identificador |
| Name | VARCHAR | Nome do personagem |
| GameId | UUID | FK para Games |

## 6.3. Users

Gerenciada preferencialmente pelo ASP.NET Core Identity.

Deverá contemplar:

- Id.
- UserName.
- Email.
- PasswordHash.
- Informações de autenticação.
- Status da conta.

Os papéis deverão ser gerenciados pelo sistema de autorização do Identity.

## 6.4. Categories

| Campo | Tipo | Descrição |
|---|---|---|
| Id | UUID | Identificador |
| Name | VARCHAR | Nome da categoria |
| Description | TEXT | Descrição |
| IsActive | BOOLEAN | Status |

## 6.5. AwardEditions

| Campo | Tipo | Descrição |
|---|---|---|
| Id | UUID | Identificador |
| Year | INTEGER | Ano da edição |
| Name | VARCHAR | Nome de exibição |
| CreatedAt | TIMESTAMP | Data de criação |

O ano deverá ser único.

## 6.6. CategoryAwards

Representa a participação de uma categoria em determinada edição.

| Campo | Tipo | Descrição |
|---|---|---|
| Id | UUID | Identificador |
| AwardEditionId | UUID | FK para AwardEditions |
| CategoryId | UUID | FK para Categories |

Deverá existir uma restrição UNIQUE para AwardEditionId + CategoryId.

## 6.7. VotingRounds

Representa uma das etapas de votação de uma categoria.

| Campo | Tipo | Descrição |
|---|---|---|
| Id | UUID | Identificador |
| CategoryAwardId | UUID | FK para CategoryAwards |
| Type | ENUM | NOMINATION ou FINAL |
| OpensAt | TIMESTAMPTZ | Abertura |
| ClosesAt | TIMESTAMPTZ | Encerramento |
| Status | ENUM | Estado da eleição |
| ResultsPublishedAt | TIMESTAMPTZ | Publicação |

Deverá existir apenas uma eleição de cada tipo para cada CategoryAward.

## 6.8. RoundOptions

Representa os jogos disponíveis para votação em uma eleição.

| Campo | Tipo | Descrição |
|---|---|---|
| Id | UUID | Identificador |
| VotingRoundId | UUID | FK para VotingRounds |
| GameId | UUID | FK para Games |

Deverá existir uma restrição UNIQUE para VotingRoundId + GameId.

Na indicação, conterá os jogos elegíveis.

Na final, conterá os jogos classificados.

## 6.9. VoterParticipations

Registra a participação de cada usuário em uma eleição, sem armazenar sua escolha.

| Campo | Tipo | Descrição |
|---|---|---|
| Id | UUID | Identificador |
| VotingRoundId | UUID | FK para VotingRounds |
| UserId | UUID | FK para Users |
| SubmittedAt | TIMESTAMPTZ | Momento da participação |

Deverá existir uma restrição UNIQUE para VotingRoundId + UserId.

## 6.10. Ballots

Registra os votos sem identificação do votante.

| Campo | Tipo | Descrição |
|---|---|---|
| Id | UUID | Identificador |
| VotingRoundId | UUID | FK para VotingRounds |
| RoundOptionId | UUID | FK para RoundOptions |
| SubmittedAt | TIMESTAMPTZ | Momento do voto |

A tabela não deverá possuir UserId nem qualquer referência direta a VoterParticipations.

A consistência entre VotingRoundId e RoundOptionId deverá ser garantida por chave estrangeira composta ou outra restrição equivalente.

## 6.11. Relacionamentos principais

- Games 1:N Characters.
- AwardEditions 1:N CategoryAwards.
- Categories 1:N CategoryAwards.
- CategoryAwards 1:N VotingRounds.
- VotingRounds 1:N RoundOptions.
- Games 1:N RoundOptions.
- VotingRounds 1:N VoterParticipations.
- Users 1:N VoterParticipations.
- VotingRounds 1:N Ballots.
- RoundOptions 1:N Ballots.

**Importante:** não deverá existir relacionamento entre Users e Ballots.

Os resultados serão calculados por consultas agregadas aos registros de Ballots. Não será necessário armazenar a quantidade de votos em cada jogo como fonte primária da verdade.

# 7. Arquitetura do backend

O backend deverá ser implementado utilizando ASP.NET Core Web API.

Responsabilidades:

- Autenticação.
- Autorização.
- Gerenciamento de usuários.
- Gerenciamento de jogos e personagens.
- Gerenciamento de categorias e edições.
- Gerenciamento das eleições.
- Registro de participações e votos.
- Apuração.
- Publicação de resultados.

## 7.1. Organização sugerida

```text
backend/
├── Controllers/
├── Models/
├── DTOs/
├── Services/
├── Data/
├── Migrations/
├── Middleware/
├── Validators/
├── Extensions/
├── Program.cs
└── appsettings.json
```

A estrutura deverá permanecer simples, sem introduzir complexidade arquitetural desnecessária.

Regras de negócio deverão ficar em serviços, não diretamente nos Controllers.

Entidades de persistência não deverão ser expostas diretamente nas respostas da API. Utilizar DTOs.

## 7.2. Regras de implementação

- Utilizar Entity Framework Core.
- Utilizar migrations para evolução do banco.
- Utilizar Dependency Injection.
- Implementar validação de entradas.
- Utilizar transações nas operações críticas.
- Implementar tratamento consistente de erros.
- Utilizar async/await nas operações de I/O.
- Proteger endpoints administrativos com autorização por papel.
- Garantir que a API não permita alterações de votos já registrados.

# 8. Endpoints previstos

Os endpoints abaixo são uma proposta inicial. Poderão ser refinados durante a implementação.

## 8.1. Autenticação

```http
POST /api/auth/register
POST /api/auth/login
POST /api/auth/logout
GET  /api/auth/me
```

## 8.2. Jogos

```http
GET    /api/games
GET    /api/games/{id}
POST   /api/games
PUT    /api/games/{id}
PATCH  /api/games/{id}/status
```

POST, PUT e PATCH exigem Admin.

## 8.3. Personagens

```http
GET    /api/characters
GET    /api/characters/{id}
POST   /api/characters
PUT    /api/characters/{id}
```

## 8.4. Categorias

```http
GET    /api/categories
GET    /api/categories/{id}
POST   /api/categories
PUT    /api/categories/{id}
```

## 8.5. Edições

```http
GET    /api/editions
GET    /api/editions/{id}
POST   /api/editions
POST   /api/editions/{id}/categories
```

## 8.6. Eleições

```http
GET    /api/elections
GET    /api/elections/{id}
POST   /api/elections
PUT    /api/elections/{id}/schedule
POST   /api/elections/{id}/close
POST   /api/elections/{id}/tally
POST   /api/elections/{id}/publish-results
```

Operações administrativas exigem Admin.

## 8.7. Votação

```http
GET  /api/elections/{id}/options
GET  /api/elections/{id}/participation
POST /api/elections/{id}/vote
```

O endpoint POST deverá receber apenas o identificador da opção escolhida.

Exemplo:

```json
{
  "roundOptionId": "UUID"
}
```

O servidor deverá identificar o usuário autenticado, validar a eleição e registrar a participação e o voto.

O cliente nunca poderá enviar um UserId para definir em nome de quem está votando.

## 8.8. Resultados

```http
GET /api/elections/{id}/results
GET /api/editions/{id}/results
GET /api/categories/{id}/winners
```

Resultados não publicados não deverão ser expostos publicamente.

# 9. Arquitetura do frontend

O frontend será implementado utilizando React, TypeScript e Vite.

A interface deverá possuir identidade visual própria, com temática de premiação de videogames.

Direção visual sugerida:

- Tema predominantemente escuro.
- Elementos em dourado para premiações e destaques.
- Cards para jogos e finalistas.
- Tipografia moderna.
- Interface responsiva.
- Navegação simples.
- Destaque visual para os vencedores.

Utilizar Tailwind CSS e shadcn/ui para acelerar a implementação.

## 9.1. Páginas públicas

- Home.
- Catálogo de jogos.
- Categorias.
- Edições da premiação.
- Página de indicados.
- Resultados.
- Página de vencedores.
- Login.
- Cadastro.

## 9.2. Área do votante

- Dashboard.
- Eleições abertas.
- Detalhes da eleição.
- Formulário de votação.
- Confirmação de participação.
- Histórico de participações.

A interface não deverá exibir a escolha individual após o envio do voto, nem permitir sua alteração.

## 9.3. Área administrativa

- Dashboard administrativo.
- Gerenciamento de jogos.
- Gerenciamento de personagens.
- Gerenciamento de categorias.
- Gerenciamento de edições.
- Criação de eleições.
- Configuração de datas.
- Apuração e publicação de resultados.

## 9.4. Organização sugerida

```text
frontend/
├── src/
│   ├── components/
│   ├── pages/
│   ├── layouts/
│   ├── services/
│   ├── hooks/
│   ├── contexts/
│   ├── types/
│   ├── utils/
│   ├── routes/
│   └── App.tsx
├── public/
├── package.json
└── vite.config.ts
```

O frontend deverá consumir exclusivamente a API para acessar e modificar dados.

# 10. Infraestrutura e Docker

O projeto deverá ser executável localmente utilizando Docker Compose.

Serviços iniciais:

1. Backend ASP.NET Core.
2. Frontend React.
3. PostgreSQL.

O banco deverá possuir volume persistente.

As credenciais e configurações sensíveis deverão ser fornecidas por variáveis de ambiente, nunca versionadas no Git.

O projeto deverá permitir que um desenvolvedor clone o repositório e inicie o ambiente seguindo instruções documentadas no README.

# 11. Testes e qualidade

O sistema deverá possuir testes automatizados, principalmente nas regras de negócio.

Prioridades:

- Cadastro e autenticação.
- Controle de permissões.
- Validação de abertura e encerramento das eleições.
- Impedimento de votos duplicados.
- Registro atômico de participação e voto.
- Seleção dos cinco jogos mais votados.
- Tratamento de empates.
- Impedimento de votos em opções inválidas.
- Impossibilidade de alteração de votos.
- Publicação de resultados somente após apuração.

Utilizar testes unitários para regras de negócio e testes de integração para endpoints e persistência.

Tecnologias sugeridas: xUnit e WebApplicationFactory no backend.

# 12. Escopo do MVP

O MVP deverá implementar o ciclo completo de uma categoria, permitindo validar todo o fluxo da premiação.

## Incluído no MVP

- Cadastro e login.
- Papéis Voter e Admin.
- CRUD de jogos.
- CRUD de categorias.
- Criação de uma edição.
- Criação da eleição de indicação.
- Agendamento da eleição.
- Participação dos votantes.
- Impedimento de votos duplicados.
- Sigilo básico dos votos.
- Encerramento e apuração das indicações.
- Seleção automática dos cinco finalistas.
- Criação da eleição final.
- Agendamento e execução da votação final.
- Apuração do vencedor.
- Publicação dos resultados.
- Interface funcional e responsiva.
- Docker Compose.
- README de instalação e execução.

## Fora do MVP

- Cadastro de personagens e votação de personagens.
- Upload de imagens.
- Integração com APIs externas de jogos.
- Notificações por e-mail.
- Recuperação de senha.
- Autenticação por redes sociais.
- Rankings históricos avançados.
- Dashboard estatístico complexo.
- Auditoria criptográfica independente.
- Aplicativo mobile.
- Múltiplos tipos de votação.
- Sistema de comentários ou discussões.

Essas funcionalidades poderão ser adicionadas posteriormente.

# 13. Segurança

A aplicação deverá seguir boas práticas de segurança.

Requisitos:

- Senhas armazenadas utilizando mecanismos seguros do ASP.NET Core Identity.
- Autorização no backend.
- Validação de todas as entradas.
- Proteção contra SQL Injection.
- Proteção contra CSRF quando utilizada autenticação baseada em cookies.
- Configuração adequada de CORS.
- HTTPS em produção.
- Segredos fora do repositório.
- Proteção de endpoints administrativos.
- Ausência de identificadores de votantes nos registros de votos.
- Ausência de votos individuais em logs.
- Transações para gravação de participação e voto.
- Restrições de integridade no banco.

A aplicação deverá limitar a exposição de informações administrativas e não deverá permitir acesso público a resultados ainda não publicados.

O administrador da aplicação não deverá possuir funcionalidades para editar ou excluir votos.

O projeto não deverá afirmar que possui anonimato absoluto: a separação lógica de identidade e voto é uma proteção importante, mas não elimina todos os riscos de correlação ou acesso privilegiado à infraestrutura.

# 14. Diretrizes para desenvolvimento assistido por IA

Este documento deverá ser utilizado como referência principal durante o desenvolvimento.

A IA deverá seguir as seguintes diretrizes:

1. Não implementar funcionalidades fora do escopo atual sem autorização.
2. Não alterar decisões arquiteturais sem apresentar justificativa.
3. Priorizar soluções simples e apropriadas ao tamanho do projeto.
4. Explicar conceitos novos antes de introduzir abstrações complexas.
5. Não gerar grandes quantidades de código sem dividir o trabalho em etapas.
6. Priorizar código legível, testável e manutenível.
7. Respeitar as regras de negócio e a integridade dos votos.
8. Não implementar regras críticas exclusivamente no frontend.
9. Utilizar migrations para alterações no banco de dados.
10. Criar testes para funcionalidades críticas.
11. Não introduzir bibliotecas desnecessárias.
12. Explicar as decisões técnicas e alternativas relevantes.
13. Atualizar a documentação quando houver mudanças estruturais.
14. Não considerar uma funcionalidade concluída sem validação.

A IA deverá atuar também como mentora técnica, explicando os conceitos de C#, .NET, React, TypeScript, PostgreSQL e Docker envolvidos em cada etapa.

O objetivo não é apenas produzir código funcional, mas permitir que o desenvolvedor compreenda e consiga manter o sistema.

# 15. Estratégia de versionamento

O projeto utilizará Git e Conventional Commits.

Exemplos:

```text
chore: initialize project structure
chore: configure docker compose
feat: implement game catalog
feat: add user authentication
feat: implement nomination voting
feat: implement finalist selection
feat: implement final voting
feat: publish election results
test: add voting service tests
fix: prevent duplicate voting
docs: update project documentation
```

As entregas deverão ser pequenas e incrementais.

# 16. Critérios de conclusão do MVP

O MVP será considerado funcional quando:

- Um administrador conseguir cadastrar jogos e categorias.
- Um administrador conseguir criar uma edição da premiação.
- Um administrador conseguir agendar a eleição de indicação.
- Um votante conseguir criar uma conta e autenticar-se.
- Um votante conseguir escolher um jogo durante a indicação.
- O sistema impedir uma segunda participação na mesma eleição.
- O sistema não permitir alteração do voto registrado.
- O sistema conseguir apurar os cinco jogos mais votados.
- O sistema conseguir disponibilizar os finalistas para a segunda etapa.
- O sistema permitir a votação final.
- O sistema conseguir determinar o vencedor.
- Os resultados puderem ser publicados e consultados.
- O sistema funcionar em ambiente Docker.
- As regras críticas possuírem testes automatizados.
- O projeto possuir documentação suficiente para instalação e execução.

---

# 17. Princípio central do projeto

O Leopoldina Game Awards deverá ser desenvolvido como uma aplicação real, e não como um simples exercício de CRUD.

A prioridade será construir um sistema pequeno, porém consistente, com regras de negócio claras, integridade dos dados, segurança, boa experiência de usuário e arquitetura que permita evolução.

**A premiação mais respeitada do planeta não pode ter uma eleição fraudada por um UPDATE no banco de dados.**