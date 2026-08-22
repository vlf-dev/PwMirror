# GlassBot — análise estática de referência

## Objetivo e limites

Avaliar o executável fornecido pelo usuário como referência histórica para perguntas específicas sobre integração com Perfect World.

Esta análise é exclusivamente estática. O executável não foi iniciado, carregado por reflexão nem autorizado como dependência. Nenhum código, offset ou comportamento do GlassBot será copiado automaticamente para o PwMirror.

## Arquivo analisado

| Campo | Valor | Estado |
|---|---|---|
| Nome | `GlassBot.exe` | **CONFIRMADO** |
| Tamanho | `711,680` bytes | **CONFIRMADO** |
| SHA-256 | `13FD08BCBB7C7F93FD724B160E48D46CB00EE1FB89F79722D74A43B13B09082D` | **CONFIRMADO** |
| Assinatura digital | ausente | **CONFIRMADO** |
| Arquitetura PE | x64 / PE32+ | **CONFIRMADO** |
| Runtime | .NET Framework 4 (`v4.0.30319`) | **CONFIRMADO** |
| UI | Windows Forms | **CONFIRMADO** pelas referências de assembly |
| File/Product version | `1.0.0.0` | **CONFIRMADO** como metadata |
| File description | `Bot onmyown 172` | **CONFIRMADO** como metadata; significado da versão **NÃO VALIDADO** |
| Original filename | `Bot onmyown.exe` | **CONFIRMADO** como metadata |

Uma pesquisa pública pelo SHA-256 exato não retornou resultado. Isso não comprova segurança nem comportamento malicioso.

## Ofuscação

Há forte evidência de ofuscação:

- nomes de métodos compostos por caracteres Unicode invisíveis/direcionais;
- referência a assembly com nome aparentemente aleatório (`RWFilyigaCaGBbqDRayrwYiwDbaIA`);
- ausência de strings de usuário recuperáveis diretamente dos corpos IL examinados;
- duplicação de wrappers P/Invoke com nomes gerenciados ofuscados.

O produto/ofuscador exato não foi identificado e não é necessário para a decisão arquitetural.

## APIs Windows importadas

### Descoberta de janelas — **CONFIRMADO no binário**

- `EnumWindows`
- `GetWindowText` / `GetWindowTextLength`
- `GetWindowThreadProcessId`
- `GetClassName`
- `IsWindowVisible`
- `FindWindow` / `FindWindowEx`
- uso de `Process.MainWindowHandle`

Essas importações provam que o GlassBot possui código para enumerar/inspecionar janelas. Elas não provam que o nick seja obtido pelo título.

### Leitura de processo — **CONFIRMADO no binário**

- `OpenProcess`
- `ReadProcessMemory`
- consulta de `ProcessModule` e `BaseAddress`

Essas importações são compatíveis com leitura de estruturas internas, mas não identificam a cadeia usada para o nome.

### Operações invasivas — **CONFIRMADO no binário**

- `WriteProcessMemory`
- `VirtualAllocEx` / `VirtualFreeEx`
- `CreateRemoteThread`
- `LoadLibraryW` / `GetProcAddress`
- `VirtualProtect`

Essas APIs podem implementar escrita/injeção/execução remota. Não é possível concluir apenas pelos imports quando e para que são usadas, mas elas ultrapassam explicitamente os limites atuais do PwMirror.

### Input e hooks — **CONFIRMADO no binário**

- `PostMessage` / `SendMessage`
- `keybd_event` / `mouse_event`
- `SetWindowsHookEx` / `CallNextHookEx` / `UnhookWindowsHookEx`
- `RegisterHotKey` / `GetAsyncKeyState`

O GlassBot aparentemente reúne mais de uma estratégia de automação. Isso é uma pista para pesquisas futuras, não uma recomendação técnica.

## Pesquisa pública relacionada

### Nome por cadeia de ponteiros

- Fonte: <https://www.elitepvpers.com/forum/pw-hacks-bots-cheats-exploits/2168926-help-class-c.html>
- Data aproximada: 2012.
- Técnica relatada: `Base -> estrutura do personagem -> offset do nome -> ponteiro para WideChar` usando `ReadProcessMemory`.
- Arquitetura/build: cliente antigo, aparentemente x86.
- Estado: **NÃO VALIDADO** para o cliente x64 atual.

Essa fonte reforça o modelo conceitual de uma string wide referenciada pela estrutura do personagem, mas não fornece nenhum valor reutilizável.

### Descoberta por assinatura em vez de endereço fixo

- Fonte: <https://www.elitepvpers.com/forum/pw-hacks-bots-cheats-exploits/1124008-pwi-guide-finding-chat-message-offsets-c-code-included.html>
- Data aproximada: 2011.
- Técnica relatada: localizar uma estrutura dinâmica, observar referências e derivar uma assinatura de bytes no executável.
- Escopo original: chat, não nome do personagem.
- Estado: metodologia histórica **NÃO VALIDADA** para o cliente atual.

A contribuição relevante é metodológica: uma assinatura validada por fingerprint é mais resistente que um endereço absoluto. A assinatura antiga da fonte não será reutilizada.

### Cliente x64 / `HostPlayer`

- Fonte: <https://github.com/hrace009/PW172v11x64>
- Código relevante: <https://github.com/hrace009/PW172v11x64/blob/main/source/PWApi/Source/player.cpp>
- Discussão recente: <https://forum.ragezone.com/threads/working-on-pw-1-8-0-1-8-8-source-emulator.1247820/>
- Técnica: raiz de jogo -> `GameRun` -> `HostPlayer`, com endereços por build.
- Estado: conceito `HostPlayer` como **HIPÓTESE** para investigação; endereços **NÃO VALIDADOS**.

O hash do executável e da `PWApi_64.dll` pública já foi comparado com os arquivos atuais e é diferente. A própria discussão recente afirma que endereços e offsets precisam ser atualizados por build.

### Alegações públicas sobre GlassBot

- Fonte comercial: <https://www.dfg.com.br/en/perfect-world/accounts/glassbot-espelho-1-7-4-919810696>
- Alegação: compatibilidade com servidores `1.7.4` e funções de follow/party/teleport.
- Estado: alegação de vendedor **NÃO VALIDADA**.

A metadata do arquivo diz `Bot onmyown 172`, enquanto o anúncio diz `1.7.4`. Não há evidência suficiente para concluir se representam builds, forks ou apenas nomes históricos.

## Conclusão

O GlassBot ajuda a confirmar que ferramentas dessa família combinam:

1. enumeração de processos/janelas;
2. leitura de memória;
3. captura/envio de input;
4. possivelmente operações invasivas.

Ele **não confirma** como o nick é obtido. A presença simultânea de `GetWindowText` e `ReadProcessMemory` mantém as duas hipóteses abertas.

Para o PwMirror, a ordem recomendada permanece:

1. validar o título observado na barra de tarefas com `EnumWindows` no desktop interativo;
2. se o título mapear confiavelmente `PID -> nick`, usar essa fonte não invasiva;
3. se não mapear, continuar a validação read-only da estrutura `HostPlayer`/nome;
4. não executar nem portar rotinas de `WriteProcessMemory`, injeção ou thread remota.

## Itens ainda não confirmados

- qual rotina do GlassBot preenche a lista de personagens;
- se o nick vem do título, memória ou combinação das duas fontes;
- offsets/profiles suportados pelo arquivo fornecido;
- compatibilidade real com o binário MetaPW atual;
- finalidade exata das rotinas de escrita/injeção.
