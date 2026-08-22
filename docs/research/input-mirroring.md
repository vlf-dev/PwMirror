# Input Mirroring

## Objetivo

Determinar uma técnica segura para capturar teclas originadas no Primary e enviá-las aos Secondaries.

## Estado

**NÃO PESQUISADO / NÃO VALIDADO.** M5 não foi iniciado.

## Hipóteses a testar

`PostMessage`, `SendMessage` e `SendInput` são somente candidatos de experimento, não soluções escolhidas.

## Matriz futura

- foreground pertence ao Primary;
- KeyDown/KeyUp;
- cliente em background;
- múltiplas instâncias;
- prevenção de loop;
- atalho de emergência;
- comportamento com chat/campo de texto;
- compatibilidade por versão/arquitetura.

## Conclusão

Nenhum hook ou sender foi implementado.
