############## Como Rodar

1. **Pré-requisitos**:
   - Docker e Docker Compose instalados
   - .NET 6 SDK (para rodar localmente sem Docker, opcional)

2. **Subir infraestrutura + serviços**:

Execute na raiz do projeto:

docker-compose up --build


Isso sobe:

- `db`: PostgreSQL com dados persistentes
- `zookeeper`: ZooKeeper necessário para o Kafka
- `kafka`: broker Kafka acessível em `localhost:9092` (host) e `kafka:9092` (dentro da rede do compose)
- `api`: `CreditoService.Api` acessível em `http://localhost:5000`
- `worker`: `CreditoService.Worker`

Os tópicos usados são:

- `integrar-credito-constituido-entry` (integração de créditos)
- `consulta-credito-entry` (eventos de consulta – desafio extra)


############## Como rodar os Testes (Requisito ter .NET 6 SDK)

Para executar os testes unitários:

```Na raiz do projeto execute
dotnet test
```

Inclui também um arquivo yml para importar no insomnia, https requests para testar manualmente os endpoints

############## Como verificar logs do Publisher

1. Com o projeto rodando no Docker, execute no terminal:

docker exec -it credito-kafka bash

2. Consuma mensagens do tópico consulta-credito-entry:

kafka-console-consumer --bootstrap-server localhost:9092 \
  --topic consulta-credito-entry \
  --from-beginning

3. Em outro terminal, faça uma consulta GET:
GET http://localhost:5000/api/creditos/7891011

4. Você vai ver uma mensagem JSON no consumer:

{
  "tipoConsulta": "NFS-e",
  "identificador": "7891011",
  "dataHora": "2024-12-15T20:30:45.123Z"
}


### Detalhes do projeto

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

```