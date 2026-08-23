# PwMirror

Aplicação Windows em C#/.NET 10 e WPF para coordenar múltiplas instâncias do Perfect World. **M0–M5** estão concluídos e validados no profile MetaPW observado.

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
- seleção individual de `Space`, `F1`–`F8` e `1`–`9`;
- disjuntor global que só ativa com Primary, ao menos um Secondary e uma tecla habilitada;
- captura de teclado físico somente quando o foreground pertence ao Primary;
- envio de `KeyDown/KeyUp` aos Secondaries selecionados por `PostMessage`;
- desarme emergencial por `Ctrl+Shift+F12`;
- desativação automática de segurança quando os participantes selecionados mudam;
- eventos de ativação, captura, envio e falha no log.

Follow, Party, CharacterId e Teleport ainda não funcionam. Os respectivos controles permanecem desabilitados; não existe comportamento simulado. O nick permanece indisponível quando a janela não possui um título explicitamente reconhecido.

O M2 possui uma ferramenta separada de diagnóstico somente leitura. Ela procura um nick conhecido na memória de um PID para gerar evidência, mas não representa um offset/profile validado e não está ligada à interface.

O M5 foi validado com filtro individual de teclas, liga/desliga, bloqueio fora do Primary, desarme emergencial, três Secondaries e supressão de auto-repeat. Cliques nos slots não fazem parte do escopo.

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

## Probe experimental de input do M5

Com o PID de destino e uma tecla que possa ser testada com segurança naquele personagem:

```powershell
.\.dotnet\dotnet.exe run --project PwMirror.Diagnostics\PwMirror.Diagnostics.csproj -- input <PID> <Space|F1-F8|1-9>
```

O comando posta um único par `WM_KEYDOWN/WM_KEYUP`. A mensagem “enfileirada” não prova que o jogo a processou; a reação precisa ser confirmada visualmente no cliente de destino em background.

## Validação do Keyboard Mirror

1. execute o PwMirror e clique em **Atualizar**;
2. escolha o Primary e marque um ou mais Secondaries;
3. marque somente teclas seguras para o teste;
4. clique em **ATIVAR**;
5. coloque o cliente Primary em foreground e pressione uma tecla marcada;
6. confirme a mesma tecla nos Secondaries;
7. confirme que a tecla não replica quando outro aplicativo está em foreground;
8. use `Ctrl+Shift+F12` e confirme que o estado muda imediatamente para **DESATIVADO**.

O mirror ignora auto-repeat enquanto a tecla permanece pressionada. A detecção de chat/campo de texto ainda não foi resolvida; mantenha desmarcadas as teclas numéricas se for digitar no chat durante esta validação.

## Documentação

- [Arquitetura](docs/architecture.md)
- [Roadmap](docs/roadmap.md)
- [Pesquisa técnica](docs/research/README.md)

## Limites de segurança

M0/M1 usam apenas enumeração de processos e APIs Windows de consulta. O diagnóstico do M2 pode abrir um processo com `PROCESS_QUERY_INFORMATION | PROCESS_VM_READ`, enumerar regiões legíveis e chamar `ReadProcessMemory`. Não há escrita de memória, injeção de DLL, execução dentro do cliente, manipulação de rede/pacotes ou tentativa de contornar anti-cheat.
