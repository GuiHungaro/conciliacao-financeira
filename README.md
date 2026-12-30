# Conciliação financeira

O extrato do banco e os lançamentos do sistema nunca batem sozinhos: o banco compensa dias depois, desconta tarifa, repete linha, e alguém digita um valor errado. Esta solução cruza os dois lados e diz, para cada linha, se ela está:

- **Conciliada**: achou o par.
- **Divergente**, com o motivo: valor diferente, data fora da janela de 3 dias ou duplicada. Uma pessoa resolve com justificativa.
- **Sem par**: só no banco ou só no sistema.

![A tela, filtrada nas divergentes](docs/tela.jpg)

C# com .NET 10, Angular 21 e PostgreSQL 17. Todos os dados são inventados.

## Como rodar

Tudo em containers, com dados inventados e a API do banco simulada:

```bash
docker compose --env-file .env.demo up --build --wait
```

A tela abre em http://localhost:8080.

> **Ainda não provado:** as imagens não foram construídas e o compose com os três serviços ainda não rodou. O caminho testado é o de desenvolvimento, logo abaixo.

Para desenvolver, com o SDK do .NET 10 e o Node 24, cada comando a partir da raiz e os dois últimos em terminais separados:

```bash
docker compose --env-file .env.demo up -d --wait postgres
dotnet run --project src/Conciliacao.Api
cd web && npm ci && npm start
```

A tela abre em http://localhost:4200, a API em http://localhost:5080 e o contrato em http://localhost:5080/openapi/v1.json.

Em produção, copie `.env.example` para `.env`, preencha a senha do PostgreSQL e o endereço da API do banco, e rode `docker compose up --build -d --wait`. Sem um dos dois, nada sobe. Os dados de demonstração e o banco simulado só existem no ambiente `Development`. As tabelas são criadas e atualizadas quando a API inicia; com mais de uma cópia da API, rode a migração à parte e desligue `BancoDeDados__MigrarAoIniciar`. Ainda não há login: não exponha a tela fora de uma rede protegida.

Os testes não precisam do PostgreSQL:

```bash
dotnet test
cd web && npm test -- --watch=false
```

## Arquitetura

As setas são dependências de código, e todas apontam para o domínio.

```mermaid
flowchart LR
    Web["web<br/>Angular"] -->|HTTP| Api["Api<br/>rotas, contratos, erros"]
    Api --> Infra["Infrastructure<br/>EF Core, cliente do banco"]
    Api --> App["Application<br/>casos de uso e portas"]
    Infra -->|implementa as portas| App
    App --> Dominio["Domain<br/>motor e regras"]
    Infra --> PG[(PostgreSQL)]
    Infra -->|"tempo limite e nova tentativa"| Banco["API do banco"]
```

O motor aplica as regras em ordem, da mais certa para a mais tolerante, e cada movimento é usado uma vez só:

1. Documento e valor iguais, dentro da janela: conciliada.
2. Documento e valor iguais, fora da janela: divergente.
3. Mesmo documento e valor de outra linha do mesmo lado: duplicada.
4. Mesmo documento, valor diferente: divergente.
5. Valor igual dentro da janela, sem olhar o documento: conciliada.

| Rota | O que faz |
| --- | --- |
| `POST /api/extrato/importacoes` | Busca o extrato no banco; repetir não duplica |
| `POST /api/lancamentos/importacoes` | Recebe os lançamentos do sistema; repetir não duplica |
| `POST /api/conciliacoes` | Cruza os dois lados e guarda o resultado |
| `GET /api/conciliacoes/{id}` e `/ultima` | Resumo e itens |
| `POST /api/conciliacoes/{id}/itens/{itemId}/resolucao` | Resolve uma divergência com justificativa |
| `GET /health` | Diz se a API alcança o PostgreSQL |

## Princípios

| Princípio | Onde está no código | Por quê |
| --- | --- | --- |
| Requisito novo entra como código novo (*Arquitetura Limpa*) | `Domain/Regras`: uma classe por regra; o teste `Regra_nova_entra_sem_mudar_o_motor` | Acrescentar uma regra não arrisca as que já funcionam |
| Toda implementação cumpre o contrato (*Arquitetura Limpa*) | `IRegraDeConciliacao`: o motor não pergunta qual regra é; `MesaDeConciliacao` impede usar um movimento duas vezes | Sem caso especial no motor |
| Dependências apontam para dentro (*Arquitetura Limpa*) | `Application/Portas.cs` define as interfaces; `Infrastructure` as implementa | Trocar o banco de dados ou a API do banco não toca na regra de negócio |
| Código testável desde o começo (*Software Engineering at Google*) | Relógio, repositório e cliente HTTP entram pelo construtor | O motor é testado sem banco, rede nem espera |
| Teste pela interface pública (*Software Engineering at Google*) | `ConciliacaoApiTests` só faz chamadas HTTP; `app.spec.ts` clica e digita | Reorganizar o código por dentro não quebra teste |
| Teste é código de produção (*Clean Code*) | Nomes dizem a situação e o resultado; os testes entram no mesmo repositório | Teste que ninguém entende acaba abandonado |
| Repetir só a falha passageira, com limite (*Designing Data-Intensive Applications*) | `FonteDoExtratoHttp`: 3 segundos por tentativa, 3 tentativas, espera crescente; recusa do banco não se repete | Insistir em erro definitivo só atrasa a resposta |
| Repetir a operação não repete o efeito (*Designing Data-Intensive Applications*) | Índice único em `IdExterno` e `AdicionarNovosAsync` | Quem não sabe se a importação terminou pode mandar de novo |
| Escrita que se cruza com outra é detectada, não ignorada (*Designing Data-Intensive Applications*) | `Numero` único e `Versao` em `ResultadoDaConciliacao`; `EscritaConcorrente` relê e repete | Conciliar enquanto alguém resolve não apaga a justificativa |

Entrada inválida responde 400, e o PostgreSQL fora do ar responde 503. Quando o banco falha de vez, a API responde 503 em ProblemDetails, dizendo que nada foi importado, e a última conciliação continua na tela.
