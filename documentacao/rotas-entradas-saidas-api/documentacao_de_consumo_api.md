# Documentação da API — AgendamentosAPI

Esta documentação descreve os contratos de integração, padrões de entrada e saída de dados, regras de negócio e tratamento de exceções da **AgendamentosAPI** para consumo por aplicações externas.

---

## 1. Visão Geral e Padronização da API

### 1.1. Roteamento Base e Protocolo

A aplicação não aplica prefixo global de rotas. Cada controlador define seu próprio caminho raiz a partir do host da API:

| Recurso | Rota Base |
| :--- | :--- |
| **Prestadores de Serviço (`ServiceProvider`)** | `/api/service-provider` |
| **Clientes (`Customer`)** | `/customers` |
| **Agendamentos (`Appointment`)** | `/appointment` |

* **HTTPS:** A API possui redirecionamento automático para HTTPS (`UseHttpsRedirection`). Recomenda-se que o consumidor realize chamadas diretamente via `https://`.

### 1.2. Cabeçalhos (Headers) e Serialização JSON

Todas as requisições com corpo (`POST` e `PUT`) e todas as respostas da API utilizam o formato **JSON** (`UTF-8`):

```http
Content-Type: application/json
Accept: application/json
```

* **Convenção de nomenclatura:** Os payloads de saída seguem o padrão `camelCase` (ex.: `providerId`, `workStartTime`, `isActive`). Na entrada, o desserializador aceita propriedades de forma *case-insensitive*, mas recomenda-se enviar em `camelCase`.
* **Serialização de Enums:** O conversor `JsonStringEnumConverter` está ativado globalmente. Na entrada, enums aceitam tanto o nome textual quanto o código numérico; na saída, **todos** os endpoints retornam o valor como texto (`string`).

### 1.3. Autenticação e Documentação Interativa

* **Autenticação:** **Não há autenticação configurada no momento.** Todos os endpoints estão abertos e não exigem cabeçalhos como `Authorization` ou `X-Api-Key`.
* **Ambiente de Desenvolvimento:** Quando executada com `ASPNETCORE_ENVIRONMENT=Development`, a API expõe a especificação OpenAPI em `/openapi/v1.json` e a interface interativa do **Scalar** em `/scalar/v1`.

### 1.4. Tipos de Dados, Formatos e Normalização

| Tipo | Formato Esperado | Exemplo Válido | Observações de Normalização |
| :--- | :--- | :--- | :--- |
| **`Guid`** | UUID padrão (36 caracteres) | `"3fa85f64-5717-4562-b3fc-2c963f66afa6"` | Não pode ser vazio (`00000000-0000-0000-0000-000000000000`). |
| **`DateTimeOffset`** | **ISO 8601 com fuso horário (offset)** | `"2026-11-20T14:30:00-03:00"` ou `"2026-11-20T17:30:00Z"` | Obrigatório informar o offset ou `Z`. Datas sem offset geram erro `400`. |
| **`DateOnly`** | `YYYY-MM-DD` | `"2026-11-20"` | Utilizado nas buscas de horários livres. |
| **`TimeOnly`** | `HH:mm:ss` ou `HH:mm` | `"08:00:00"` | Utilizado nos horários de expediente do prestador. |
| **`TimeSpan`** | `HH:mm:ss` | `"00:30:00"` | Representa duração (ex.: `"00:45:00"` = 45 minutos). |
| **`CPF`** | 11 dígitos ou `000.000.000-00` | `"12345678901"` ou `"123.456.789-01"` | O backend remove pontos e traços, armazenando e retornando apenas os **11 dígitos numéricos**. |
| **`Telefone`** | DDD + 8 ou 9 dígitos | `"(11) 98888-7777"` ou `"11988887777"` | O backend remove máscaras (mantendo 10 ou 11 dígitos) e elimina números duplicados. |
| **`AppointmentStatus`** | `string` (nome) ou `int` (código) | `"Scheduled"` ou `0` | Aceita texto (*case-insensitive*) ou número na entrada; retorna sempre como `string` na saída. |

#### Valores do Enum `AppointmentStatus`
* `0` / `"Scheduled"` — Agendado
* `1` / `"Completed"` — Concluído
* `2` / `"Canceled"` — Cancelado

---

## 2. Padronização de Erros e Exceções

A API utiliza o padrão **RFC 7807 (`ProblemDetails`)** com `Content-Type: application/problem+json` para todas as respostas de erro — incluindo exceções de negócio, falhas de validação de contrato e erros de status HTTP (como `404` de rota inexistente ou `405 Method Not Allowed`). Todas as respostas de erro incluem a propriedade `traceId` para rastreamento.

### 2.1. Estrutura Padrão de Erro (`ProblemDetails`)

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Regra de negócio violada",
  "status": 400,
  "detail": "O período informado já possui um agendamento no sistema interno. Consulte os horários livres do prestador e se o cliente já não possui agendamento neste horário.",
  "instance": "/appointment",
  "traceId": "00-8f3c2a1b9d4e5f6a7b8c9d0e1f2a3b4c-00f067aa0ba902b7-00"
}
```

### 2.2. Estrutura de Erro de Validação de Contrato (`ValidationProblemDetails`)

Quando os dados enviados violam anotações de formato ou obrigatoriedade (`[Required]`, `[StringLength]`, `[RegularExpression]`, `[Range]`), a API retorna HTTP `400` contendo o objeto `errors` detalhado por propriedade:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "Cpf": [
      "O CPF deve conter 11 dígitos numéricos ou o formato 000.000.000-00."
    ],
    "PhoneNumbers": [
      "O cliente deve ter no mínimo 1 número de contato."
    ]
  },
  "traceId": "00-8f3c2a1b9d4e5f6a7b8c9d0e1f2a3b4c-00f067aa0ba902b7-00"
}
```

### 2.3. Tabela Global de Status HTTP e Exceções

| Status HTTP | `title` Retornado | Causa / Exceção Origem | Ação Recomendada para o Consumidor |
| :--- | :--- | :--- | :--- |
| **`400 Bad Request`** | `"Regra de negócio violada"` | `DomainException` — Violação de invariantes de domínio (conflito de horário, duração inválida, status incompatível, etc.). | Exibir ou tratar a mensagem contida em `detail`. |
| **`400 Bad Request`** | `"Requisição malformada"` | `BadHttpRequestException` — JSON sintaticamente inválido ou datas fora do padrão ISO 8601. | Revisar a serialização JSON e o offset das datas. |
| **`400 Bad Request`** | `"One or more validation errors occurred."` | Falha nas validações de entrada (`DataAnnotations`). | Ler o objeto `errors` e corrigir os campos apontados. |
| **`404 Not Found`** | `"Recurso não encontrado"` (ou `"Not Found"`) | `NotFoundException` (entidade inexistente) ou rota não mapeada (`UseStatusCodePages`). | Verificar o identificador consultado ou a URL chamada. |
| **`405 Method Not Allowed`** | `"Method Not Allowed"` | Verbo HTTP não suportado para a rota informada. | Verificar o método HTTP (`GET`, `POST`, `PUT`, `PATCH`, `DELETE`). |
| **`409 Conflict`** | `"Conflito de concorrência"` | `DbUpdateConcurrencyException` — Concorrência otimista no banco de dados. | Recarregar o recurso (`GET`) e reenviar a operação. |
| **`500 Internal Server Error`** | `"Erro interno do servidor"` | Falha inesperada não tratada. | Registrar o `traceId` da resposta para suporte técnico. |

---

## 3. Endpoints — Prestadores de Serviço (`/api/service-provider`)

### 3.1. Cadastrar Prestador de Serviço

Cria um novo prestador de serviço e define sua janela diária de atendimento.

* **Rota:** `POST /api/service-provider`
* **Corpo da Requisição (`ServiceProviderInputDto`):**

| Campo | Tipo | Obrigatório | Regras e Validações |
| :--- | :--- | :--- | :--- |
| `name` | `string` | Sim | Entre **3 e 100 caracteres**. |
| `cpf` | `string` | Sim | 11 dígitos (`00000000000`) ou formatado (`000.000.000-00`). |
| `email` | `string` | Sim | Formato de e-mail válido. |
| `calendarId` | `string?` (nullable) | Não | Identificador da agenda externa (ex.: ID do Google Calendar). |
| `workStartTime` | `TimeOnly` | Sim | Horário de início do expediente (`HH:mm:ss`). Não pode ser igual a `workEndTime`. |
| `workEndTime` | `TimeOnly` | Sim | Horário de término do expediente (`HH:mm:ss`). Se menor que `workStartTime`, ativa automaticamente `isOvernightShift = true`. |

**Exemplo de Entrada:**
```json
{
  "name": "Dra. Mariana Costa",
  "cpf": "123.456.789-00",
  "email": "mariana.costa@clinica.com.br",
  "calendarId": "mariana.agenda@group.calendar.google.com",
  "workStartTime": "08:00:00",
  "workEndTime": "18:00:00"
}
```

* **Saída de Sucesso (`201 Created` — `ServiceProviderOutDto`):**
  * Inclui o cabeçalho `Location` apontando para `/api/service-provider/{id}`.

```json
{
  "id": "a1b2c3d4-e5f6-7890-abcd-ef1234567890",
  "name": "Dra. Mariana Costa",
  "cpf": "12345678900",
  "email": "mariana.costa@clinica.com.br",
  "calendarId": "mariana.agenda@group.calendar.google.com",
  "workStartTime": "08:00:00",
  "workEndTime": "18:00:00",
  "isOvernightShift": false,
  "isActive": true
}
```

* **Exceções Possíveis:** `400 Bad Request` (campos inválidos ou `workStartTime == workEndTime`).

---

### 3.2. Buscar Prestador por ID

* **Rota:** `GET /api/service-provider/{id}`
* **Parâmetros de Rota:** `id` (`Guid`, obrigatório).
* **Saída de Sucesso (`200 OK` — `ServiceProviderOutDto`):** Mesmo formato do item 3.1.
* **Exceções Possíveis:** `404 Not Found` (prestador não localizado).

---

### 3.3. Atualizar Prestador de Serviço

Substitui os dados cadastrais e a jornada de trabalho de um prestador existente.

* **Rota:** `PUT /api/service-provider/{id}`
* **Parâmetros de Rota:** `id` (`Guid`, obrigatório).
* **Corpo da Requisição (`ServiceProviderInputDto`):** Mesmo contrato do item 3.1.
* **Saída de Sucesso (`200 OK` — `ServiceProviderOutDto`):** Mesmo formato do item 3.1.
* **Exceções Possíveis:** `400 Bad Request`, `404 Not Found`, `409 Conflict`.

---

### 3.4. Excluir Prestador de Serviço

* **Rota:** `DELETE /api/service-provider/{id}`
* **Parâmetros de Rota:** `id` (`Guid`, obrigatório).
* **Saída de Sucesso (`204 No Content`):** Sem corpo de resposta.
* **Exceções Possíveis:** `404 Not Found`, `409 Conflict`.

---

### 3.5. Listar Prestadores (Resumo)

Retorna uma lista resumida de prestadores limitada pela quantidade solicitada.

* **Rota:** `GET /api/service-provider/list/{limit}`
* **Parâmetros de Rota:**
  * `limit` (`int`, obrigatório): Quantidade máxima de registros desejada.
    * Se `limit <= 0`, a API retorna um array vazio `[]`.
    * O teto máximo por requisição é **25** (valores acima de `25` são automaticamente reduzidos para `25`).

* **Saída de Sucesso (`200 OK` — `ProviderSummaryOutDto[]`):**

```json
[
  {
    "id": "a1b2c3d4-e5f6-7890-abcd-ef1234567890",
    "name": "Dra. Mariana Costa",
    "isActive": true
  }
]
```

---

### 3.6. Ativar Prestador de Serviço *(Ainda será implementada)*

> **Status:** A regra de domínio (`ActiveAccount()`) e o serviço já existem, mas o endpoint no `ServiceProviderController` **ainda será implementado**.

* **Rota Prevista:** `PATCH /api/service-provider/{id}/activate`
* **Parâmetros de Rota:** `id` (`Guid`, obrigatório).
* **Corpo da Requisição:** Sem corpo.
* **Comportamento:** Define `isActive = true` para o prestador.
* **Saída Prevista:** `200 OK` (`ServiceProviderOutDto`) ou `204 No Content`.
* **Exceções Possíveis:** `404 Not Found`.

---

### 3.7. Inativar Prestador de Serviço *(Ainda será implementada)*

> **Status:** A regra de domínio (`InactiveAccount()`) e o serviço já existem, mas o endpoint no `ServiceProviderController` **ainda será implementado**.

* **Rota Prevista:** `PATCH /api/service-provider/{id}/inactivate`
* **Parâmetros de Rota:** `id` (`Guid`, obrigatório).
* **Corpo da Requisição:** Sem corpo.
* **Comportamento:** Define `isActive = false` para o prestador.
* **Saída Prevista:** `200 OK` (`ServiceProviderOutDto`) ou `204 No Content`.
* **Exceções Possíveis:** `404 Not Found`.

---

## 4. Endpoints — Clientes (`/customers`)

### 4.1. Cadastrar Cliente

* **Rota:** `POST /customers`
* **Corpo da Requisição (`CustomerInputDto`):**

| Campo | Tipo | Obrigatório | Regras e Validações |
| :--- | :--- | :--- | :--- |
| `name` | `string` | Sim | Entre **3 e 100 caracteres**. |
| `cpf` | `string` | Sim | 11 dígitos (`00000000000`) ou formatado (`000.000.000-00`). |
| `phoneNumbers` | `string[]` | Sim | Mínimo de **1 telefone**. Cada item deve conter **10 ou 11 dígitos** (DDD + número). Duplicatas são removidas automaticamente. |

**Exemplo de Entrada:**
```json
{
  "name": "Carlos Eduardo Silva",
  "cpf": "987.654.321-09",
  "phoneNumbers": [
    "(11) 99123-4567",
    "1133445566"
  ]
}
```

* **Saída de Sucesso (`201 Created` — `CustomerOutDto`):**
  * Inclui o cabeçalho `Location` apontando para `/customers/{id}`.

```json
{
  "id": "f47ac10b-58cc-4372-a567-0e02b2c3d479",
  "name": "Carlos Eduardo Silva",
  "cpf": "98765432109",
  "phoneNumbers": [
    "11991234567",
    "1133445566"
  ],
  "isActive": true
}
```

* **Exceções Possíveis:** `400 Bad Request` (CPF inválido, lista vazia ou telefone com quantidade de dígitos diferente de 10 ou 11).

---

### 4.2. Buscar Cliente por ID

* **Rota:** `GET /customers/{id}`
* **Parâmetros de Rota:** `id` (`Guid`, obrigatório).
* **Saída de Sucesso (`200 OK` — `CustomerOutDto`):** Mesmo formato do item 4.1.
* **Exceções Possíveis:** `404 Not Found`.

---

### 4.3. Atualizar Cliente

Substitui nome, CPF e a lista completa de telefones do cliente.

* **Rota:** `PUT /customers/{id}`
* **Parâmetros de Rota:** `id` (`Guid`, obrigatório).
* **Corpo da Requisição (`CustomerInputDto`):** Mesmo contrato do item 4.1.
* **Saída de Sucesso (`200 OK` — `CustomerOutDto`):** Mesmo formato do item 4.1.
* **Exceções Possíveis:** `400 Bad Request`, `404 Not Found`, `409 Conflict`.

---

### 4.4. Excluir Cliente

* **Rota:** `DELETE /customers/{id}`
* **Parâmetros de Rota:** `id` (`Guid`, obrigatório).
* **Saída de Sucesso (`204 No Content`):** Sem corpo de resposta.
* **Exceções Possíveis:** `404 Not Found`, `409 Conflict`.

---

### 4.5. Listar Clientes (Resumo)

* **Rota:** `GET /customers/list/{limit}`
* **Parâmetros de Rota:**
  * `limit` (`int`, obrigatório): Quantidade máxima desejada. Valores `<= 0` retornam `[]`; valores `> 25` são limitados a **25**.

* **Saída de Sucesso (`200 OK` — `CustomerSummaryOutDto[]`):**

```json
[
  {
    "id": "f47ac10b-58cc-4372-a567-0e02b2c3d479",
    "name": "Carlos Eduardo Silva",
    "cpf": "98765432109",
    "isActive": true
  }
]
```

---

### 4.6. Ativar Cliente *(Ainda será implementada)*

> **Status:** A regra de domínio (`ActiveAccount()`) e o serviço já existem, mas o endpoint no `CustomerController` **ainda será implementado**.

* **Rota Prevista:** `PATCH /customers/{id}/activate`
* **Parâmetros de Rota:** `id` (`Guid`, obrigatório).
* **Corpo da Requisição:** Sem corpo.
* **Comportamento:** Define `isActive = true` para o cliente.
* **Saída Prevista:** `200 OK` (`CustomerOutDto`) ou `204 No Content`.
* **Exceções Possíveis:** `404 Not Found`.

---

### 4.7. Inativar Cliente *(Ainda será implementada)*

> **Status:** A regra de domínio (`InactiveAccount()`) e o serviço já existem, mas o endpoint no `CustomerController` **ainda será implementado**.

* **Rota Prevista:** `PATCH /customers/{id}/inactivate`
* **Parâmetros de Rota:** `id` (`Guid`, obrigatório).
* **Corpo da Requisição:** Sem corpo.
* **Comportamento:** Define `isActive = false` para o cliente.
* **Saída Prevista:** `200 OK` (`CustomerOutDto`) ou `204 No Content`.
* **Exceções Possíveis:** `404 Not Found`.

---

## 5. Endpoints — Agendamentos (`/appointment`)

### 5.1. Consultar Horários Livres do Prestador

Calcula as janelas de tempo disponíveis dentro do expediente do prestador, descontando os compromissos existentes na agenda externa e respeitando a duração mínima solicitada.

* **Rota:** `GET /appointment/provider/{providerId}/free-slots`
* **Parâmetros de Rota:**
  * `providerId` (`Guid`, obrigatório): ID do prestador de serviço.
* **Parâmetros de Query (Query String):**

| Parâmetro | Tipo | Obrigatório | Exemplo | Regras |
| :--- | :--- | :--- | :--- | :--- |
| `start` | `DateOnly` | Sim | `2026-11-20` | Não pode ser maior que `end` nem anterior à data atual (UTC). |
| `end` | `DateOnly` | Sim | `2026-11-25` | Intervalo máximo de **35 dias** a partir de `start` (se exceder, é ajustado automaticamente para `start + 35 dias`). |
| `duration` | `TimeSpan` | Sim | `00:30:00` | Duração entre **10 e 90 minutos** (`00:10:00` a `01:30:00`) e **múltipla de 5 minutos**. |

**Exemplo de Requisição:**
```http
GET /appointment/provider/a1b2c3d4-e5f6-7890-abcd-ef1234567890/free-slots?start=2026-11-20&end=2026-11-21&duration=00:30:00
```

* **Saída de Sucesso (`200 OK` — `FreeSlotsResponse`):**
  * Retorna uma lista de dias (`days`) contendo janelas contínuas livres (`timePeriods`) onde cabe ao menos um atendimento da duração informada. Dias sem disponibilidade são omitidos.

```json
{
  "days": [
    {
      "date": "2026-11-20",
      "timePeriods": [
        {
          "start": "2026-11-20T08:00:00+00:00",
          "end": "2026-11-20T12:00:00+00:00"
        },
        {
          "start": "2026-11-20T14:00:00+00:00",
          "end": "2026-11-20T18:00:00+00:00"
        }
      ]
    }
  ]
}
```

* **Exceções Possíveis:**
  * `400 Bad Request`: `start > end`, `start` no passado, `duration` fora de 10–90 min ou não múltipla de 5 min, ou prestador sem `calendarId` cadastrado.
  * `404 Not Found`: Prestador não encontrado.

---

### 5.2. Pesquisar Agendamentos (Filtros e Paginação)

* **Rota:** `GET /appointment`
* **Parâmetros de Query (`SearchAppointmentsRequest` — todos opcionais):**

| Parâmetro | Tipo | Padrão | Regras |
| :--- | :--- | :--- | :--- |
| `providerId` | `Guid` | `null` | Filtra por ID do prestador. |
| `customerId` | `Guid` | `null` | Filtra por ID do cliente. |
| `status` | `AppointmentStatus` | `null` | Filtra por status (`Scheduled`/`0`, `Completed`/`1`, `Canceled`/`2`). |
| `periodStart` | `DateTimeOffset` | `null` | Início do período de busca (ISO 8601). |
| `periodEnd` | `DateTimeOffset` | `null` | Fim do período de busca (ISO 8601). |
| `page` | `int` | `1` | Número da página (`>= 1`). |
| `pageSize` | `int` | `25` | Itens por página (`1` a `25`). |

**Exemplo de Requisição:**
```http
GET /appointment?providerId=a1b2c3d4-e5f6-7890-abcd-ef1234567890&status=Scheduled&page=1&pageSize=10
```

* **Saída de Sucesso (`200 OK` — `PagedResult<Appointment>`):**
  * **Observação:** Este endpoint serializa a entidade `Appointment` dentro de `items` (onde o título é retornado como `appointmentTitle` e inclui `createdAt`). Graças ao `JsonStringEnumConverter` global, o campo `status` também é serializado como `string`.

```json
{
  "items": [
    {
      "id": "9b1deb4d-3b7d-4bad-9bdd-2b0d7b3dcb6d",
      "providerId": "a1b2c3d4-e5f6-7890-abcd-ef1234567890",
      "customerId": "f47ac10b-58cc-4372-a567-0e02b2c3d479",
      "externalEventId": "evt_google_987654",
      "start": "2026-11-20T14:00:00-03:00",
      "end": "2026-11-20T14:30:00-03:00",
      "createdAt": "2026-11-18T03:00:00+00:00",
      "appointmentTitle": "Consulta de Rotina",
      "status": "Scheduled",
      "observations": "Paciente solicitou retorno."
    }
  ],
  "totalCount": 1,
  "page": 1,
  "pageSize": 10
}
```

* **Exceções Possíveis:** `400 Bad Request` (parâmetros de paginação fora do intervalo `page >= 1` / `pageSize` entre `1` e `25`, ou formatos inválidos).

---

### 5.3. Criar Agendamento

Valida disponibilidade interna e externa, cria o evento na agenda externa do prestador (quando aplicável) e persiste o agendamento.

* **Rota:** `POST /appointment`
* **Corpo da Requisição (`AppointmentInputDto`):**

| Campo | Tipo | Obrigatório | Regras e Validações |
| :--- | :--- | :--- | :--- |
| `providerId` | `Guid` | Sim | ID válido do prestador (`!= Guid.Empty`). |
| `customerId` | `Guid` | Sim | ID válido do cliente (`!= Guid.Empty`). |
| `start` | `DateTimeOffset` | Sim | Data/hora de início no padrão ISO 8601 com offset. |
| `end` | `DateTimeOffset` | Sim | Deve ser posterior a `start`. Duração entre **10 e 90 minutos** e **múltipla de 5 minutos**. |
| `title` | `string` | Sim | Entre **3 e 100 caracteres**. Apenas letras, números, espaços e pontuações comuns (`, . - ' ( )`). |
| `status` | `AppointmentStatus` | Não | Padrão: `"Scheduled"` (`0`). Se `start < agora (UTC)`, não pode ser `Scheduled`; se `start > agora (UTC)`, não pode ser `Completed`. |
| `observations` | `string?` (nullable) | Não | Máximo de **500 caracteres**. Apenas texto padrão e quebras de linha (sem caracteres especiais/HTML/JS). |

**Exemplo de Entrada:**
```json
{
  "providerId": "a1b2c3d4-e5f6-7890-abcd-ef1234567890",
  "customerId": "f47ac10b-58cc-4372-a567-0e02b2c3d479",
  "start": "2026-11-20T14:00:00-03:00",
  "end": "2026-11-20T14:30:00-03:00",
  "title": "Consulta de Rotina",
  "status": "Scheduled",
  "observations": "Primeira avaliação clínica."
}
```

* **Comportamento por Status:**
  * `Scheduled`: Verifica conflito de horário no banco interno (prestador e cliente) e na agenda externa; se livre, cria o evento na agenda externa e preenche `externalEventId`.
  * `Completed`: Cria o registro retroativo na agenda externa e preenche `externalEventId`.
  * `Canceled`: Registra apenas no banco interno (`externalEventId` permanece `null`).

* **Saída de Sucesso (`200 OK` — `AppointmentOutDto`):**

```json
{
  "id": "9b1deb4d-3b7d-4bad-9bdd-2b0d7b3dcb6d",
  "providerId": "a1b2c3d4-e5f6-7890-abcd-ef1234567890",
  "customerId": "f47ac10b-58cc-4372-a567-0e02b2c3d479",
  "start": "2026-11-20T14:00:00-03:00",
  "end": "2026-11-20T14:30:00-03:00",
  "title": "Consulta de Rotina",
  "status": "Scheduled",
  "observations": "Primeira avaliação clínica.",
  "externalEventId": "evt_google_987654"
}
```

* **Exceções Possíveis:**
  * `400 Bad Request`: Conflito de horário interno ou na agenda externa, duração inválida, regra retroativa/futura de status violada, caracteres inválidos no título/observações ou prestador sem `calendarId`.
  * `404 Not Found`: `customerId` ou `providerId` não encontrados.

---

### 5.4. Atualizar Detalhes do Agendamento

Atualiza o título e as observações de um agendamento ativo e sincroniza a alteração com a agenda externa.

* **Rota:** `PUT /appointment/{appointmentId}`
* **Parâmetros de Rota:** `appointmentId` (`Guid`, obrigatório).
* **Corpo da Requisição (`AppointmentUpdateDto`):**

| Campo | Tipo | Obrigatório | Regras e Validações |
| :--- | :--- | :--- | :--- |
| `title` | `string` | Sim | Entre **3 e 100 caracteres** (mesmas regras de caracteres do `POST`). |
| `observations` | `string?` (nullable) | Não | Máximo de **500 caracteres** (mesmas regras de caracteres do `POST`). |

**Exemplo de Entrada:**
```json
{
  "title": "Consulta de Rotina - Retorno",
  "observations": "Trazer exames laboratoriais."
}
```

* **Regras de Negócio:**
  * **Apenas agendamentos com status `Scheduled` podem ser alterados.**
  * Não altera data/horário, cliente ou prestador.

* **Saída de Sucesso (`200 OK` — `AppointmentOutDto`):** Mesmo formato do item 5.3.
* **Exceções Possíveis:**
  * `400 Bad Request`: Agendamento já está `Completed` ou `Canceled`, validação de texto falhou ou prestador sem `calendarId`.
  * `404 Not Found`: Agendamento ou prestador não encontrado.
  * `409 Conflict`.

---

### 5.5. Cancelar Agendamento

Cancela um agendamento existente e remove o evento correspondente da agenda externa (caso vinculado).

* **Rota:** `PATCH /appointment/{appointmentId}/cancel`
* **Parâmetros de Rota:** `appointmentId` (`Guid`, obrigatório).
* **Corpo da Requisição:** Sem corpo.
* **Regras de Negócio:**
  * Agendamentos com status `Completed` **não** podem ser cancelados.

* **Saída de Sucesso (`204 No Content`):** Sem corpo de resposta.
* **Exceções Possíveis:**
  * `400 Bad Request`: Agendamento já está `Completed` ou prestador sem `calendarId`.
  * `404 Not Found`: Agendamento ou prestador não encontrado.
  * `409 Conflict`.