# Agendamento Local

[![CI](https://github.com/viniciussolique39/SaaS-Agendamento/actions/workflows/ci.yml/badge.svg)](https://github.com/viniciussolique39/SaaS-Agendamento/actions/workflows/ci.yml)

Sistema de agendamento para pequenos negócios (barbearia, salão, clínica, estúdio) que **funciona sem internet**:

- **Servidor local** em .NET 10 rodando como Serviço do Windows na porta `3030`;
- **Portal web** (Blazor) servido pelo próprio servidor, para o dono e a recepção;
- **App Android** (.NET MAUI) 100% offline, que sincroniza sozinho quando está no mesmo Wi-Fi.

Nada é apagado de verdade e toda alteração fica registrada na auditoria.

![Sincronização do app com o servidor](docs/imagens/sincronizacao.gif)

## O problema

Muitos negócios pequenos ainda agendam no caderno ou no WhatsApp porque os sistemas prontos dependem de
internet estável e de mensalidade. Aqui tudo roda num computador da própria loja. O celular do profissional
continua funcionando mesmo sem sinal e acerta as contas com o servidor quando volta ao Wi-Fi.

## Funcionalidades

**Agenda**
- Visão por dia (uma coluna por profissional) e por semana, com cores por status e faixas fora do expediente.
- Horários livres calculados como expediente − intervalo − bloqueios − agendamentos, fatiados pela duração do serviço.
- Impede dois agendamentos no mesmo horário para o mesmo profissional; encaixe manual marcado como encaixe.
- Status (Agendado, Confirmado, Em atendimento, Concluído, Cancelado, Faltou), remarcação e cancelamento com motivo.
- Trilha de cada agendamento: criado por, remarcações (de → para), mudanças de status e pagamentos.
- Agendamento recorrente (semanal, quinzenal, mensal), avisando as datas ocupadas e permitindo mudar ou encerrar as seguintes.
- Lista de espera: ao cancelar, o sistema mostra na hora quem combina com o horário liberado e encaixa com um clique.

**Atendimento e caixa**
- Comanda com serviços e produtos, quantidade, desconto e pagamento dividido (Pix, cartão, dinheiro com troco).
- Recibo em PDF numerado (A4 ou térmica 80 mm); no app, compartilhado pelo WhatsApp.

**Clientes**
- Cadastro com busca por nome ou telefone e observações datadas com autor.
- Histórico com total gasto, ticket médio, visitas, frequência, faltas e preferidos.
- Histórico de alterações do cadastro (quem mudou o quê, de quê para quê).
- Importação de `.xlsx` e `.csv` com prévia, mapeamento de colunas, duplicados pelo telefone e relatório de erros.

**Gestão**
- Relatórios de faturamento (por dia, serviço, produto e forma de pagamento) e comissões por profissional.
- Taxa de faltas e cancelamentos, clientes novos × recorrentes e clientes sumidos.
- Usuários com perfis Administrador, Recepção e Profissional (o profissional vê só a própria agenda).
- Auditoria completa com filtros e exportação em CSV, e lixeira para restaurar registros excluídos.
- Backup diário automático do banco (mantém os 30 mais recentes) e restauração pelo portal.

## Arquitetura

```mermaid
flowchart LR
    subgraph PC["Computador da loja (Windows)"]
        direction TB
        S["Agendamento.Server<br/>Serviço do Windows<br/>API + Portal Blazor"]
        DB[("SQLite<br/>ProgramData\Agendamento")]
        S --- DB
    end

    N["Navegador<br/>(recepção, dono)"] -- "http://ip:3030" --> S

    subgraph Cel["Celular Android (offline)"]
        direction TB
        A["Agendamento.Mobile<br/>.NET MAUI"]
        L[("SQLite local")]
        A --- L
    end

    A -- "UDP 3031: onde está o servidor?" --> S
    A -- "push / pull (HTTP 3030, token)" --> S

    SH["Agendamento.Shared<br/>entidades, regras de disponibilidade,<br/>conflitos, recibo PDF, contratos"]
    SH -.-> S
    SH -.-> A
```

- **Servidor é a fonte da verdade.** O celular trabalha numa cópia local e envia as mudanças quando sincroniza.
- **Regras no `Shared`.** Disponibilidade, conflito de horário, status, comanda, recorrência e recibo rodam iguais no servidor e no app offline.
- **IDs GUID gerados no cliente**, para criar registros offline sem colisão. Datas sempre em UTC, exibidas no fuso do negócio.
- **Auditoria automática** por interceptors do EF Core: exclusão sempre lógica, carimbos, `SyncVersion` global e `AuditLog` somente inclusão (protegido também por triggers no banco).

### Como a sincronização funciona

1. **Pareamento:** o portal gera um QR Code com o endereço, um código de uso único e o `ServerId`. O app troca o código por um token permanente; o servidor guarda só o hash.
2. **Descoberta:** ao conectar no Wi-Fi, o app tenta o último IP; se não responder, faz broadcast UDP na porta 3031 e só aceita o servidor com o `ServerId` pareado.
3. **Push:** os registros pendentes vão em lotes, na ordem de dependência. O servidor faz *upsert* pelo GUID: reenviar o mesmo lote não duplica nada.
4. **Pull:** o app pede tudo com `SyncVersion` maior que o último recebido (número do servidor, nunca o relógio do celular).
5. **Conflitos:**
   - mesmo campo editado nos dois lados: vence a alteração mais recente daquele campo, e a versão perdedora vai para o `AuditLog`;
   - dois agendamentos criados offline no mesmo horário: o servidor aceita os dois e marca ambos em vermelho até a recepção resolver;
   - exclusão de um lado e edição do outro: a exclusão prevalece, com alerta.

## Telas

| | |
|---|---|
| ![Agenda do dia](docs/imagens/agenda-dia.png) | ![Agenda da semana](docs/imagens/agenda-semana.png) |
| Agenda do dia, uma coluna por profissional | Semana de um profissional |
| ![Novo agendamento](docs/imagens/novo-agendamento.png) | ![Detalhes do agendamento](docs/imagens/detalhes-agendamento.png) |
| Novo agendamento com horários livres | Status, remarcação, pagamento e trilha |
| ![Comanda](docs/imagens/comanda.png) | ![Histórico do cliente](docs/imagens/historico-cliente.png) |
| Comanda com produto e pagamento dividido | Histórico e indicadores do cliente |
| ![Relatórios](docs/imagens/relatorios.png) | ![Auditoria](docs/imagens/auditoria.png) |
| Relatórios de faturamento | Auditoria com antes e depois |

## Instalação no Windows

1. Baixe `Agendamento-vX.Y.Z-windows.zip` na página de [Releases](https://github.com/viniciussolique39/SaaS-Agendamento/releases) e extraia.
2. Execute **`Instalador.exe`**. O Windows pede permissão de administrador uma única vez. O instalador:
   - copia o servidor para `C:\Program Files\Agendamento` e cria `C:\ProgramData\Agendamento` (banco, logs, backups);
   - registra o serviço **Agendamento - Servidor** (`AgendamentoService`), com início automático atrasado e reinício em caso de falha;
   - libera as portas 3030 (TCP) e 3031 (UDP) no Firewall, só para a rede local;
   - inicia o serviço, testa `http://localhost:3030/api/sync/ping` e mostra o endereço do portal na rede.
3. Rodar o instalador de novo **atualiza** o sistema, mantendo banco, logs, backups e configuração.

O serviço aparece no `services.msc` e inicia sozinho com o Windows; o portal e o app nunca pedem permissão
de administrador. Para modo sem perguntas, use `Instalador.exe /silent`.

**Desinstalar:** execute `Desinstalador.exe`. Ele remove o serviço, as regras do firewall e os arquivos do
programa, e por padrão **mantém os dados**. `Desinstalador.exe /silent /removerdados` remove tudo.

Configuração: `C:\Program Files\Agendamento\config\appsettings.json` (porta, porta de descoberta, pasta de dados, hora do backup).

## Acesso ao portal

Abra `http://localhost:3030` no computador da loja, ou `http://<ip-do-computador>:3030` em outro aparelho da rede.

- Primeiro acesso: usuário **`admin`**, senha **`admin`**. A troca de senha é obrigatória.
- Documentação da API (Swagger) para o Administrador: `http://localhost:3030/swagger`.

## App Android

1. Copie `Agendamento.apk` (da Release, ou de `app\mobile` da pasta extraída) para o celular (Android 8.0 ou superior).
2. Abra o arquivo e permita **instalar de fonte desconhecida** quando o Android pedir.
3. **Parear:** no portal, abra **Dispositivos → Parear novo aparelho**, escolha o usuário do celular e gere o QR Code.
   No app, abra **Sincronização → Ler QR Code**, ou toque em "Digitar endereço e código".
4. Pronto: o app funciona sem rede e sincroniza ao conectar no Wi-Fi da loja, a cada poucos minutos e em segundo plano.

Um aparelho perdido pode ser **bloqueado** ou **removido** em Dispositivos a qualquer momento.

## Desenvolvimento

Requisitos: [.NET SDK 10](https://dotnet.microsoft.com/download). Para o app: `dotnet workload install maui-android`, JDK 21 e o Android SDK.

Testes:

```bash
dotnet test
```

Servidor em modo desenvolvimento (banco em `src/Agendamento.Server/dados-dev`):

```bash
cp src/Agendamento.Server/appsettings.Development.example.json src/Agendamento.Server/appsettings.Development.json
```

```bash
dotnet run --project src/Agendamento.Server
```

Dados de demonstração (barbearia fictícia, 4 profissionais, 80 clientes e 3 meses de agendamentos; senhas `demo123`):

```bash
dotnet run --project src/Agendamento.Server -- --popular-demo
```

### Gerar a pasta final (Windows ou Linux com PowerShell 7)

```powershell
pwsh build/build-release.ps1 -Versao 1.0.0
```

Gera `dist/Agendamento/` com `Instalador.exe`, `Desinstalador.exe` e `app/`. O script falha se encontrar
qualquer arquivo fora das regras (documentação, símbolos de depuração, scripts ou código-fonte).

Para incluir o APK assinado, a keystore e a senha vêm de variáveis de ambiente, nunca do repositório:

```powershell
$env:AGENDAMENTO_KEYSTORE = "C:\chaves\agendamento.keystore"
$env:AGENDAMENTO_KEYSTORE_SENHA = "<senha>"
pwsh build/build-release.ps1 -Versao 1.0.0 -GerarApk
```

Criar a keystore uma única vez (guarde-a fora do repositório; sem ela não é possível atualizar o app por cima):

```bash
keytool -genkeypair -keystore agendamento.keystore -alias agendamento -keyalg RSA -keysize 2048 -validity 10000
```

### Integração contínua e releases

- **CI** (a cada push e pull request): formatação, build, testes no Linux e instalação real como serviço num runner Windows (instalar, reiniciar, atualizar, desinstalar).
- **Release** (ao publicar uma tag `v*`): gera o APK assinado, a pasta final compactada e cria a GitHub Release com os dois anexos.
  Para o APK sair sempre com a mesma assinatura, cadastre os secrets `ANDROID_KEYSTORE_BASE64` (a keystore em base64) e `ANDROID_KEYSTORE_SENHA`.

## Estrutura

```
src/
  Agendamento.Shared/         entidades, regras, recibo PDF e contratos de sincronização
  Agendamento.Server/         API, portal Blazor, Serviço do Windows, sincronização e backup
  Agendamento.Mobile/         app .NET MAUI (Android) com SQLite local
  Agendamento.Instalador/     Instalador.exe
  Agendamento.Desinstalador/  Desinstalador.exe
tests/
  Agendamento.Tests/          disponibilidade, conflitos, sincronização, API e app
build/
  build-release.ps1           monta a pasta final
```

## Tecnologias

C# 14 · .NET 10 · ASP.NET Core (Minimal APIs) · Blazor · Entity Framework Core · SQLite · .NET MAUI ·
CommunityToolkit.Mvvm · Serilog · BCrypt · QRCoder · ZXing.Net.Maui · WorkManager · xUnit · Playwright · GitHub Actions

## Próximos passos

Acesso pela internet com HTTPS, página pública para o cliente agendar, lembretes por WhatsApp/SMS/e-mail,
bot de WhatsApp, várias empresas no mesmo sistema, versão iOS, controle de caixa e de estoque.
