# Client Discovery

## Objetivo

Enumerar instâncias candidatas e obter PID, HWND, título e arquitetura sem inspecionar memória do jogo.

## Fontes

| Estado | Fonte | Data consultada | Escopo |
|---|---|---:|---|
| CONFIRMADO (API) | [Process.MainWindowHandle — Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/api/system.diagnostics.process.mainwindowhandle?view=net-10.0) | 2026-08-22 | .NET 10; HWND da janela principal local |
| CONFIRMADO (API) | [Process and Thread Functions — Microsoft Learn](https://learn.microsoft.com/en-us/windows/win32/procthread/process-and-thread-functions) | 2026-08-22 | Win32; `IsWow64Process2` |
| CONFIRMADO (API) | [IsWow64Process2 — Microsoft Learn](https://learn.microsoft.com/pt-br/windows/win32/api/wow64apiset/nf-wow64apiset-iswow64process2) | 2026-08-22 | arquitetura do processo/native machine |

## Técnica implementada

- `Process.GetProcessesByName` para cada nome explícito em `settings.json`;
- `Process.Refresh` antes de consultar a janela;
- `MainWindowHandle` e `MainWindowTitle`;
- `OpenProcess` somente com `PROCESS_QUERY_LIMITED_INFORMATION`;
- `IsWow64Process2` para arquitetura;
- deduplicação por PID e fechamento garantido do handle.

## Validação

- **CONFIRMADO**: o teste automatizado encontra o próprio processo de teste e retorna seu PID sem falhar.
- **CONFIRMADO**: zero resultados é tratado como lista vazia.
- **CONFIRMADO NESTA MÁQUINA**: duas instâncias `elementclient_64` foram observadas, com PIDs `1136` e `30452`, em 2026-08-22.
- **NÃO VALIDADO**: `elementclient` veio da especificação e permanece como alias configurável para outras instalações.
- **NÃO VALIDADO**: os HWNDs das instâncias reais ainda precisam ser conferidos executando o PwMirror no desktop interativo.

## Limitações e riscos

- HWND pode ser zero quando o processo não tem janela principal, está oculto ou ainda inicializa.
- título pode estar vazio.
- permissões/anti-cheat podem impedir a consulta de arquitetura; o cliente ainda aparece com informação parcial.
- o nome do executável e a arquitetura do cliente alvo precisam ser validados localmente.

## Conclusão

A abordagem menos invasiva atende ao M1. Não há justificativa para leitura de memória neste milestone.
