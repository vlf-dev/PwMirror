# M2 — Character Name Discovery

## Objetivo

Descobrir uma forma reproduzível e somente leitura de mapear cada processo do cliente para o nick do personagem atualmente logado:

```text
PID -> CharacterName
```

Esta pesquisa não autoriza escrita de memória, injeção de DLL, execução de código no processo, inspeção de pacotes ou contorno de anti-cheat.

## Estado

**CONFIRMADO POR TÍTULO NO PROFILE METAPW.**

Existe um `ICharacterReader` não invasivo baseado em título e o profile `MetaPW-WindowTitle-v1`. Nenhum profile de memória/offset foi criado e nenhum offset encontrado na internet foi adotado.

## Cliente alvo observado em 2026-08-22

### Executável

| Campo | Valor | Estado |
|---|---|---|
| Processo | `elementclient_64.exe` | **CONFIRMADO** na máquina atual |
| Caminho | `E:\MetaPW\element\x64\elementclient_64.exe` | **CONFIRMADO** na máquina atual |
| Arquitetura PE | x64 (`0x8664`) | **CONFIRMADO** |
| File/Product version | `1.0.0.3060` | **CONFIRMADO** como metadata do arquivo; não equivale necessariamente à versão comercial do servidor |
| Product name | `完美世界国际版` | **CONFIRMADO** como metadata do arquivo |
| Tamanho | `25,439,232` bytes | **CONFIRMADO** |
| SHA-256 | `860788C4F9915076C8EF12FB6A7BA512C5ACF0A6DBD384F6720CA78FC4D7EAF4` | **CONFIRMADO** |
| Image base observado | `0x140000000` | **CONFIRMADO** nesta execução; não é um offset de personagem |

Este fingerprint identifica o binário observado. Região, servidor e correspondência com uma versão pública do Perfect World continuam **NÃO CONFIRMADOS**.

### `PWApi_64.dll`

O módulo `PWApi_64.dll` estava carregado no processo observado.

| Campo | Valor | Estado |
|---|---|---|
| Caminho | `E:\MetaPW\element\x64\PWApi_64.dll` | **CONFIRMADO** |
| Tamanho em memória observado | `11,505,664` bytes | **CONFIRMADO** nesta execução |
| SHA-256 | `0A4C4A32B815D2D72234A2349B47537D0B679C5197DACBEE846B0FD414F12DD3` | **CONFIRMADO** |
| Assinatura digital | ausente | **CONFIRMADO** para o arquivo observado |

A existência desse módulo não autoriza o PwMirror a chamá-lo, modificá-lo ou injetá-lo. Sua origem e API pública são **NÃO CONFIRMADAS**.

## Fontes não invasivas avaliadas

### Título e HWND principal

No processo observado, `Process.MainWindowTitle` veio vazio e `Process.MainWindowHandle` veio igual a zero no contexto da execução. Isso prova apenas que essa heurística do .NET não forneceu o nick naquela observação; não prova que o cliente nunca crie uma janela enumerável.

Em 2026-08-22, o usuário apresentou evidência visual na barra de tarefas de títulos no formato aparente:

```text
HaveaNiceDay::MetaPW
iLogUdie::MetaPW
```

Isso torna a janela a abordagem prioritária por ser menos invasiva que leitura de memória. Foi implementada enumeração genérica de todas as janelas de nível superior com `EnumWindows`, associação por `GetWindowThreadProcessId` e leitura do título com `GetWindowTextW`. Uma sondagem de shell inicialmente não observou as janelas, mas o PwMirror iniciado como aplicação WPF no desktop interativo enumerou ambas corretamente.

**Estado:** implementação Win32, parser, integração, testes automatizados e validação com dois clientes reais **CONFIRMADOS**.

O parser de `Nick::MetaPW` foi implementado com sufixo configurável e falha segura. A validação atual confirmou a associação dos dois PIDs. Permanecem como hardening:

- título nas telas de login/seleção;
- estabilidade do sufixo após atualizações do servidor;
- comportamento minimizado em diferentes configurações do Windows.

### Validação no desktop — 2026-08-22

O PwMirror Release foi iniciado no desktop com os dois clientes abertos. O log registrou:

| PID | HWND observado | Profile | Resultado |
|---|---|---|---|
| `9400` | `0xF10702` | `MetaPW-WindowTitle-v1` | `CharacterIdentified` |
| `31740` | `0x3F05B8` | `MetaPW-WindowTitle-v1` | `CharacterIdentified` |

O discovery terminou com `ClientCount = 2` e sem `CharacterReadFailed`. Os nomes não são gravados no log; foram exibidos na interface a partir dos títulos correspondentes.

Essa evidência confirma o mapeamento `PID -> HWND -> título -> CharacterName` para as duas instâncias observadas. Os HWNDs são valores transitórios e não fazem parte do profile.

### UI Automation

Uma enumeração inicial não encontrou elementos de UI Automation associados ao processo observado.

**Conclusão:** insuficiente para `PID -> CharacterName`.

### Logs locais

Foram identificados arquivos de log atualizados durante a execução, incluindo `EC_64.log`, `s2ccmd.log` e `Tasks.log`. Uma inspeção estrutural encontrou termos genéricos como `player` e `role`, mas ainda não existe confirmação de que um deles contenha o nick atual nem de que permita associá-lo sem ambiguidade a cada PID.

Arquivos que podem conter credenciais, como `userdata/accounts.txt`, estão explicitamente fora desta pesquisa e não devem ser lidos.

**Conclusão:** fonte candidata, mas **NÃO VALIDADA**.

### Linha de comando do cliente

Alguns launchers públicos mostram clientes Perfect World recebendo parâmetros de autenticação pela linha de comando. Por esse motivo, o PwMirror não deve inspecionar nem registrar a linha de comando dos processos do jogo: isso poderia expor dados sensíveis e não é necessário para a feature.

**Conclusão:** abordagem rejeitada.

## Pesquisa em código público

### `aplavin/perfect-world-related`

- Fonte: <https://github.com/aplavin/perfect-world-related/blob/master/PWChat/PW.cs>
- Projeto/técnica: código C# histórico usando `OpenProcess` e `ReadProcessMemory`.
- Versão indicada no código: `v551`.
- Arquitetura aparente: 32 bits; endereços e ponteiros são tratados como `uint`.
- Informação relevante: o projeto percorre uma cadeia de ponteiros e lê o nome como Unicode.
- Limitação: os endereços são fixos e específicos daquele build antigo.
- Estado: **NÃO VALIDADO** e incompatível como profile direto do cliente x64 atual.

O offset histórico de nome encontrado nessa fonte não deve ser copiado para o código atual.

### `Dimikey/pwbot`

- Fonte: <https://github.com/Dimikey/pwbot>
- Versão informada: Perfect World `1.3.6`.
- Informação relevante: o próprio README alerta que a técnica antiga não funciona em clientes modernos.
- Estado: **NÃO VALIDADO** para o cliente atual; útil apenas como evidência histórica de leitura de memória.

### `Adrinalin4ik/Perfect-World-Bot`

- Fonte: <https://github.com/Adrinalin4ik/Perfect-World-Bot>
- Técnica: bot baseado em memória/offsets.
- Informação relevante: o projeto registra que offsets precisam ser atualizados.
- Estado: **NÃO VALIDADO** para o cliente atual.

### `hrace009/PW172v11x64`

- Fonte: <https://github.com/hrace009/PW172v11x64>
- Tópico relacionado: <https://forum.ragezone.com/threads/pwserver-1-7-4v352-ova-source.1244142/>
- Técnica: fonte pública de uma família de cliente x64 e de `PWApi_64.dll`.
- Informação relevante: mostra uma estrutura interna orientada a `GameRun`/`HostPlayer` e endereços específicos de build.
- Comparação local: o executável e a DLL públicos possuem tamanhos e SHA-256 diferentes dos arquivos atuais.
- Estado: família tecnicamente relacionada como **HIPÓTESE**, porém binário/profile **NÃO VALIDADO**.

Hashes comparados:

| Arquivo público | SHA-256 |
|---|---|
| `elementclient_64.exe` | `04E9D262B87D86DF787D612C5775F8CA0284B3ABCDE92952F491002E65C8D9C8` |
| `PWApi_64.dll` | `F72DD35D4A1FC462B2AB99B3CAE16E88C553B16B3BC7FF99844DCAB499BFC0BE` |

Como os hashes diferem, endereços desse repositório não são válidos por associação.

### Discussão sobre builds mais novos

- Fonte: <https://forum.ragezone.com/threads/working-on-pw-1-8-0-1-8-8-source-emulator.1247820/>
- Informação relevante: participantes descrevem a necessidade de atualizar endereços a cada build e o uso de uma DLL que altera/intercepta o cliente.
- Estado: relato comunitário **NÃO VALIDADO** para o cliente atual.
- Decisão: técnicas de hook/injeção permanecem fora do escopo autorizado.

## Abordagem de validação recomendada

A próxima experiência deve usar somente `VirtualQueryEx` e `ReadProcessMemory` para procurar, em regiões legíveis, ocorrências UTF-16 e UTF-8 de um nick conhecido. O resultado de uma busca isolada não será considerado um offset.

Referências oficiais das APIs Windows:

- Microsoft Learn — `VirtualQueryEx`: <https://learn.microsoft.com/en-us/windows/win32/api/memoryapi/nf-memoryapi-virtualqueryex>
- Microsoft Learn — `ReadProcessMemory`: <https://learn.microsoft.com/pt-br/windows/win32/api/memoryapi/nf-memoryapi-readprocessmemory>

A documentação confirma que `VirtualQueryEx` descreve regiões do espaço virtual de outro processo e que `ReadProcessMemory` exige `PROCESS_VM_READ`. O diagnóstico usa adicionalmente `PROCESS_QUERY_INFORMATION`, não solicita permissões de escrita/operação de memória e sempre fecha o handle.

Para promover um candidato a profile, será necessário:

1. obter o nick conhecido e o PID correspondente;
2. encontrar as ocorrências sem escrever no processo;
3. repetir com pelo menos dois personagens/PIDs distintos;
4. observar login, troca de personagem e logout;
5. localizar uma cadeia de referências ou assinatura estável relativa a um módulo;
6. reiniciar o cliente e confirmar que a resolução continua funcionando;
7. validar falhas seguras para login/seleção/cliente encerrado;
8. registrar versão, hashes, encoding, limites de tamanho e evidências.

Mesmo depois disso, um profile deverá ficar restrito ao fingerprint validado. Um hash diferente deverá resultar em profile incompatível, nunca em tentativa silenciosa de usar offsets antigos.

## Experimentos no cliente alvo

### Amostra 1 — PID 9400

- Data: 2026-08-22.
- Processo: `elementclient_64.exe`, PID `9400`.
- Nick conhecido informado pelo usuário: `iLogUdie`.
- Técnica: busca exata e case-sensitive em regiões comprometidas/legíveis usando `VirtualQueryEx` + `ReadProcessMemory`.
- Escrita no processo: nenhuma.

Resultado UTF-8:

| Campo | Valor |
|---|---|
| Bytes lidos | `3,430,445,056` |
| Falhas de leitura | `0` |
| Ocorrências | `1` |
| Endereço observado | `0xBA231E08` |
| Região | base `0xBA231000`, tamanho `425,984` bytes |
| Alocação | base `0xB94D0000`; candidato a `+0xD61E08` dentro dessa alocação |
| Proteção/tipo | `PAGE_READWRITE` (`0x4`), `MEM_PRIVATE` (`0x20000`) |
| Módulo | nenhum |

Resultado UTF-16LE:

| Campo | Valor |
|---|---|
| Bytes lidos antes do limite | `1,908,899,840` |
| Falhas de leitura | `0` |
| Ocorrências | `100` (limite atingido) |

Interpretação:

- A ocorrência UTF-8 única é uma candidata útil para comparação, mas está em memória privada e não pertence diretamente a um módulo.
- `0xBA231E08` e `+0xD61E08` **NÃO SÃO OFFSETS VALIDADOS**. Alocações de heap podem mudar a cada execução.
- As muitas ocorrências UTF-16LE provavelmente incluem cópias temporárias/cache/UI, mas sua finalidade permanece **NÃO CONFIRMADA**.
- Ainda não é possível afirmar que a ocorrência UTF-8 pertence à estrutura do personagem local.

Próxima validação: repetir UTF-8 com outro personagem/PID e depois reiniciar/trocar o personagem do PID 9400. Procurar relações estruturais estáveis somente após comparar as amostras.

### Amostra 2 — PID 31740

- Data: 2026-08-22.
- Processo: `elementclient_64.exe`, PID `31740`.
- Nick conhecido informado pelo usuário: `HaveaNiceDay`.
- Técnica e permissões: iguais à amostra 1.

Resultado UTF-8:

| Campo | Valor |
|---|---|
| Bytes lidos | `2,573,832,192` |
| Falhas de leitura | `0` |
| Ocorrências | `0` |

Resultado UTF-16LE:

| Campo | Valor |
|---|---|
| Bytes lidos | `2,566,574,080` |
| Falhas de leitura | `0` |
| Ocorrências | `53` |

Interpretação comparativa:

- A hipótese de uma representação UTF-8 única e geral foi **REFUTADA**: a amostra 2 não contém o nick nesse encoding.
- UTF-16LE está presente nas duas instâncias e passa a ser o encoding candidato principal, mas ainda possui muitas cópias indistinguíveis.
- Candidatos inspecionados existem em regiões `MEM_MAPPED` somente leitura e `MEM_PRIVATE` de leitura/escrita; nenhum dos endereços inspecionados pertence diretamente a um módulo.
- Uma busca exata nos logs e arquivos de `userdata` permitidos, excluindo explicitamente `accounts.txt` e imagens, não encontrou nenhum dos dois nicks em UTF-8 ou UTF-16LE.
- O scanner atual é propositalmente uma ferramenta de descoberta cara. Um `ICharacterReader` de produção não deverá varrer gigabytes: deverá resolver uma cadeia/assinatura validada e ler apenas o valor necessário.

Próxima validação: distinguir quais cópias UTF-16LE acompanham o ciclo de vida do personagem local (logout/login/troca) e procurar referências a essas cópias a partir da estrutura `HostPlayer`. A estrutura pública x64 sugere esse conceito, mas seus endereços não são aplicáveis ao binário atual sem validação.

## Riscos e limitações

- O mesmo texto pode aparecer várias vezes na memória e produzir falsos positivos.
- Endereços absolutos mudam por ASLR e entre builds.
- O nick pode estar em estruturas temporárias, cache, chat ou UI, e não na estrutura do personagem local.
- Leitura entre processos pode falhar por permissões ou diferença de integridade.
- Software de proteção pode bloquear ou reagir a handles de processo mesmo quando o acesso é somente leitura; isso deve ser validado pelo usuário no ambiente autorizado.
- Um teste bem-sucedido em um build não valida outros clientes, regiões ou atualizações.

## Conclusão atual

**CONFIRMADO:** `EnumWindows` encontra as janelas no desktop interativo; os títulos reconhecidos produzem os nicks corretos para dois PIDs; o cliente é x64 e possui fingerprint conhecido.

**NÃO VALIDADO:** logs como fonte de nick; estruturas internas; cadeias de ponteiros; qualquer offset histórico; correspondência do cliente com uma versão pública.

**RECOMENDAÇÃO:** usar `WindowTitleCharacterReader` como fonte principal para MetaPW e manter leitura de memória fora do fluxo normal. Títulos que não correspondam a um profile devem continuar retornando nome indisponível.
