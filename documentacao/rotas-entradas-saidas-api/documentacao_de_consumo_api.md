# AgendamentosAPI — Guia de consumo

Contrato completo da API: convenções, tipos, regras de negócio, erros por rota e modelos de entrada e saída.

## Convenções

| Recurso | Rota base |
|---|---|
| Prestadores (`ServiceProvider`) | `/api/service-provider` |
| Clientes (`Customer`) | `/customers` |
| Agendamentos (`Appointment`) | `/appointment` |

- Sem prefixo global de rotas. Há redirecionamento para HTTPS (`UseHttpsRedirection`); prefira chamar via `https://`.
- Requisições com corpo (`POST`, `PUT`) e todas as respostas: JSON UTF-8 (`Content-Type: application/json`, `Accept: application/json`).
- Saída em `camelCase`. Na entrada, os nomes são *case-insensitive*; envie em `camelCase`.
- Enums: na entrada aceitam nome ou número; na saída vêm sempre como texto.
- Sem autenticação: todos os endpoints estão abertos.
- Em `Development`: OpenAPI em `/openapi/v1.json` e Scalar em `/scalar/v1`.

### Fuso horário

- A API trabalha em **UTC**. Envie todo instante em UTC (`"2026-11-20T17:00:00Z"`); datas sem offset retornam `400`.
- `workStartTime` e `workEndTime` também são **UTC**, embora `TimeOnly` não carregue fuso.
- A conversão para o fuso de exibição é responsabilidade do consumidor. Interprete os instantes das respostas como instantes (não como horário local) e converta ao exibir.
- Os dias de `free-slots` (`date`, `start`, `end`) são dias UTC.

### Tipos e formatos

| Tipo | Formato | Exemplo | Observação |
|---|---|---|---|
| `Guid` | UUID de 36 caracteres | `"3fa85f64-5717-4562-b3fc-2c963f66afa6"` | Não pode ser vazio (`0000...`) |
| `DateTimeOffset` | ISO 8601 em UTC | `"2026-11-20T17:30:00Z"` | Sem offset: `400` |
| `DateOnly` | `YYYY-MM-DD` | `"2026-11-20"` | Usado no `free-slots` |
| `TimeOnly` | `HH:mm:ss` ou `HH:mm` | `"11:00:00"` | Expediente do prestador (UTC) |
| `TimeSpan` | `HH:mm:ss` | `"00:30:00"` | Duração |
| CPF | 11 dígitos ou `000.000.000-00` | `"123.456.789-01"` | Saída: só os 11 dígitos |
| Telefone | DDD + 8 ou 9 dígitos | `"(11) 98888-7777"` | Máscara removida; duplicatas eliminadas; saída: 10 ou 11 dígitos |

`AppointmentStatus`: `0` / `Scheduled` (agendado) · `1` / `Completed` (concluído) · `2` / `Canceled` (cancelado).

---

## Erros

Todo erro é `application/problem+json` (RFC 7807) e traz `traceId`.

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Regra de negócio violada",
  "status": 400,
  "detail": "O período informado já possui um agendamento no sistema interno...",
  "instance": "/appointment",
  "traceId": "00-8f3c2a1b9d4e5f6a7b8c9d0e1f2a3b4c-00f067aa0ba902b7-00"
}
```

Falha de validação de campos (`[Required]`, `[StringLength]`, `[RegularExpression]`, `[Range]`) acrescenta `errors` por propriedade:

```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "Cpf": ["O CPF deve conter 11 dígitos numéricos ou o formato 000.000.000-00."],
    "PhoneNumbers": ["O cliente deve ter no mínimo 1 número de contato."]
  },
  "traceId": "00-8f3c2a1b...-00"
}
```

| Status | `title` | Causa | Ação do consumidor |
|---|---|---|---|
| 400 | `Regra de negócio violada` | `DomainException`: conflito de horário, duração inválida, status incompatível etc. | Tratar a mensagem de `detail` |
| 400 | `Requisição malformada` | JSON inválido ou data fora do padrão ISO 8601 | Revisar serialização e datas |
| 400 | `One or more validation errors occurred.` | Falha de validação de campos | Corrigir os campos de `errors` |
| 404 | `Recurso não encontrado` / `Not Found` | Entidade inexistente ou rota não mapeada | Verificar id e URL |
| 405 | `Method Not Allowed` | Verbo não suportado na rota | Verificar o método HTTP |
| 409 | `Conflito de concorrência` | Concorrência otimista no banco | Recarregar (`GET`) e reenviar |
| 500 | `Erro interno do servidor` | Falha inesperada | Registrar o `traceId` para o suporte |

---

## Prestadores — `/api/service-provider`

| Método | Rota | Entrada | Saída | Erros |
|---|---|---|---|---|
| POST | `/api/service-provider` | `ServiceProviderInput` | `201` `ServiceProviderOut` + `Location` | 400 |
| GET | `/api/service-provider/{id}` | — | `200` `ServiceProviderOut` | 404 |
| PUT | `/api/service-provider/{id}` | `ServiceProviderInput` | `200` `ServiceProviderOut` | 400, 404, 409 |
| DELETE | `/api/service-provider/{id}` | — | `204` | 404, 409 |
| GET | `/api/service-provider/list/{limit}` | — | `200` `ProviderSummary[]` | — |

`PUT` substitui todos os dados cadastrais e a jornada. Em `list/{limit}`: `limit <= 0` retorna `[]`; o máximo é 25.

**ServiceProviderInput**

| Campo | Tipo | Obrig. | Regra |
|---|---|---|---|
| `name` | string | sim | 3 a 100 caracteres |
| `cpf` | string | sim | CPF válido |
| `email` | string | sim | e-mail válido |
| `calendarId` | string? | não | ID do Google Calendar; sem ele não há `free-slots` nem agendamento |
| `workStartTime` | `HH:mm:ss` | sim | UTC; diferente de `workEndTime` |
| `workEndTime` | `HH:mm:ss` | sim | UTC; se menor que o início, `isOvernightShift = true` |

```json
{
  "name": "Dra. Mariana Costa",
  "cpf": "123.456.789-00",
  "email": "mariana.costa@clinica.com.br",
  "calendarId": "mariana.agenda@group.calendar.google.com",
  "workStartTime": "11:00:00",
  "workEndTime": "21:00:00"
}
```

**ServiceProviderOut**

```json
{
  "id": "a1b2c3d4-e5f6-7890-abcd-ef1234567890",
  "name": "Dra. Mariana Costa",
  "cpf": "12345678900",
  "email": "mariana.costa@clinica.com.br",
  "calendarId": "mariana.agenda@group.calendar.google.com",
  "workStartTime": "11:00:00",
  "workEndTime": "21:00:00",
  "isOvernightShift": false,
  "isActive": true
}
```

**ProviderSummary**

```json
[ { "id": "a1b2c3d4-e5f6-7890-abcd-ef1234567890", "name": "Dra. Mariana Costa", "isActive": true } ]
```

---

## Clientes — `/customers`

| Método | Rota | Entrada | Saída | Erros |
|---|---|---|---|---|
| POST | `/customers` | `CustomerInput` | `201` `CustomerOut` + `Location` | 400 |
| GET | `/customers/{id}` | — | `200` `CustomerOut` | 404 |
| PUT | `/customers/{id}` | `CustomerInput` | `200` `CustomerOut` | 400, 404, 409 |
| DELETE | `/customers/{id}` | — | `204` | 404, 409 |
| GET | `/customers/list/{limit}` | — | `200` `CustomerSummary[]` | — |

`PUT` substitui nome, CPF e a lista completa de telefones. Em `list/{limit}`: `limit <= 0` retorna `[]`; o máximo é 25.

**CustomerInput**

| Campo | Tipo | Obrig. | Regra |
|---|---|---|---|
| `name` | string | sim | 3 a 100 caracteres |
| `cpf` | string | sim | CPF válido |
| `phoneNumbers` | string[] | sim | mínimo 1; cada um com 10 ou 11 dígitos |

```json
{
  "name": "Carlos Eduardo Silva",
  "cpf": "987.654.321-09",
  "phoneNumbers": ["(11) 99123-4567", "1133445566"]
}
```

**CustomerOut**

```json
{
  "id": "f47ac10b-58cc-4372-a567-0e02b2c3d479",
  "name": "Carlos Eduardo Silva",
  "cpf": "98765432109",
  "phoneNumbers": ["11991234567", "1133445566"],
  "isActive": true
}
```

**CustomerSummary**

```json
[ { "id": "f47ac10b-58cc-4372-a567-0e02b2c3d479", "name": "Carlos Eduardo Silva", "cpf": "98765432109", "isActive": true } ]
```

---

## Agendamentos — `/appointment`

| Método | Rota | Entrada | Saída | Erros |
|---|---|---|---|---|
| GET | `/appointment/provider/{providerId}/free-slots` | query | `200` `FreeSlots` | 400, 404 |
| GET | `/appointment` | query | `200` `PagedResult` | 400 |
| POST | `/appointment` | `AppointmentInput` | `200` `AppointmentOut` | 400, 404 |
| PUT | `/appointment/{appointmentId}` | `AppointmentUpdate` | `200` `AppointmentOut` | 400, 404, 409 |
| PATCH | `/appointment/{appointmentId}/cancel` | — | `204` | 400, 404, 409 |

### Horários livres

`GET /appointment/provider/{providerId}/free-slots?start=2026-11-20&end=2026-11-21&duration=00:30:00`

Calcula as janelas livres dentro do expediente, descontando os compromissos da agenda externa.

| Query | Tipo | Regra |
|---|---|---|
| `start` | `YYYY-MM-DD` | não pode ser anterior a hoje (UTC) nem maior que `end` |
| `end` | `YYYY-MM-DD` | intervalo máximo de 35 dias a partir de `start` (se exceder, é ajustado para `start + 35 dias`) |
| `duration` | `HH:mm:ss` | de `00:10:00` a `01:30:00`, múltiplo de 5 minutos |

Cada período em `timePeriods` é uma janela contínua onde cabe ao menos um atendimento da duração pedida. Dias sem disponibilidade são omitidos.

```json
{
  "days": [
    {
      "date": "2026-11-20",
      "timePeriods": [
        { "start": "2026-11-20T11:00:00+00:00", "end": "2026-11-20T15:00:00+00:00" },
        { "start": "2026-11-20T17:00:00+00:00", "end": "2026-11-20T21:00:00+00:00" }
      ]
    }
  ]
}
```

Erros: `400` (`start > end`, `start` no passado, `duration` inválida, prestador sem `calendarId`); `404` (prestador inexistente).

### Pesquisar

`GET /appointment?providerId={guid}&status=Scheduled&page=1&pageSize=10`

| Query | Tipo | Padrão | Regra |
|---|---|---|---|
| `providerId` | guid | — | filtro |
| `customerId` | guid | — | filtro |
| `status` | enum | — | `Scheduled`, `Completed` ou `Canceled` |
| `periodStart` | data/hora UTC | — | início do período |
| `periodEnd` | data/hora UTC | — | fim do período |
| `page` | int | 1 | ≥ 1 |
| `pageSize` | int | 25 | 1 a 25 |

Esta rota serializa a entidade `Appointment`: o título vem como `appointmentTitle` (nas demais rotas é `title`) e há `createdAt`.

```json
{
  "items": [
    {
      "id": "9b1deb4d-3b7d-4bad-9bdd-2b0d7b3dcb6d",
      "providerId": "a1b2c3d4-e5f6-7890-abcd-ef1234567890",
      "customerId": "f47ac10b-58cc-4372-a567-0e02b2c3d479",
      "externalEventId": "evt_google_987654",
      "start": "2026-11-20T17:00:00+00:00",
      "end": "2026-11-20T17:30:00+00:00",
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

Erro: `400` (paginação fora do intervalo ou formato inválido).

### Criar

Valida disponibilidade interna e externa, cria o evento na agenda do prestador e persiste o agendamento.

**AppointmentInput**

| Campo | Tipo | Obrig. | Regra |
|---|---|---|---|
| `providerId` | guid | sim | prestador existente, com `calendarId` |
| `customerId` | guid | sim | cliente existente |
| `start` | data/hora UTC | sim | — |
| `end` | data/hora UTC | sim | posterior a `start`; duração de 10 a 90 min, múltipla de 5 |
| `title` | string | sim | 3 a 100 caracteres; letras, números, espaços e `, . - ' ( )` |
| `status` | enum | não | padrão `Scheduled`; se `start` está no passado (UTC) não pode ser `Scheduled`; se está no futuro não pode ser `Completed` |
| `observations` | string? | não | até 500 caracteres; texto simples e quebras de linha, sem HTML/JS |

Comportamento por `status`:

- `Scheduled`: verifica conflito no banco (prestador e cliente) e na agenda externa; se livre, cria o evento e preenche `externalEventId`.
- `Completed`: cria o registro retroativo na agenda externa e preenche `externalEventId`.
- `Canceled`: grava só no banco; `externalEventId` fica `null`.

```json
{
  "providerId": "a1b2c3d4-e5f6-7890-abcd-ef1234567890",
  "customerId": "f47ac10b-58cc-4372-a567-0e02b2c3d479",
  "start": "2026-11-20T17:00:00Z",
  "end": "2026-11-20T17:30:00Z",
  "title": "Consulta de Rotina",
  "status": "Scheduled",
  "observations": "Primeira avaliação clínica."
}
```

**AppointmentOut**

```json
{
  "id": "9b1deb4d-3b7d-4bad-9bdd-2b0d7b3dcb6d",
  "providerId": "a1b2c3d4-e5f6-7890-abcd-ef1234567890",
  "customerId": "f47ac10b-58cc-4372-a567-0e02b2c3d479",
  "start": "2026-11-20T17:00:00+00:00",
  "end": "2026-11-20T17:30:00+00:00",
  "title": "Consulta de Rotina",
  "status": "Scheduled",
  "observations": "Primeira avaliação clínica.",
  "externalEventId": "evt_google_987654"
}
```

Erros: `400` (conflito de horário interno ou externo, duração inválida, regra de status violada, caracteres inválidos, prestador sem `calendarId`); `404` (`providerId` ou `customerId` inexistente).

### Atualizar título e observações

Só agendamentos `Scheduled` podem ser alterados. Não muda horário, cliente nem prestador. A alteração é sincronizada com a agenda externa.

| Campo | Tipo | Obrig. | Regra |
|---|---|---|---|
| `title` | string | sim | 3 a 100 caracteres (mesmas regras da criação) |
| `observations` | string? | não | até 500 caracteres (mesmas regras da criação) |

```json
{ "title": "Consulta de Rotina - Retorno", "observations": "Trazer exames laboratoriais." }
```

Saída: `AppointmentOut`. Erros: `400` (já está `Completed` ou `Canceled`, texto inválido, prestador sem `calendarId`); `404` (agendamento ou prestador inexistente); `409`.

### Cancelar

`PATCH /appointment/{appointmentId}/cancel` — sem corpo, resposta `204`. Remove o evento correspondente da agenda externa. Agendamento `Completed` não pode ser cancelado.

Erros: `400` (`Completed` ou prestador sem `calendarId`); `404` (agendamento ou prestador inexistente); `409`.

---

## Ainda não implementadas

Regra de domínio e serviço já existem; falta o endpoint. Sem corpo; saída prevista `200` (objeto atualizado) ou `204`; erro `404`.

| Rota prevista | Efeito |
|---|---|
| `PATCH /api/service-provider/{id}/activate` | `isActive = true` |
| `PATCH /api/service-provider/{id}/inactivate` | `isActive = false` |
| `PATCH /customers/{id}/activate` | `isActive = true` |
| `PATCH /customers/{id}/inactivate` | `isActive = false` |
