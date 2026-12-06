# Palpitheon — contexto do projeto

> Resumo consolidado da conversa de planejamento com o Claude (17/11 a 01/12/2026).
> Não é a transcrição literal: reúne as decisões finais, o que já foi feito e o que falta.
> Dica: copie este arquivo para a raiz do repositório como `CLAUDE.md` para o Claude Code carregá-lo automaticamente.

---

## 1. Visão geral

Bolão de palpites do **The Game Awards** entre amigos. Hoje o bolão é feito num `.txt` e a contagem é manual; o Palpitheon automatiza palpites, apuração e ranking.

- **Prazo:** TGA 2026 em **10/12/2026** (quinta, a partir das 21h30 de Brasília).
- **Marcos (cronograma refeito em 01/12):** backend até **05/12** → deploy da API em **06/12** → front de **06 a 09/12** → deploy do front, importação do catálogo e abertura da votação em **09/12** → tela de ranking e backup durante o dia **10/12** → fechar a votação antes das 21h30 e apurar ao vivo.
- **Ritmo:** cerca de 2h por dia útil, mais nos fins de semana.
- **Escopo:** um único bolão. Edições (anos) ficam para o futuro.

### Stack

| Camada | Tecnologia |
|---|---|
| Backend | ASP.NET Core **.NET 10** (Web API com Controllers) |
| ORM | EF Core + Npgsql + `EFCore.NamingConventions` (snake_case) |
| Autenticação | ASP.NET Core Identity (`IdentityUser<Guid>`) + **cookie** |
| Documentação | `Microsoft.AspNetCore.OpenApi` (nativo) + `Swashbuckle.AspNetCore.SwaggerUI` (só a interface) |
| Frontend | Vue 3 + Vite + TypeScript + Vue Router + Pinia |
| Banco | PostgreSQL 18 (Docker) |
| Deploy | VPS Hostinger KVM 1 (São Paulo) + Docker Compose + Caddy (HTTPS) |

### Repositórios

- `palpitheon-api`: backend (também guarda `docker-compose`, Caddyfile e configs de deploy)
- `palpitheon-web`: frontend (ainda não criado; gerar com `npm create vue@latest palpitheon-web`)

### Notion (workspace "Felipinho Softworks")

- [Palpitheon](https://app.notion.com/p/41ba05aaaba581529df7f27f72ea60fe): visão geral
- [Requisitos](https://app.notion.com/p/41ba05aaaba581bdbfd0f047098281a6)
- [Backlog](https://app.notion.com/p/41ba05aaaba581698255cfb13038011d): 30 tarefas com visualizações Cronograma (timeline) e Quadro (kanban)

---

## 2. Requisitos

### Funcionais

**Autenticação**
- **RF01:** cadastro com username e senha (sem e-mail, decidido em 06/12)
- **RF02:** login e logout; sem login, nenhuma página fica acessível
- **RF03:** ~~recuperação de senha por e-mail~~ descartado (o usuário não tem e-mail): o admin reseta a senha

**Meus Palpites**
- **RF04:** listar as categorias em cards (nome da categoria + indicado escolhido com foto e nome, ou "Escolha um indicado")
- **RF05:** ao abrir uma categoria, listar os indicados com foto, nome e descrição
- **RF06:** com a votação aberta, selecionar ou trocar o indicado de uma categoria
- **RF07:** com a votação fechada, a categoria abre em modo leitura (indicados, palpite do usuário, vencedor em destaque)
- **RF08:** com vencedor definido, o card indica acerto ou erro
- **RF09:** contador no formato *acertos / categorias com vencedor definido*

**Ranking**
- **RF10:** listar todos os usuários por pontuação
- **RF11:** ranking e cards atualizam em tempo real quando um vencedor é marcado, trocado ou removido *(polling de 30 s no MVP; SignalR se der tempo)*
- **RF12:** a partir do ranking, ver os palpites de outro usuário (somente leitura, com contador)

**Admin** (é um jogador normal, com permissões extras)
- **RF13:** abrir e fechar a votação
- **RF14:** gerenciar categorias, indicados (nome, descrição, URL da imagem) e indicações
- **RF15:** marcar, trocar ou remover o vencedor de uma categoria

### Regras de negócio

- **RN01:** palpites só são criados ou alterados com a votação aberta
- **RN02:** um palpite por usuário por categoria
- **RN03:** o palpite só pode ser em um indicado daquela categoria
- **RN04:** os palpites dos outros só ficam visíveis com a votação fechada
- **RN05:** no máximo um vencedor por categoria
- **RN06:** vencedores só podem ser marcados, trocados ou removidos com a votação fechada
- **RN07:** cada acerto vale 1 ponto
- **RN08:** pontuações iguais dividem a posição, e a seguinte não pula (1º, 1º, 2º — `DENSE_RANK`)
- **RN09:** username é único

### Não funcionais

- **RNF01:** todos os endpoints documentados e testáveis pelo Swagger
- **RNF02:** senhas com hash (Identity)
- **RNF03:** HTTPS em produção (via Caddy)
- **RNF04:** deploy em VPS com Docker Compose, até R$100/mês

### Decisões tomadas

- Ranking sempre visível; antes da apuração, todos empatam em 1º com 0/0.
- Imagens por **URL** no MVP (`image_url`). Upload pode vir depois sem mudar o modelo: arquivo salvo num volume da VPS, servido pelo Caddy em `/uploads/...`, e o mesmo campo passa a guardar o caminho. Preferir links diretos (`.jpg`/`.png`/`.webp`) de fontes estáveis (site oficial, Steam, lojas).
- Ranking calculado na hora, sem tabela de pontuação. Ele só muda quando um vencedor é alterado, então cache é opcional.
- Até existirem telas de admin, o admin opera **pelo Swagger**.
- Regras de negócio são garantidas na API; o front só as repete para melhorar a experiência.

### Pendências (ainda sem resposta)

- [ ] Categoria **sem palpite** com vencedor definido: aparece como erro ou como "não palpitou"? (só visual; vale 0 ponto de qualquer forma)
- [ ] Remover indicado ou categoria que já tem palpites: bloquear (sugerido, e já é o comportamento do banco com `RESTRICT`) ou apagar junto?
- [ ] Uso no celular durante a cerimônia: layout responsivo entra como RNF?
- [ ] Ordem das categorias: ordem oficial do TGA (`display_order`) ou alfabética?

---

## 3. Modelagem de dados

Nomes em inglês e snake_case. As tabelas do Identity foram renomeadas (`users`, `roles`, `user_roles`, `user_claims`, `user_logins`, `user_tokens`, `role_claims`).

```dbml
Table users {            // IdentityUser<Guid>
  id uuid [pk]
  user_name varchar(256) [not null, unique]
  // email, normalized_email e email_confirmed existem (Identity), mas ficam sempre NULL: sem uso
  password_hash text [not null]
}

Table categories {
  id int [pk, increment]
  name varchar(100) [not null, unique]
  description varchar(300)              // ex.: critério oficial do TGA
  display_order int [not null]
}

Table nominees {
  id int [pk, increment]
  name varchar(150) [not null]          // ex.: Grand Theft Auto VI
  description varchar(200)              // ex.: Rockstar Games
  image_url varchar(500)
}

Table nominations {                     // N:N categories ↔ nominees
  category_id int [not null]
  nominee_id int [not null]
  is_winner boolean [not null, default: false]
  indexes {
    (category_id, nominee_id) [pk]
    category_id [name: 'ux_nominations_winner'] // ÚNICO PARCIAL: WHERE is_winner (RN05)
  }
}

Table user_picks {
  user_id uuid [not null]
  category_id int [not null]
  nominee_id int [not null]
  updated_at timestamptz [not null]
  indexes {
    (user_id, category_id) [pk]         // RN02
  }
}

Table pool_settings {                   // linha única: CHECK (id = 1)
  id int [pk]
  voting_open boolean [not null, default: false]
  updated_at timestamptz [not null]
}

Ref: nominations.category_id > categories.id [delete: restrict]
Ref: nominations.nominee_id > nominees.id [delete: restrict]
Ref: user_picks.user_id > users.id [delete: cascade]
Ref: user_picks.(category_id, nominee_id) > nominations.(category_id, nominee_id) [delete: restrict]  // RN03
```

> No código, isso foi alinhado na migration `AlignModel` (01/12): tabelas do Identity renomeadas e `nominees` com `name varchar(150)` (sem índice único; a deduplicação é por nome + descrição), `description varchar(200)` e `image_url varchar(500)`.

### Configuração no EF (pontos importantes)

- `AppDbContext : IdentityDbContext<User, IdentityRole<Guid>, Guid>`, com `base.OnModelCreating(builder)` obrigatório.
- `UseNpgsql(...).UseSnakeCaseNamingConvention()`.
- `HasFilter("is_winner")` e `HasCheckConstraint(..., "id = 1")` recebem **SQL puro** (nomes snake_case).
- `pool_settings` é criada pelo `HasData` com `Id = 1`, `VotingOpen = false` e uma **data fixa** (nunca `UtcNow`).
- Datas: `DateTimeOffset` sempre em UTC (`DateTimeOffset.UtcNow`), porque o Npgsql exige isso para `timestamptz`.
- Navegações: `User.Picks` e `UserPick.User` existem (as duas pontas, por decisão do Felipe).
- O seed do usuário admin **não** usa `HasData` (hash e stamps mudam a cada geração); será feito por código com `UserManager` na tarefa de autenticação.

---

## 4. Arquitetura do backend

```
palpitheon-api/
├─ src/Palpitheon.Api/
│  ├─ Domain/            ← entidades (User, Category, Nominee, Nomination, UserPick, PoolSettings)
│  ├─ Features/          ← uma pasta por área: controller + DTOs + service
│  ├─ Common/            ← só o que for realmente compartilhado (ex.: Result)
│  ├─ Infrastructure/    ← AppDbContext, Migrations
│  └─ Program.cs
├─ tests/Palpitheon.Tests/
├─ docker-compose.yml
└─ Palpitheon.slnx
```

### Princípios

- **Organização por feature**, não por tipo.
- **Controllers finos:** recebem a requisição, chamam o service e traduzem o resultado em HTTP.
- **Services com a regra de negócio** e o `AppDbContext` direto. **Sem camada de repositório** (o EF já é repositório + unit of work). Consultas repetidas viram métodos de extensão em `IQueryable`.
- **Services sem interface** por enquanto (`AddScoped<XService>()`).
- **DTOs como `record`s**, um arquivo `*Dtos.cs` por feature, com DataAnnotations espelhando os limites do banco (`[Required]`, `[MaxLength]`, `[Url]`).
- Nunca expor entidades na API.
- Erros: um tipo `Result` simples (Ok / NotFound / Conflict(mensagem)) em `Common/` + `builder.Services.AddProblemDetails()`.
- Códigos: 201 ao criar, 204 ao atualizar ou remover, 404 quando não existe, 409 em conflito de regra (nome duplicado, remoção bloqueada, votação fechada).
- Usar `Problem(statusCode: 403, ...)` em vez de `Forbid()`, porque com cookie o `Forbid()` pode tentar redirecionar.
- Rotas de admin sob `/api/admin/...`. O `[Authorize(Roles = "Admin")]` entra na tarefa de autenticação (antes disso, quebraria os testes pelo Swagger).
- Testes de integração contra Postgres real com **Testcontainers** (em vez de mock de acesso a dados).

### Features (organização decidida pelo Felipe)

| Grupo | Responsabilidade |
|---|---|
| **Categories** | CRUD de categorias; `GET` público das categorias com os indicados dentro (para cards e modal) |
| **Nominees** | busca (`?search=`) e edição de indicados. **Não** cria indicados nem os associa |
| **Nominations** | criar indicado **novo** numa categoria, adicionar indicado **existente**, remover da categoria, **definir ou remover vencedor**. Para o TGA 2026, só o vencedor é essencial; o cadastro vem da importação e as operações manuais ficaram como "se der tempo" |
| **Auth** | cadastro próprio (por causa do username) e login com `SignInManager` |
| **Voting** | abrir e fechar a votação |
| **Picks** | meus palpites, palpites de outro usuário, registrar ou trocar palpite |
| **Ranking** | ranking com `DENSE_RANK` |

Rotas planejadas para indicações:

| Ação | Rota |
|---|---|
| Criar indicado novo na categoria | `POST /api/admin/categories/{id}/nominees` com `{ name, description, imageUrl }`; se já existir um com mesmo nome e descrição (sem diferenciar maiúsculas, com trim), devolver **409 com o id do existente** |
| Adicionar existente | `PUT /api/admin/categories/{id}/nominees/{nomineeId}` (idempotente) |
| Remover da categoria | `DELETE /api/admin/categories/{id}/nominees/{nomineeId}` (bloquear com 409 se houver palpites; apagar o indicado se ficar órfão) |
| Buscar indicados | `GET /api/admin/nominees?search=gta` |
| Editar indicado | `PUT /api/admin/nominees/{id}` (vale em todas as categorias) |

**Importação (recomendada para o dia 05/12):** `POST /api/admin/catalog/import` com um JSON agrupado por categoria (`[{ category, description, displayOrder, nominees: [{ name, description, imageUrl }] }]`). Usa "encontra ou cria" para os indicados, sempre associa, e roda tudo numa transação. Evita cadastrar cerca de 30 categorias, 100 indicados e 150 vínculos pelo Swagger, um por um.

### Autenticação (Identity + cookie, endpoints próprios)

```csharp
builder.Services.AddIdentity<User, IdentityRole<Guid>>(...)
    .AddEntityFrameworkStores<AppDbContext>();
```

- **Cookie** em vez de token: o Caddy serve front e API no mesmo domínio (em dev, o proxy do Vite faz isso). Cookie `HttpOnly` (`palpitheon.auth`), sem armazenar token no front. 401/403 em vez de redirecionar.
- Endpoints, todos em `AuthController`: `POST /api/auth/signup`, `/signin` (username), `/logout`, `/change-password` e `GET /api/auth/me`.
- **`MapIdentityApi` foi removido (01/12):** com cookie e sem envio de e-mail, nenhum endpoint pronto era útil (`/register` usava o e-mail como username; `/refresh` é para bearer; confirmação e reset de senha dependem de e-mail).
- **Usuário sem e-mail (06/12):** cadastro e login só com username. As colunas de e-mail do Identity continuam no banco, sempre NULL (sem migration). Senha esquecida: o admin reseta (`PUT /api/admin/users/{id}/password`).
- JWT na mão ficou descartado (seria token de 7 dias + chave em variável de ambiente).

### Consulta de palpites (planejada)

- `GET /api/picks/me` e `GET /api/picks/{userName}`. Para outro usuário com a votação aberta, responder 403 (RN04).
- Resposta: `PicksPageResponse(UserId, UserName, Hits, DecidedCategories, Cards)`; cada card é `PickCardResponse(CategoryId, CategoryName, Pick?, WinnerNomineeId?, IsHit?)`. `IsHit = null` significa sem vencedor ainda.
- **Uma única query**: projetar com `.Select` para tipos anônimos, montar os `record`s depois do `ToListAsync()` e calcular o contador em memória (cerca de 30 itens). Evitar N+1.
- Em SQL, o filtro do usuário fica no **`ON`** do `LEFT JOIN`, não no `WHERE`; senão as categorias sem palpite somem.
- A lista de indicados por categoria (para o modal) vem de outro endpoint e pode ser carregada uma vez só.

### Ranking

```sql
SELECT u.user_name,
       COUNT(n.category_id) AS hits,
       DENSE_RANK() OVER (ORDER BY COUNT(n.category_id) DESC) AS position
FROM users u
LEFT JOIN user_picks p   ON p.user_id = u.id
LEFT JOIN nominations n  ON n.category_id = p.category_id
                        AND n.nominee_id  = p.nominee_id
                        AND n.is_winner
GROUP BY u.id, u.user_name;
```

Em LINQ: `db.Users.Select(u => new { u.Id, u.UserName, Hits = u.Picks.Count(p => p.Nomination.IsWinner) })`.

### SignalR (se der tempo)

- `LiveHub` vazio com `[Authorize]`, em `MapHub<LiveHub>("/hubs/live")`.
- O service que altera o vencedor envia `WinnerUpdated(categoryId)` via `IHubContext<LiveHub>` **depois** do `SaveChangesAsync()`.
- O front (`@microsoft/signalr`) reage buscando de novo o ranking e os cards pelos endpoints REST. Basta trocar o `setInterval` pelo `connection.on`.
- O cookie já autentica o hub. No proxy do Vite, configurar `/hubs` com `ws: true`.

---

## 5. Ambiente local

`docker-compose.yml`:

```yaml
services:
  db:
    image: postgres:18
    container_name: palpitheon-db
    environment:
      POSTGRES_USER: palpitheon
      POSTGRES_PASSWORD: palpitheon
      POSTGRES_DB: palpitheon
    ports:
      - "5433:5432"   # 5433 porque a máquina do Felipe já tem um Postgres nativo na 5432
    volumes:
      - pgdata:/var/lib/postgresql   # no Postgres 18 o volume é aqui, não em .../data

volumes:
  pgdata:
```

Connection string (user-secrets):

```bash
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5433;Database=palpitheon;Username=palpitheon;Password=palpitheon" --project src/Palpitheon.Api
```

Swagger em `http://localhost:<porta>/swagger`:

```csharp
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(o => o.SwaggerEndpoint("/openapi/v1.json", "Palpitheon v1"));
}
```

Migrations:

```bash
dotnet ef migrations add <Nome> --project src/Palpitheon.Api -o Infrastructure/Migrations
dotnet ef database update --project src/Palpitheon.Api
```

### Problemas já enfrentados

| Sintoma | Causa / solução |
|---|---|
| `Failed to determine the https port for redirect` | Só um aviso do `UseHttpsRedirection` com o perfil `http`. Inofensivo (o HTTPS em produção é do Caddy). |
| `UseSwaggerUi` não existe | O método do Swashbuckle é `UseSwaggerUI` ("UI" maiúsculo). |
| `28P01` autenticação falhou (mensagem em português) | Quem respondeu foi o Postgres **nativo do Windows** na 5432. Container passou para a porta 5433. |
| `PendingModelChangesWarning`: o modelo muda a cada build | Valor dinâmico em `HasData`. Usar valores fixos, remover a migration e gerar de novo. |
| `Failed executing DbCommand ... __EFMigrationsHistory` no primeiro `database update` | Ruído de log: a tabela ainda não existia. Inofensivo. |

---

## 6. Deploy (planejado)

- **Hostinger VPS KVM 1** (1 vCPU, 4 GB RAM, 50 GB NVMe), datacenter em São Paulo. **Não** serve a hospedagem compartilhada (sem .NET e sem Postgres).
- VPS não gerenciada: acesso SSH por chave, firewall liberando só 22/80/443, Docker instalado.
- Docker Compose com Postgres + API + **Caddy**, que serve o build do Vue, faz proxy de `/api` e `/hubs` e emite HTTPS automaticamente.
- Segredos em variáveis de ambiente, fora do repositório. Swagger desligado ou protegido em produção.
- **Backup diário** com `pg_dump`, com restauração testada.
- Domínio `.com.br` no registro.br.

---

## 7. Status

### Concluído (conforme esta conversa)

- [x] Repositório `palpitheon-api` com solution, projeto Web API, projeto de testes (xUnit), `.gitignore` e `docker-compose.yml`
- [x] Postgres rodando no Docker (porta 5433)
- [x] Swagger UI funcionando
- [x] Entidades, `AppDbContext` e migration `InitialCreate` aplicada
- [x] Categorias: CRUD e GET com indicados; `Result` + `AddProblemDetails` (01/12)
- [x] Importação do catálogo, idempotente (`POST /api/admin/catalog/import`)
- [x] Definir/trocar/remover vencedor (`PUT|DELETE /api/admin/categories/{id}/winner`) · abrir/fechar votação (`GET /api/voting`, `PUT /api/admin/voting`)
- [x] Cadastro e login com Identity + cookie: `POST /api/auth/signup`, `/signin` (username), `/logout`, `/change-password`, `GET /api/auth/me` (sem `MapIdentityApi`). Senha mínima de 8 caracteres, sem outras exigências.

- [x] Role Admin, seed e proteção: fallback policy exige login em tudo (RF02); `[AllowAnonymous]` só em signup/signin/logout e no `/openapi`; `[Authorize(Roles = Roles.Admin)]` nos endpoints `/api/admin/*`. Admin criado na subida (`Infrastructure/AdminSeeder.cs`) a partir de `Admin:UserName` e `Admin:Password` (user-secrets em dev, `Admin__*` em produção); idempotente, nunca sobrescreve a senha
- [x] Palpites: `PUT /api/picks/{categoryId}` (upsert com `ON CONFLICT`; 409 com votação fechada; 404 se o indicado não é da categoria), `GET /api/picks/me` e `GET /api/picks/{userName}` (403 com votação aberta). `IsHit = false` também quando não palpitou; o front distingue por `Pick == null`

```bash
dotnet user-secrets set "Admin:UserName" "admin" --project src/Palpitheon.Api
dotnet user-secrets set "Admin:Password" "<senha>" --project src/Palpitheon.Api
```

- [x] Ranking: `GET /api/ranking` → `RankingResponse(DecidedCategories, Entries)`, cada entrada `RankingEntryResponse(Position, UserId, UserName, Hits)`. Acertos por subquery (`u.Picks.Count(p => p.Nomination.IsWinner)`), `DENSE_RANK` calculado em memória (desempate visual por username). Todos os usuários aparecem, inclusive o admin

- [x] Gestão de usuários (04/12), em `Features/Users` sob `/api/admin/users`: `GET` (`?includeDeleted=true`), `DELETE /{id}` (soft delete via `users.deleted_at`; some do ranking, `GET /api/picks/{userName}` → 404, signin → 401; palpites ficam), `POST /{id}/restore`, `PUT|DELETE /{id}/admin` (promover/rebaixar), `PUT /{id}/password` (reset sem senha atual; também destrava lockout), `PUT /{id}/username` (só o admin troca; não derruba a sessão do usuário). 409 ao remover a si mesmo ou tirar o próprio admin. Essas ações trocam o security stamp e o cookie é revalidado a cada 1 min. Sem global query filter em `User` (quebraria a checagem de username único do Identity). O admin semeado volta a ser admin a cada subida (`AdminSeeder`)

### Próximo

- [ ] Deploy da API (VPS, Dockerfile, Caddy)

### Cronograma (refeito em 01/12, cerca de 2h por dia útil e 5h por dia de fim de semana)

| Dia | Tarefas | Horas |
|---|---|---|
| Ter 01/12 | Categorias: CRUD + `GET` com indicados; `Result` + `AddProblemDetails` | 2 |
| Qua 02/12 | Importação do catálogo (JSON) | 2 |
| Qui 03/12 | Definir e remover vencedor · Abrir e fechar votação | 2 |
| Sex 04/12 | Cadastro e login com Identity (cookie) | 2 |
| Sáb 05/12 | Role Admin, seed e proteção · Registrar/trocar palpite e meus palpites · Palpites de outro usuário · Ranking (API) | 5 |
| Dom 06/12 | VPS · Dockerfile da API · **Deploy da API** com Caddy e HTTPS · Repositório `palpitheon-web` e setup do Vue | 5 |
| Seg 07/12 | Telas de login e cadastro | 2 |
| Ter 08/12 | Tela Meus Palpites (cards) | 2 |
| Qua 09/12 | Seleção de indicado e modo leitura · **Deploy do front, importação do catálogo e abertura da votação** | 3 |
| Qui 10/12 | Tela de ranking e palpites de outro usuário · Backup · Fechar a votação antes das 21h30 e apurar ao vivo | 2,5 + evento |
| 07–08/12 (em paralelo) | Montar o JSON do catálogo do TGA 2026 (o Claude pode fazer um rascunho) | 1,5 |

Por que nessa ordem:
- A **API sobe cedo (06/12)**, para os problemas de infraestrutura aparecerem com folga.
- Para **votar**, a galera só precisa de login, cards e seleção, que ficam prontos no dia 09. A **tela de ranking** só é usada durante a cerimônia, então pode ser feita no dia 10.
- A janela de votação fica entre a noite do dia 09 e as 21h30 do dia 10: avise a galera com antecedência.

### Saiu do escopo do TGA 2026 ("Se der tempo", sem data)

- Indicações manuais (criar na categoria, adicionar existente, remover, editar indicado). Até lá: reimportação ou SQL.
- Testes unitários das regras de negócio
- Tutorial completo do Vue (ler só o guia *Essentials* durante o setup)
- Telas de admin (o admin usa o Swagger)
- Tempo real com SignalR (o ranking usa polling de 30 s)
- Visual Dark Souls dos cards

### Pendências técnicas

- [x] Código conferido com a modelagem (migration `AlignModel`). Se o arquivo DBML ainda tiver `votin_open` ou o índice em português, corrigir lá.
