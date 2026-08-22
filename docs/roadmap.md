# Roadmap

## M0 — Fundação — concluído

- solution e projetos;
- WPF/MVVM;
- configuração JSON;
- logging JSONL;
- shell e diagnóstico;
- modelo `PwClient`, esqueleto `MirrorSession` e profile sem offsets;
- testes automatizados.

## M1 — Client Discovery — concluído em código

- filtro configurável de nomes de processo;
- PID, HWND, título e arquitetura;
- atualização manual e estado vazio;
- detecção de inclusão/remoção em logs.

Validado posteriormente com duas instâncias reais de `elementclient_64`. O código continua sem deduzir executáveis não configurados.

## M2 — Character Discovery — concluído em 2026-08-22

Concluído nesta fase:

- fingerprint do executável x64 e do módulo `PWApi_64.dll` observados;
- avaliação inicial de título de janela, UI Automation e logs;
- comparação com fontes públicas, sem adoção de offsets antigos;
- scanner diagnóstico somente leitura para UTF-8/UTF-16LE;
- testes do algoritmo e leitura contra o próprio processo de teste;
- enumeração Win32 de todas as janelas de nível superior por PID;
- `ICharacterReader` e implementação segura por título configurável;
- profile `MetaPW-WindowTitle-v1` para títulos terminados em `::MetaPW`;
- integração do nick/profile no discovery, diagnóstico, UI e logging;
- validação no desktop com dois clientes reais: PIDs `9400` e `31740` identificados pelo profile `MetaPW-WindowTitle-v1`.

Hardening futuro, sem bloquear o resultado atual:

1. registrar comportamento nas telas de login/seleção, troca de personagem e logout;
2. confirmar o sufixo após futuras atualizações do servidor;
3. manter a investigação por memória somente como ferramenta de diagnóstico/fallback, sem integrá-la ao fluxo normal.

## M3 — Primary / Secondaries — concluído em 2026-08-22

- seleção de um Primary entre os personagens identificados;
- exclusão automática do Primary da lista de Secondaries;
- checkboxes para zero ou vários Secondaries;
- invariantes centralizadas em `MirrorSession`, independentes da interface;
- reconciliação por PID quando a descoberta é atualizada;
- eventos de logging para alterações de Primary e Secondaries;
- testes de domínio e ViewModel.

A seleção é mantida enquanto a aplicação está aberta. Persistência entre reinicializações não faz parte deste milestone.

## M4 — Mirror Engine — concluído em 2026-08-22

- `MirrorEngine` separado da interface e das futuras APIs de input;
- `MirrorSession.Enabled` como estado central do disjuntor;
- ativação permitida somente com Primary e pelo menos um Secondary;
- botão `ATIVAR/DESATIVAR` e estado correspondente na interface;
- desarme automático se a seleção de participantes mudar ou desaparecer;
- preservação do estado em refresh quando os mesmos PIDs continuam disponíveis;
- logging e testes das transições.

O M4 não captura nem envia teclas. `ATIVO` significa que a sessão lógica está armada para receber features futuras.

## M5–M9 — não iniciados

- M5: Keyboard Mirror, após experimento de input;
- M6: CharacterId, se necessário;
- M7: Follow, após pesquisa e conclusão apresentada;
- M8: Party, após pesquisa e conclusão apresentada;
- M9: Teleport, como feature independente após pesquisa.

Nenhum milestone futuro deve começar automaticamente.
