## CreditoService

Microserviço em .NET 6 para consulta e integração de créditos constituídos, com API REST, background service, mensageria via Kafka e PostgreSQL.

### Tecnologias

- **Back-end**: .NET 6, C#, ASP.NET Core Web API, Worker Service
- **ORM**: Entity Framework Core 6 + Npgsql
- **Banco**: PostgreSQL
- **Mensageria**: Apache Kafka (publisher + consumer, via Docker)
- **Testes**: MSTest
- **Containerização**: Docker + docker-compose

### Estrutura

- `src/CreditoService.Api`: API REST
  - `POST /api/creditos/integrar-credito-constituido`: publica mensagens individuais no tópico `integrar-credito-constituido-entry` e retorna `202 { "success": true }`
  - `GET /api/creditos/{numeroNfse}`: lista créditos por NFS-e
  - `GET /api/creditos/credito/{numeroCredito}`: retorna um crédito específico
  - Health checks simples: `/self`, `/ready`
- `src/CreditoService.Worker`: background service que a cada ~500ms consome mensagens do Kafka e insere os créditos na base de forma individual (sem bulk).
- `src/CreditoService.Domain`: entidade `Credito` e interface `ICreditoRepository`.
- `src/CreditoService.Infrastructure`: `CreditoDbContext` (mapeado para a tabela `credito`) e implementação `CreditoRepository`.
- `tests/CreditoService.Tests`: testes unitários (ex.: `CreditoRepositoryTests` usando EF InMemory).

### Configuração

As conexões são lidas via `Configuration`:

- `ConnectionStrings:CreditoDatabase` (PostgreSQL)
- `Kafka:BootstrapServers` (Kafka – default `kafka:9092` dentro do Docker Compose)

Valores padrão (se não definidos) apontam para:

- Banco: `Host=localhost;Port=5432;Database=credito_db;Username=postgres;Password=postgres`

### Como rodar com Docker

1. **Pré-requisitos**:
   - Docker e Docker Compose instalados
   - .NET 6 SDK (para rodar localmente sem Docker, opcional)

2. **Subir infraestrutura + serviços**:

```bash
docker-compose up --build
```

Isso sobe:

- `db`: PostgreSQL com dados persistentes
- `zookeeper`: ZooKeeper necessário para o Kafka
- `kafka`: broker Kafka acessível em `localhost:9092` (host) e `kafka:9092` (dentro da rede do compose)
- `api`: `CreditoService.Api` acessível em `http://localhost:5000`
- `worker`: `CreditoService.Worker`

Os tópicos usados são:

- `integrar-credito-constituido-entry` (integração de créditos)
- `consulta-credito-entry` (eventos de consulta – desafio extra)

### Como rodar localmente (sem Docker)

1. Criar banco PostgreSQL local com as mesmas credenciais do default ou ajustar a connection string.
2. Na raiz, criar uma solution e adicionar os projetos (caso queira usar `.sln`):

```bash
dotnet new sln -n CreditoService
dotnet sln add ./src/CreditoService.Domain/CreditoService.Domain.csproj
dotnet sln add ./src/CreditoService.Infrastructure/CreditoService.Infrastructure.csproj
dotnet sln add ./src/CreditoService.Api/CreditoService.Api.csproj
dotnet sln add ./src/CreditoService.Worker/CreditoService.Worker.csproj
dotnet sln add ./tests/CreditoService.Tests/CreditoService.Tests.csproj
```

3. Rodar a API:

```bash
dotnet run --project ./src/CreditoService.Api/CreditoService.Api.csproj
```

4. Rodar o worker:

```bash
dotnet run --project ./src/CreditoService.Worker/CreditoService.Worker.csproj
```

### Testes

Para executar os testes unitários:

```bash
dotnet test
```

### Exemplos de uso da API

- **POST** `http://localhost:5000/api/creditos/integrar-credito-constituido`

Body:

```json
[
  {
    "numeroCredito": "123456",
    "numeroNfse": "7891011",
    "dataConstituicao": "2024-02-25",
    "valorIssqn": 1500.75,
    "tipoCredito": "ISSQN",
    "simplesNacional": "Sim",
    "aliquota": 5.0,
    "valorFaturado": 30000.0,
    "valorDeducao": 5000.0,
    "baseCalculo": 25000.0
  }
]
```

Resposta:

```json
{
  "success": true
}
```

- **GET** `http://localhost:5000/api/creditos/7891011`

- **GET** `http://localhost:5000/api/creditos/credito/123456`


