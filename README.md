# PwMirror

Aplicação Windows em C#/.NET 10 e WPF para, futuramente, coordenar múltiplas instâncias do Perfect World. **M0 (Fundação)** até **M4 (Mirror Engine)** estão concluídos para o profile MetaPW validado.

## Estado atual

Funciona hoje:

- shell WPF em MVVM;
- interface dividida entre `Espelho` (uso diário) e `Diagnóstico` (dados técnicos);
- configuração do nome de processo em `PwMirror.App/settings.json`;
- descoberta manual de todos os processos com os nomes configurados;
- PID, HWND, título da janela e arquitetura x86/x64/Arm64 quando acessíveis;
- enumeração Win32 de janelas de nível superior por PID, sem depender apenas da heurística `Process.MainWindowHandle`;
- remoção/inclusão de clientes a cada clique em **Atualizar**;
- diagnóstico na UI e logs JSON Lines em `%LOCALAPPDATA%\PwMirror\logs`;
- estado vazio quando nenhum cliente está aberto.
- identificação segura do nick quando o título termina em um sufixo configurado, atualmente `::MetaPW`;
- profile de integração registrado como `MetaPW-WindowTitle-v1` quando a regra corresponde.
- seleção de exatamente um personagem identificado como Primary;
- lista de Secondaries que exclui automaticamente o Primary;
- seleção de zero ou vários Secondaries, reconciliada por PID após cada atualização.
- disjuntor global que só ativa com Primary e ao menos um Secondary;
- desativação automática de segurança quando os participantes selecionados mudam;
- eventos `MirrorEnabled` e `MirrorDisabled` no log.

O disjuntor global já funciona como estado central, mas ainda não existe captura/envio de input. Também não funcionam Follow, Party, CharacterId e Teleport. Os respectivos controles permanecem desabilitados; não existe comportamento simulado. O nick permanece indisponível quando a janela não possui um título explicitamente reconhecido.

O M2 possui uma ferramenta separada de diagnóstico somente leitura. Ela procura um nick conhecido na memória de um PID para gerar evidência, mas não representa um offset/profile validado e não está ligada à interface.

Na aba `Espelho`, a coluna esquerda permite selecionar o Primary e os Secondaries em uma lista virtualizada/rolável sem limite fixo. A coluna direita reserva teclas, Follow, Teleport, Party e o disjuntor global. A aba `Diagnóstico` mantém PID, HWND, título, arquitetura, status e atualização manual fora do fluxo diário.

## Pré-requisitos

- Windows x64 compatível com .NET 10;
- SDK .NET 10.0.302 ou patch compatível;
- Visual Studio 2026 com workload de desenvolvimento desktop .NET, ou `dotnet` CLI;
- Git.

Neste workspace o SDK está instalado localmente em `.dotnet/`. Em PowerShell:

```powershell
.\.dotnet\dotnet.exe restore PwMirror.sln
.\.dotnet\dotnet.exe build PwMirror.sln --configuration Debug
.\.dotnet\dotnet.exe test PwMirror.sln --configuration Debug
.\.dotnet\dotnet.exe run --project PwMirror.App\PwMirror.App.csproj
```

Com um SDK 10 global, substitua `.\.dotnet\dotnet.exe` por `dotnet`.

## Configuração

O M1 consulta somente nomes explicitamente configurados:

```json
{
  "clientDiscovery": {
    "processNames": ["elementclient", "elementclient_64"]
  },
  "characterDiscovery": {
    "windowTitleProfiles": [
      {
        "id": "MetaPW-WindowTitle-v1",
        "suffix": "::MetaPW"
      }
    ]
  }
}
```

`elementclient_64` foi validado nesta máquina em 2026-08-22; `elementclient` permanece como alias compatível com outras instalações. O sufixo `.exe` não deve ser incluído.

O parser não tenta inferir nomes de títulos desconhecidos. Outros servidores devem declarar seu próprio sufixo somente depois de observação e validação.

## Diagnóstico experimental do M2

Com o PID e o nick visível naquele cliente:

```powershell
.\.dotnet\dotnet.exe run --project PwMirror.Diagnostics\PwMirror.Diagnostics.csproj -- <PID> "<NICK>"
```

A ferramenta usa somente acesso de consulta/leitura, procura UTF-8 e UTF-16LE e não grava o nick. Endereços encontrados são candidatos temporários; não devem ser copiados para `PerfectWorldProfile` sem a sequência de validações descrita em `docs/research/character-name.md`.

## Documentação

- [Arquitetura](docs/architecture.md)
- [Roadmap](docs/roadmap.md)
- [Pesquisa técnica](docs/research/README.md)

## Limites de segurança

M0/M1 usam apenas enumeração de processos e APIs Windows de consulta. O diagnóstico do M2 pode abrir um processo com `PROCESS_QUERY_INFORMATION | PROCESS_VM_READ`, enumerar regiões legíveis e chamar `ReadProcessMemory`. Não há escrita de memória, injeção de DLL, execução dentro do cliente, manipulação de rede/pacotes ou tentativa de contornar anti-cheat.
