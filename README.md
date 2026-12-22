# Conexão Solidária: Worker

Serviço que processa as doações da ONG Esperança Solidária (Hackathon FIAP 11NETT). Consome `DoacaoRecebidaEvent` do RabbitMQ, grava a doação e soma o total arrecadado da campanha no MongoDB, em uma única transação. É o único serviço que altera esse total.

## Rodar tudo

O `docker-compose.yml`, os arquivos do Kubernetes, o script de demonstração e o passo a passo completo ficam no [repositório da API](https://github.com/P4uleira/Conexao-Solidaria-FIAP-Api).

## Só este serviço

```bash
dotnet test ConexaoSolidaria.Worker.slnx   # não precisa de banco nem de fila
docker build -f src/ConexaoSolidaria.Worker/Dockerfile -t conexao-solidaria-worker .
```

No contêiner, o serviço escuta na porta 8080 e expõe `/health/live`, `/health/ready` e `/metrics` (Prometheus).

| Variável | Uso |
|---|---|
| `ConnectionStrings__Doacoes` | MongoDB, que precisa rodar como replica set por causa das transações |
| `RabbitMq__Host`, `RabbitMq__Port`, `RabbitMq__User`, `RabbitMq__Password` | Broker |

## Contrato do evento

`src/ConexaoSolidaria.Contracts` (evento e nomes das filas) existe nos dois repositórios. Ao mudar um, mude o outro da mesma forma.

## CI

A cada push na `main` e em cada pull request, o GitHub Actions compila, roda os testes e gera a imagem Docker. No push na `main`, também publica `ghcr.io/p4uleira/conexao-solidaria-worker`.
