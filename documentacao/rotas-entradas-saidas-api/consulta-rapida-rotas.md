# AgendamentosAPI — Rotas, entradas e saídas

## Convenções

- JSON UTF-8 em `camelCase`. Sem autenticação.
- Data e hora: ISO 8601 em **UTC** (`"2026-11-20T17:00:00Z"`).
- `workStartTime` / `workEndTime`: `HH:mm:ss`, interpretados em UTC.
- `date`, `start`, `end` no free-slots: `YYYY-MM-DD`. `duration`: `HH:mm:ss`.
- CPF: 11 dígitos ou `000.000.000-00` (saída: só dígitos).
- Telefone: 10 ou 11 dígitos, com ou sem máscara (saída: só dígitos, sem duplicados).
- `AppointmentStatus`: `Scheduled` (0), `Completed` (1), `Canceled` (2). Saída sempre em texto.
- Listas resumidas: máximo de 25 itens.

## Erros

Todo erro é `application/problem+json`.

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Regra de negócio violada",
  "status": 400,
  "detail": "O período informado já possui um agendamento...",
  "instance": "/appointment",
  "traceId": "00-8f3c2a1b...-00"
}
```

Erro de validação de campos (`400`) acrescenta `errors`:

```json
{ "title": "One or more validation errors occurred.", "status": 400,
  "errors": { "Cpf": ["O CPF deve conter 11 dígitos numéricos ou o formato 000.000.000-00."] },
  "traceId": "..." }
```

| Status | Causa |
|---|---|
| 400 | Regra de negócio violada, campo inválido ou JSON/data malformados |
| 404 | Recurso ou rota inexistente |
| 409 | Conflito de concorrência (recarregar e reenviar) |
| 500 | Erro inesperado (informar o `traceId` ao suporte) |

---

## Prestadores — `/api/service-provider`

| Método | Rota | Entrada | Saída |
|---|---|---|---|
| POST | `/api/service-provider` | `ServiceProviderInput` | `201` `ServiceProviderOut` |
| GET | `/api/service-provider/{id}` | — | `200` `ServiceProviderOut` |
| PUT | `/api/service-provider/{id}` | `ServiceProviderInput` | `200` `ServiceProviderOut` |
| DELETE | `/api/service-provider/{id}` | — | `204` |
| GET | `/api/service-provider/list/{limit}` | — | `200` `ProviderSummary[]` |

**ServiceProviderInput**

| Campo | Tipo | Obrig. | Regra |
|---|---|---|---|
| `name` | string | sim | 3 a 100 caracteres |
| `cpf` | string | sim | CPF válido |
| `email` | string | sim | e-mail válido |
| `calendarId` | string? | não | ID do Google Calendar (necessário para agendar) |
| `workStartTime` | `HH:mm:ss` | sim | diferente de `workEndTime` |
| `workEndTime` | `HH:mm:ss` | sim | se menor que o início, `isOvernightShift = true` |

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

**ProviderSummary** (lista)

```json
[ { "id": "a1b2c3d4-e5f6-7890-abcd-ef1234567890", "name": "Dra. Mariana Costa", "isActive": true } ]
```

---

## Clientes — `/customers`

| Método | Rota | Entrada | Saída |
|---|---|---|---|
| POST | `/customers` | `CustomerInput` | `201` `CustomerOut` |
| GET | `/customers/{id}` | — | `200` `CustomerOut` |
| PUT | `/customers/{id}` | `CustomerInput` | `200` `CustomerOut` |
| DELETE | `/customers/{id}` | — | `204` |
| GET | `/customers/list/{limit}` | — | `200` `CustomerSummary[]` |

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

**CustomerSummary** (lista)

```json
[ { "id": "f47ac10b-58cc-4372-a567-0e02b2c3d479", "name": "Carlos Eduardo Silva", "cpf": "98765432109", "isActive": true } ]
```

---

## Agendamentos — `/appointment`

| Método | Rota | Entrada | Saída |
|---|---|---|---|
| GET | `/appointment/provider/{providerId}/free-slots` | query | `200` `FreeSlots` |
| GET | `/appointment` | query | `200` `PagedResult` |
| POST | `/appointment` | `AppointmentInput` | `200` `AppointmentOut` |
| PUT | `/appointment/{appointmentId}` | `AppointmentUpdate` | `200` `AppointmentOut` |
| PATCH | `/appointment/{appointmentId}/cancel` | — | `204` |

### Horários livres

`GET /appointment/provider/{providerId}/free-slots?start=2026-11-20&end=2026-11-21&duration=00:30:00`

| Query | Tipo | Regra |
|---|---|---|
| `start` | `YYYY-MM-DD` | não pode ser anterior a hoje (UTC) nem maior que `end` |
| `end` | `YYYY-MM-DD` | máximo de 35 dias após `start` |
| `duration` | `HH:mm:ss` | de 00:10:00 a 01:30:00, múltiplo de 5 min |

Requer prestador com `calendarId`. Dias sem disponibilidade são omitidos.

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

Atenção: aqui o título vem como `appointmentTitle`; nas demais rotas é `title`.

### Criar

**AppointmentInput**

| Campo | Tipo | Obrig. | Regra |
|---|---|---|---|
| `providerId` | guid | sim | prestador existente, com `calendarId` |
| `customerId` | guid | sim | cliente existente |
| `start` | data/hora UTC | sim | — |
| `end` | data/hora UTC | sim | posterior a `start`; duração de 10 a 90 min, múltipla de 5 |
| `title` | string | sim | 3 a 100 caracteres; letras, números, espaços e `, . - ' ( )` |
| `status` | enum | não | padrão `Scheduled`; passado não pode ser `Scheduled`, futuro não pode ser `Completed` |
| `observations` | string? | não | até 500 caracteres, sem HTML/JS |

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

Conflito de horário (interno ou no Google Calendar) retorna `400` com a regra violada em `detail`.

### Atualizar título e observações

Só para agendamentos `Scheduled`. Não altera horário, cliente nem prestador.

```json
{ "title": "Consulta de Rotina - Retorno", "observations": "Trazer exames laboratoriais." }
```

Saída: `AppointmentOut`. Regras de `title` e `observations` iguais às da criação.

### Cancelar

`PATCH /appointment/{appointmentId}/cancel` — sem corpo, resposta `204`. Agendamento `Completed` não pode ser cancelado (`400`). Remove o evento do Google Calendar.

---

## Ainda não implementadas

`PATCH /api/service-provider/{id}/activate` e `/inactivate`; `PATCH /customers/{id}/activate` e `/inactivate`.
