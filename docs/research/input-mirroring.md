# Input Mirroring

## Objetivo

Determinar uma técnica segura para capturar teclas originadas no Primary e enviá-las aos Secondaries selecionados, inclusive quando os destinos estiverem em background.

## Contexto observado

- data da pesquisa: 2026-08-22;
- servidor/profile: MetaPW / `MetaPW-WindowTitle-v1`;
- executável observado: `elementclient_64.exe`;
- arquitetura observada: x64;
- PIDs disponíveis durante os experimentos: `9400` e `31740`;
- versão interna do cliente: não identificada;
- resultado funcional do envio isolado: **CONFIRMADO** no PID `9400`.

## Fontes

### Microsoft — PostMessageW

- URL: <https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-postmessagew>
- técnica: postagem assíncrona de mensagens para uma fila associada a HWND;
- status: **CONFIRMADO para o comportamento da API Windows**;
- conclusão relevante: retorno com sucesso confirma que a mensagem foi colocada na fila, não que a aplicação de destino a processou;
- limitação: UIPI permite postar somente para processos de integridade igual ou inferior; bloqueio retorna erro 5.

### Microsoft — WM_KEYDOWN e modelo de teclado

- URLs:
  - <https://learn.microsoft.com/en-us/windows/win32/inputdev/wm-keydown>
  - <https://learn.microsoft.com/en-us/windows/win32/inputdev/about-keyboard-input>
- técnica: `WM_KEYDOWN`/`WM_KEYUP` com virtual key, scan code e flags no `lParam`;
- status: **CONFIRMADO para Win32**;
- implementação no probe: repeat count 1, scan code obtido com `MapVirtualKeyW`, bits 30/31 definidos em `WM_KEYUP`.

### Microsoft — SendInput

- URL: <https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-sendinput>
- técnica: injeção serial no fluxo global de teclado;
- status: **CONFIRMADO para o comportamento da API Windows**;
- limitações: sujeito a UIPI, afetado pelo estado atual do teclado e direcionado pelo foco/foreground, não por um HWND arbitrário;
- conclusão: não é candidato principal para vários clientes em background. Usá-lo exigiria trocar o foreground, com risco de enviar input ao aplicativo errado.

### Microsoft — foreground e PID

- URLs:
  - <https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getforegroundwindow>
  - <https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getwindowthreadprocessid>
- técnica: obter o HWND em uso pelo usuário e associá-lo ao PID;
- status: **CONFIRMADO**;
- uso planejado: aceitar captura somente quando o PID do foreground for o `MirrorSession.Primary.ProcessId`.

### Microsoft — Raw Input e low-level hooks

- URLs:
  - <https://learn.microsoft.com/en-us/windows/win32/inputdev/about-raw-input>
  - <https://learn.microsoft.com/en-us/windows/win32/winmsg/lowlevelkeyboardproc>
  - <https://learn.microsoft.com/en-us/windows/win32/api/winuser/ns-winuser-kbdllhookstruct>
- status: **CONFIRMADO para Windows e implementado no PwMirror; fluxo completo ainda aguarda validação manual**;
- conclusão: a documentação recomenda Raw Input na maioria dos casos em vez de `WH_KEYBOARD_LL`; callbacks de hook possuem timeout e podem ser removidos silenciosamente se bloquearem;
- benefício esperado do Raw Input: captura assíncrona de teclado sem transformar o callback global em local de processamento;
- alternativa: se um hook se tornar necessário, processar fora do callback e ignorar `LLKHF_INJECTED` para prevenir loops.

### KiraKeyPresser — referência pública específica de Perfect World

- projeto: `elvishp2006/KiraKeyPresser`;
- URLs:
  - <https://github.com/elvishp2006/KiraKeyPresser>
  - <https://raw.githubusercontent.com/elvishp2006/KiraKeyPresser/master/MainWindow.cs>
- data aproximada: releases até fevereiro de 2022;
- região/versão do PW: não informada;
- arquitetura: não informada;
- técnica: enumera `elementclient`, troca o foreground com `SetForegroundWindow` e usa `SendKeys.SendWait`;
- status: **NÃO VALIDADO no MetaPW atual**;
- limitações: rouba foco, executa macros sequencialmente, usa delays fixos e não demonstra envio real para background;
- conclusão: confirma que ferramentas antigas recorreram à alternância de foreground, mas não é uma base adequada para a arquitetura do PwMirror.

## Matriz de decisão atual

| Técnica | Destino por HWND em background | Fidelidade de input físico | Risco principal | Estado |
|---|---:|---:|---|---|
| `PostMessage` | Sim | Depende de o cliente consumir mensagens Win32 | Compatibilidade pode mudar entre builds | **Confirmado no MetaPW observado** |
| `SendMessage` | Sim, chamada síncrona | Mesma dependência da window procedure | Bloquear o PwMirror em cliente travado | Não recomendado para o primeiro teste |
| `SendInput` | Não | Alta | foco errado/UIPI/replicação global | Reserva, não adotado |
| troca de foreground + `SendInput`/`SendKeys` | Sequencial | Alta | roubo de foco e input acidental | Evitar como arquitetura principal |

## Decisão de escopo: mouse

Cliques nos slots não serão capturados nem replicados. O M5 cobre exclusivamente `Space`, `F1`–`F8` e `1`–`9` acionados pelo teclado físico.

## Probe implementado

O comando abaixo resolve o HWND real por enumeração Win32 e posta exatamente um par `WM_KEYDOWN`/`WM_KEYUP`:

```powershell
.\.dotnet\dotnet.exe run --project PwMirror.Diagnostics\PwMirror.Diagnostics.csproj -- input <PID> <Space|F1-F8|1-9>
```

Restrições:

- somente as teclas previstas pelo produto são aceitas;
- HWND zero é rejeitado;
- o probe não captura teclado e não executa continuamente;
- ele não está conectado ao `MirrorEngine` nem à UI;
- uma execução com retorno zero ainda exige confirmação visual no cliente alvo.

### Resultado observado

- data: 2026-08-22;
- processo alvo: PID `9400`;
- HWND: `0xF10702`;
- título: `iLogUdie::MetaPW`;
- tecla: `F1`;
- condição: cliente em background;
- resultado: a ação associada a `F1` foi executada no cliente;
- status: **CONFIRMADO para o build/profile observado**.

O usuário percebeu aproximadamente 2–3 segundos entre iniciar `dotnet run` e observar a ação. O probe espera apenas 60 ms entre `KeyDown` e `KeyUp`; a maior parte desse tempo é atribuída à inicialização/compilação do processo CLI, não ao transporte que fica residente no aplicativo.

## Regras obrigatórias antes da integração

```text
MirrorSession.Enabled
AND foreground PID == Primary.ProcessId
AND tecla pertence ao allowlist e está habilitada
AND existe ao menos um Secondary
AND destino possui HWND válido
```

Implementado no fluxo contínuo:

- captura física com Raw Input;
- desarme emergencial por `Ctrl+Shift+F12`;
- ausência de loop com o sender atual, pois `PostMessage` não reinsere o evento no Raw Input do PwMirror;
- pareamento correto de KeyDown/KeyUp;
- logging de captura, envio e falha sem volume excessivo;
- supressão de auto-repeat enquanto a tecla permanece pressionada.

### Validação do fluxo completo pela interface

Executada pelo usuário em 2026-08-22 no profile MetaPW:

| Cenário | Resultado |
|---|---|
| `F1`, `F2` e `F3` habilitadas | **CONFIRMADO**: todas replicaram |
| somente `F2` habilitada | **CONFIRMADO**: `F1` e `F3` não replicaram |
| disjuntor desativado | **CONFIRMADO**: nenhuma tecla replicou |
| foreground fora do Primary | **CONFIRMADO**: nenhuma tecla replicou |
| três Secondaries selecionados | **CONFIRMADO**: todos receberam |
| `Ctrl+Shift+F12` | **CONFIRMADO**: desativou o mirror |
| tecla mantida pressionada | **CONFIRMADO**: somente a primeira ativação foi enviada |

Estado: **M5 VALIDADO** para o executável/profile observado.

Pendências que não bloqueiam o M5 original:

- experimento para chat/campo de texto, ainda **NÃO RESOLVIDO**;
- remapeamento configurável de gatilho, por exemplo `X -> F1`, planejado como evolução separada.

## Conclusão

`PostMessage` foi promovido de candidato a transporte adotado para o profile MetaPW observado após a validação real no PID `9400`. Essa confirmação não autoriza reutilização silenciosa em outro build/profile.

O mirror contínuo também foi validado pela interface com até três Secondaries. O M5 original está concluído para o profile observado; builds/profiles diferentes continuam exigindo validação própria.
