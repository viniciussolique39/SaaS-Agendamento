# Agendamento Local

Sistema de agendamento para pequenos negócios (barbearia, salão, clínica, estúdio) que funciona **sem internet**:

- **Servidor local** em .NET 10 rodando como Serviço do Windows na porta `3030`;
- **Portal web** (Blazor) servido pelo próprio servidor, para o dono e a recepção;
- **App Android** (.NET MAUI) 100% offline, que sincroniza sozinho quando está na mesma rede Wi-Fi.

Tudo tem histórico completo: nada é apagado de verdade e toda alteração fica registrada na auditoria.

> Projeto em construção. Este README é atualizado a cada etapa.

## Estrutura

```
src/
  Agendamento.Shared/   modelos, regras de negócio e contratos de sincronização
  Agendamento.Server/   API, portal web e Serviço do Windows
tests/
  Agendamento.Tests/    testes automatizados
```

## Como rodar (desenvolvimento)

Pré-requisito: [.NET SDK 10](https://dotnet.microsoft.com/download).

```bash
dotnet tool restore
dotnet build
dotnet test
```

## Tecnologias

C# 14 · .NET 10 · ASP.NET Core · Entity Framework Core · SQLite · xUnit
