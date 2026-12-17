# Testes Unitários — Leva 1 (Regras de Negócio)

Esta primeira leva contém **90 testes unitários** executados com **xUnit**, `FakeTimeProvider` e repositórios fake em memória (sem banco de dados e sem chamadas reais ao Google Calendar). O objetivo é validar as regras de negócio centrais, bloqueios de conflito e consistência dos fluxos de domínio e serviço.

![Resultado da execução dos 90 testes](./resultado-testes-leva-1.png)

---

## Resumo da Execução

* **Total:** 90 testes aprovados
* **Escopo:** Domínio (`Appointment`, `PaginationDefaults`, `ConflictException`) e serviços (`AppointmentService`, `CustomerService`, `ProviderService`)
* **Estrutura:** `Tests/Domain/`, `Tests/Services/` e `Tests/Fakes/`

---

## O que esta leva testa

### 1. Domínio — `Domain/AppointmentTests.cs`

Avalia as invariantes e transições de estado da entidade `Appointment`:

* Rejeita criação com `ProviderId` ou `CustomerId` vazio e título nulo/vazio.
* Rejeita término igual ou anterior ao início.
* Valida duração permitida: mínimo de 10 min, máximo de 90 min e múltiplos de 5 min.
* Bloqueia agendamento `Scheduled` no passado e permite registros retroativos como `Completed` ou `Canceled`.
* Garante **RN0040**: bloqueia `Completed` no futuro e permite conclusão no instante exato ou passado.
* Permite `Canceled` no futuro.
* `UpdateDetails`: atualiza título e observações apenas em `Scheduled`, rejeita título vazio e bloqueia edição em `Completed`/`Canceled`.
* `Cancel`: bloqueia cancelamento de `Completed` e garante idempotência para `Scheduled`/`Canceled`.
* `Complete`: bloqueia conclusão de `Canceled`.
* `LinkExternalEvent`: rejeita ID externo nulo, vazio ou com espaços.

### 2. Helpers e Exceções — `Domain/HelpersAndExceptionTests.cs`

* `PaginationDefaults.NormalizePage`: garante página mínima `1` para entradas `<= 0`.
* `PaginationDefaults.NormalizePageSize`: garante limite padrão/máximo `25` para entradas `<= 0` ou acima do limite, mantendo valores válidos entre `1` e `25`.
* `ConflictException`: garante cópia defensiva do dicionário de detalhes e inicialização vazia quando não informado.

### 3. Agendamentos — `Services/AppointmentServiceTests.cs`

Avalia os fluxos, conflitos e consistência de `AppointmentService`:

* Bloqueia criação sem `Start`/`End`, com cliente ou prestador inexistente (`NotFoundException`) e com cliente ou prestador inativo em status `Scheduled`.
* Bloqueia horário fora do expediente sem consultar a agenda externa.
* Bloqueia conflito no banco (incluindo mesmo cliente com outro prestador) sem criar evento externo.
* Garante **RN0025**: prestador sem agenda externa salva normalmente sem chamar `ICalendarIntegrationService`.
* Bloqueia criação quando a agenda externa está ocupada.
* Valida rollback compensatório: se o banco falhar após criar evento na agenda externa, solicita o cancelamento do evento criado.
* Permite registro retroativo `Completed` com `FakeTimeProvider` mesmo com cadastros inativos, e `Canceled` sem criar evento externo.
* Bloqueia `Scheduled` retroativo com base no relógio congelado (`FakeTimeProvider`).
* Garante **RF0052 / RN0050**: `UpdateAppointmentAsync` sincroniza título e observações na agenda externa.
* Garante **RN0035**: `CancelAppointmentAsync` é idempotente se já cancelado; quando ativo, exclui na agenda externa antes de persistir, preserva o `ExternalEventId` e propaga falha do banco para nova tentativa.
* Garante **RNF0015 / RNF0016**: normaliza `Page` e `PageSize` na busca paginada.
* Retorna `NotFoundException` ao buscar agendamento inexistente.

### 4. Disponibilidade — `Services/AvailabilityServiceTests.cs`

Avalia o cálculo de horários livres (`free-slots`) e ocupados (`busy-slots`):

* Rejeita data inicial maior que final e durações inválidas (fora de 10–90 min ou não múltiplas de 5).
* Rejeita busca de horários livres anterior ao dia local do prestador, respeitando virada de fuso horário.
* Garante **RN0048**: arredonda o horário atual do dia vigente para o próximo múltiplo de 5 min e descarta o dia se o tempo restante for menor que a duração.
* Garante **RNF0043 / RNF0046**: limita a busca de horários livres a no máximo 42 dias inclusivos.
* Garante **RN0025 / RN0051**: mescla períodos ocupados sobrepostos e adjacentes entre banco e agenda externa, descartando lacunas menores que a duração solicitada.
* Garante **RN0039**: calcula corretamente turnos noturnos que atravessam a meia-noite.
* Garante **RF0055**: em `busy-slots`, mantém datas passadas, recorta eventos longos aos limites do turno e ignora eventos totalmente fora do expediente.
* Não chama agenda externa em `busy-slots` quando o prestador não possui `CalendarId`.

### 5. Cadastros e Filtros — `Services/CustomerAndProviderServiceTests.cs`

Avalia inativação e busca em `CustomerService` e `ProviderService`:

* Garante inativação idempotente (não atualiza nem consulta pendências se já estiver inativo).
* Bloqueia inativação com agendamentos `Scheduled` pendentes lançando `ConflictException` (409) com `totalPending` e `pendingAppointments`.
* Limita a lista `pendingAppointments` a 25 resumos mantendo o `totalPending` real (cenário com 30 pendentes).
* Permite inativação quando há apenas agendamentos `Completed` e `Canceled`.
* Higieniza e normaliza filtros parciais (`Name`, `Cpf`, `PhoneNumber`, `Email`), converte filtros vazios para `null` e normaliza paginação.

---

## O que fica para as próximas levas

Esta leva cobre apenas testes unitários em memória. As próximas etapas devem cobrir:

* Testes unitários de `Cpf`, `Email`, `Customer`, `Provider`, `DataNormalizer` e `GlobalExceptionHandler`.
* Testes de `GoogleCalendarService` simulando erros `403`/`404` e falhas no JSON de `freeBusy`.
* Testes de integração com PostgreSQL real (`FromSqlInterpolated`, `HasConflictAsync`, paginação e concorrência).
* Casos de borda complementares (`Activate*Async`, `NotFoundException` em edição/cancelamento e limite de 42 dias em `busy-slots`).
