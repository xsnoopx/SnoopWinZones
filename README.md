# Snoop WinZones

Zonas de encaixe para Windows no estilo do **Snoop App's** — arraste uma janela (com **Shift**, ou só arrastando se ligar o *encaixe automático*) ou aperte **Ctrl+Alt+1-9** e ela encaixa na zona.

![Snoop WinZones](assets/logo-256.png)

## Recursos

- Layouts: **Priority Grid** (padrão), Grade, Colunas, Linhas, Foco, Principal esquerda/direita e **Custom** (zonas desenhadas com o mouse).
- **Encaixe só arrastando**: opção na configuração para dispensar o Shift — arraste e solte a janela sobre a zona.
- **Editor de zonas customizadas**: desenhe zonas arrastando, mova e redimensione com precisão (setas = 10 px, Shift = 1 px), duplique com **Ctrl+D** ou pelo botão *Nova zona*, ímã nas bordas (segure **Alt** para soltar), **Ctrl+Z** desfaz, **ENTER** salva e **ESC** sai. O desenho é salvo por monitor e continua lá ao reabrir.
- De 1 a 16 zonas, espaço entre zonas e borda configuráveis por monitor.
- **Memoriza onde a janela foi arrastada**: ao reabrir, o programa volta no mesmo lugar até você arrastar para outro. Vale também para o canto e o tamanho da janela de configuração.
- **Janelas fixadas** (Ctrl+Alt+P) voltam à zona depois de maximizar, minimizar ou reiniciar o app.
- Bandeja do sistema, atalhos globais e **atualização automática**.
- Executa sempre **como administrador** (necessário para o hook do mouse e para mover janelas elevadas).
- **Desempenho**: o gancho do mouse não desenha mais nada no caminho da entrada — o overlay é montado fora do gancho, com superfície reaproveitada (sem alocar/copiar 25 MB por quadro) e a memória de posição não mexe na janela que você está arrastando ou redimensionando.
- **Idioma da interface**: Português (Brasil), English, Español, Français, Deutsch, Italiano, Русский, 日本語, 简体中文 e Türkçe. Troque no seletor do cabeçalho da configuração ou em **Idioma** no menu da bandeja; na primeira execução o app usa o idioma do Windows.

## Atalhos

| Atalho | Ação |
| --- | --- |
| Ctrl+Alt+Z | mostra as zonas |
| Ctrl+Alt+1-9 | encaixa a janela ativa na zona n |
| Shift + arrastar | encaixa na zona sob o mouse ao soltar (ou sem Shift, com o encaixe automático ligado) |
| Ctrl+D / Ctrl+Z / Ctrl+N | no editor de zonas: duplica, desfaz, nova zona |
| Ctrl+Alt+P | fixa/desafixa a janela ativa |
| Ctrl+Alt+R | reaplica as janelas fixadas |
| Ctrl+Alt+C | abre a configuração (inclui o seletor de idioma) |

## Requisitos

Windows 10/11 (x64), .NET Framework 4.x (já vem no Windows). Sem instalação: um único `.exe`.

## Compilar

```powershell
.\build.ps1
```

Gera `dist\SnoopWinZones.exe` com ícone, logo e manifest de administrador embutidos.

## Atualização automática

O app consulta `https://snoop-apps.pages.dev/updates.json` na inicialização (e em *Verificar atualizações*), baixa a versão nova, confere o **SHA-256** e se substitui automaticamente.

## Créditos

Os algoritmos de layout (Priority Grid, Focus, Canvas, normalização) são um porte de [FancyZones](https://github.com/microsoft/PowerToys/tree/main/src/modules/fancyzones) do projeto **PowerToys** (Microsoft), licença MIT — veja [LICENSE-FANCYZONES.txt](LICENSE-FANCYZONES.txt).

© Snoop App's — https://snoop-apps.pages.dev
