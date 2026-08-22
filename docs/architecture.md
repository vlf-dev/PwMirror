# Arquitetura

## Decisões

A solution preserva a separação proposta, com um refinamento: `PwMirror.Windows` descobre processos sem conhecer Perfect World; `PwMirror.PerfectWorld` aplica a política configurável de quais nomes representam candidatos a cliente. Isso permite testar a regra do produto sem chamar Win32 e reutilizar/substituir a implementação do sistema operacional.

```text
PwMirror.App (WPF/MVVM, composition root)
    ├── PwMirror.PerfectWorld (política de integração)
    │       └── PwMirror.Core (modelos e contratos)
    └── PwMirror.Windows (Process/Win32)
            └── PwMirror.Core

PwMirror.Tests → todos os projetos
PwMirror.Diagnostics → PwMirror.Windows (ferramentas experimentais, fora da UI)
```

## Projetos

### PwMirror.Core

Não depende de WPF nem Win32. Contém:

- `PwClient`, `ProcessSnapshot` e enums de diagnóstico;
- contrato `IProcessCatalog` para observação de processos;
- contrato `IClientDiscovery` consumido pelo ViewModel;
- `MirrorSession` para centralizar Primary, Secondaries e o estado global futuro;
- configuração JSON;
- logging JSONL sem dependência externa.

`MirrorSession` implementa as invariantes do M3: o Primary não pode ser Secondary, trocar o Primary remove a seleção conflitante e clientes desaparecidos são removidos durante a reconciliação por PID. O comportamento de input continua fora do escopo até M5.

`MirrorEngine` implementa o disjuntor do M4. A ativação exige Primary e pelo menos um Secondary; uma alteração real nesse conjunto desarma a sessão por segurança. Um refresh que apenas atualiza os objetos e mantém os mesmos PIDs não desarma. A engine ainda não captura nem envia input.

### PwMirror.Windows

Implementa `IProcessCatalog` com `System.Diagnostics.Process`. `Win32WindowCatalog` enumera janelas de nível superior com `EnumWindows`, associa cada HWND ao PID e permite que o discovery escolha preferencialmente uma janela visível/titulada. `Process.MainWindowHandle` permanece como fallback. A arquitetura é consultada com `OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION)` e `IsWow64Process2`; handles abertos pelo PwMirror são sempre fechados.

Para a fase experimental do M2, também contém `ProcessMemoryStringScanner`. Esse componente genérico abre o processo somente com `PROCESS_QUERY_INFORMATION | PROCESS_VM_READ`, enumera páginas com `VirtualQueryEx` e lê regiões acessíveis com `ReadProcessMemory`. Ele não conhece offsets ou estruturas do Perfect World, não escreve memória e possui limites explícitos de bytes/resultados.

O retorno pode ser parcial: falhar ao consultar arquitetura não descarta um PID/HWND já encontrado.

### PwMirror.PerfectWorld

`PerfectWorldClientDiscovery` recebe os nomes configurados, mapeia snapshots para `PwClient`, consulta `ICharacterReader` e registra transições de detecção/remoção/identificação.

`WindowTitleCharacterReader` implementa o M2 sem Win32 direto: consome o título já capturado, exige correspondência com um profile configurado e devolve `CharacterIdentity`. Para MetaPW, o profile atual reconhece somente o sufixo `::MetaPW`; qualquer outro formato retorna ausência de identidade sem tentativa de adivinhação.

`PerfectWorldProfile` centraliza os campos de offsets futuros. Todos são opcionais e nenhum profile concreto/offset foi criado. Um valor só deve entrar após pesquisa e validação no cliente alvo.

### PwMirror.App

WPF com `CommunityToolkit.Mvvm`. `App.xaml.cs` é o composition root explícito: carrega configurações, constrói logger/catálogo/discovery/ViewModel e abre a janela. DI container não foi adicionado porque o grafo atual é pequeno e estático.

O `MainViewModel` depende de `IClientDiscovery`, `IAppLogger` e `MirrorEngine`. Ele projeta os clientes identificados em candidatos a Primary e Secondaries, preservando as seleções por PID durante uma atualização, e expõe o estado da engine ao WPF. XAML não conhece processos, formato de título ou Perfect World.

A janela possui duas abas. `Espelho` concentra apenas seleção de personagens, teclas, automações e o disjuntor global; os controles ainda sem milestone permanecem desabilitados. `Diagnóstico` contém o discovery técnico. A lista de Secondaries usa virtualização/recycling do WPF e rolagem, sem limite lógico de personagens.

### PwMirror.Tests

Testa domínio/configuração, mapeamento e transições de discovery, estado do ViewModel, busca de padrões e integrações seguras do catálogo/scanner com o próprio processo de teste.

### PwMirror.Diagnostics

Executável CLI deliberadamente separado da aplicação. Recebe `PID` e um nick conhecido e reporta apenas encoding, métricas e endereços candidatos. Seu propósito é engenharia de validação; nenhum resultado isolado se torna automaticamente um profile.

## Logging

Cada linha é um objeto JSON em `%LOCALAPPDATA%\PwMirror\logs\pwmirror-AAAAmmdd.jsonl`. Eventos implementados incluem início/fim da aplicação, configuração, discovery, identificação, seleção de participantes, ativação/desativação do mirror e erros inesperados.

## Fluxo do M1

```text
Botão Atualizar
  → MainViewModel
  → IClientDiscovery
  → PerfectWorldClientDiscovery
  → IProcessCatalog
  → SystemProcessCatalog / Windows
  → PwClient[]
  → ObservableCollection
  → área de diagnóstico
```

## Evolução prevista

As integrações futuras dependerão de contratos apenas quando houver técnica concreta a substituir. Interfaces como `IFollowService` não foram criadas ainda porque não existe contrato comportamental validado; serão introduzidas no milestone correspondente, antes da implementação escolhida.
