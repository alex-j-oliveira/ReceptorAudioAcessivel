Receptor de Áudio Bluetooth - Acessível
Versão 0.1.37
Criado por Alex Oliveira
Leia-me - Como instalar e usar

O que é este programa?
Este programa transforma o seu computador Windows em uma caixa de som Bluetooth.
Você pareia o celular com o computador, conecta no programa, toca uma música no celular e o som sai nas caixas do computador.
Ele foi feito para ser usado com leitor de tela: NVDA, JAWS e Narrador do Windows.
Não precisa de internet para usar, só para baixar.

Aviso importante: o áudio pode ficar mudo ao conectar
Às vezes o programa diz que conectou, por exemplo "iPhone conectado", mas o som não sai nas caixas do computador. Isso acontece porque o Windows deixa presa a sessão de áudio antiga, e a conexão nova agarra essa sessão velha. É um problema conhecido do Windows, não é o celular.
O que fazer: agora o programa tenta sozinho até duas vezes quando percebe que está mudo, e o som geralmente volta sem você apertar nada. Se mesmo assim não voltar, pressione Alt mais E para Reconectar. Se ainda não voltar, desligue o Bluetooth e ligue de novo em Configurações, Bluetooth e dispositivos, no Windows, e conecte de novo. Estamos trabalhando para resolver isso, e quando sair a correção o programa vai avisar sozinho, pela atualização automática.

O que mudou na versão 0.1.37
Novidade: depois de conectar, o programa agora mede o som duas vezes antes de decidir. A primeira medida pode ser enganada pela voz do leitor de tela, que também sai na saída de som: na sessão das 23:09 a primeira medida leu 0,40 com o áudio mudo, e a tentativa automática nem rodou, porque o programa achou que o som estava fluindo. Agora, quando a primeira medida mostra som, o programa espera uns 4 segundos e mede de novo para confirmar. Se a confirmação mostrar mudo, ele trata como mudo e tenta de novo sozinho, até duas vezes, como antes. Se as duas medidas mostrarem som, o áudio está fluindo e nada é feito. Quando a primeira medida já mostra mudo, ele tenta de novo na hora, sem esperar a confirmação. Nada mais mudou no funcionamento do programa.

O que mudou na versão 0.1.36
Novidade: o programa agora não deixa abrir uma segunda cópia. Antes, dava para abrir o programa duas vezes sem perceber, e a segunda cópia segurava os arquivos do programa; quando o atualizador tentava trocar os arquivos, não conseguia trocar os 4 principais e a atualização falhava, e cada tentativa abria mais uma cópia. Agora, se o programa já estiver aberto e você abrir de novo, ele avisa que já está aberto e fecha sem abrir outra janela. O ajudante da atualização também ficou mais cuidadoso: antes de trocar os arquivos ele confere se há outra cópia aberta e, se houver, cancela sem abrir o programa de novo; e só abre o programa de novo quando a troca termina sem erro. Se algum arquivo estiver travado na hora, ele tenta de novo algumas vezes antes de desistir. Também: os arquivos do próprio ajudante agora são atualizados junto, na próxima abertura do programa — antes eles ficavam sempre na versão antiga. Nada mais mudou no funcionamento do programa.

O que mudou na versão 0.1.35
Removido: o item "Colabore conosco" saiu do menu. Não há mais a janela de colaboração com a chave Pix. Nada mais mudou no funcionamento do programa.

O que mudou na versão 0.1.34
Novidade: segunda tentativa da reconexão automática ao abrir. Depois de abrir, se a reconexão automática estiver ligada e houver um último aparelho guardado, mas o programa continuar desconectado, ele tenta conectar uma vez só, uns 10 segundos depois da primeira tentativa. Isso cobre o caso de abrir logo depois de uma atualização e o programa ficar mudo sem nem tentar reconectar: a primeira lista pode vir sem o aparelho, ou a conexão pode não abrir na hora, e antes não havia segunda chance. A segunda tentativa só roda uma vez por abertura, nunca em laço, e não roda se você desconectar (Alt+D), fechar o programa, já estiver conectado, ou se uma conexão estiver em andamento. Se o aparelho não estiver na lista, o programa atualiza a lista uma vez antes de tentar. Mudança também na tentativa automática de áudio: quando o som fica mudo depois de conectar, o programa agora tenta de novo sozinho até duas vezes, em vez de uma só, mantendo a medida curta. O guia de uso (F2) e o aviso sobre o mudo foram atualizados para "até duas vezes".

O que mudou na versão 0.1.33
Guia de uso (F2): agora o guia diz que, se a caixa "Reconectar automaticamente ao abrir" estiver marcada, é só aguardar que o programa conecta sozinho ao último aparelho usado, sem apertar nada. Só o texto do guia mudou, nada no funcionamento do programa. O código-fonte do programa agora é público neste repositório, sob a licença GPL-3.0 (arquivo LICENSE).

O que mudou na versão 0.1.32
Corrigido: as janelas da lista de atalhos (F1) e do guia de uso (F2) voltaram a ser uma lista, como na 0.1.30. A versão 0.1.31 tinha trocado a lista por um campo de edição só de leitura, mas o foco não chegava no campo e as setas só repetiam o título da janela, sem andar pelas linhas. A lista funciona: as setas andam de linha em linha, e o leitor de tela anuncia a linha e a posição dela ("item de lista X de 11"), que é o comportamento normal dele numa lista.

O que mudou na versão 0.1.31
Mudança nas janelas da lista de atalhos (F1) e do guia de uso (F2): o texto agora está num campo de edição só de leitura, igual ao campo de leitura do Open Bible, em vez de numa lista. Com isso o leitor de tela lê só a linha quando você aperta as setas, sem anunciar a posição ("item de lista X de 11"). Nada é editado nesse campo, ele é só para ler. As setas andam de linha em linha, o botão OK continua lá (Enter fecha, Esc também fecha), e as linhas compridas agora quebram dentro da janela, sem barra de rolagem para o lado.

O que mudou na versão 0.1.30
Corrigido: as janelas da lista de atalhos (F1) e do guia de uso (F2) voltaram a ser como na 0.1.27. A tentativa de tirar o anúncio da posição nas duas versões anteriores (0.1.28 e 0.1.29) quebrou essas janelas nas duas vezes, então a tentativa foi abandonada e a posição volta a ser anunciada, como antes.

O que mudou na versão 0.1.29
Corrigido: a tentativa da versão 0.1.28 de tirar o anúncio da posição nas janelas da lista de atalhos (F1) e do guia de uso (F2) fazia o programa fechar ao abrir essas janelas, quando o leitor de tela perguntava sobre a lista. Agora o programa só tenta tirar a posição quando dá para fazer isso com segurança; se não der, ele volta a anunciar a posição como na 0.1.27, mas o F1 e o F2 abrem e funcionam normalmente.

O que mudou na versão 0.1.28
Tentativa: nas janelas da lista de atalhos (F1) e do guia de uso (F2), o leitor de tela anunciava a posição de cada linha na lista, por exemplo "item de lista 2 de 12". Agora a lista não informa mais a posição, então o leitor de tela deve anunciar só o texto de cada linha. Se ele continuar falando o número, é o leitor de tela que conta sozinho, e não dá para tirar.

O que mudou na versão 0.1.27
A tentativa automática ficou mais rápida. Depois de conectar, o programa mede o nível de som da saída padrão 3 vezes, em vez de 5, e para de medir assim que o som aparecer, sem esperar as medidas restantes. E agora ele tenta de novo sozinho só uma vez quando percebe que está mudo, em vez de duas. No total, o ciclo de tentativas ficou bem mais curto. Se essa única tentativa não resolver, ele deixa a conexão como está e avisa no status para tentar de novo com Alt mais E.

O que mudou na versão 0.1.26
Novidade: tentativa automática quando o áudio fica mudo. Depois de conectar, o programa mede o nível de som da saída padrão, e se estiver em zero com o celular tocando, ele desconecta e conecta de novo sozinho, até duas vezes, e para assim que o som voltar. Se não der para ler o medidor, ou se as duas tentativas não resolverem, ele deixa a conexão como está e avisa no status para tentar de novo com Alt mais E. Isso só funciona quando o celular já está tocando ao conectar: se não tiver nada tocando, o nível fica em zero mesmo com tudo certo.

O que mudou na versão 0.1.25
Ajuste no diagnóstico: a medida do nível de som da versão 0.1.24 lia 0,54, 0,55 e 0,55 nas três tentativas, valores quase iguais que podiam ser só a voz do leitor de tela anunciando "iPhone conectado" logo depois de conectar, e não a música do celular. Isso acontece porque o medidor lê todo o som da saída padrão, inclusive o anúncio do leitor de tela. Agora o programa espera 3 segundos depois de conectar, para o anúncio terminar, e só então mede o nível de som 5 vezes e registra o maior valor. Assim a medida passa a refletir só a música do celular: se o celular está tocando e o nível fica em zero, o áudio não está chegando na saída. Nada mudou na conexão em si, só no registro: é o próximo passo da investigação do áudio mudo.

O que mudou na versão 0.1.24
Mudança no diagnóstico: o registro de logs da versão 0.1.23 mostrou uma resposta decisiva — a lista completa de pontos de áudio do Windows é igual antes e depois de conectar o iPhone, e nenhum ponto se chama iPhone. Ou seja, o iPhone não cria um ponto de áudio no Windows: o som do celular vai direto para a saída de som padrão do computador. Por isso o programa não procura mais o ponto do iPhone, e o nível de som agora é medido na saída padrão: depois de conectar, ele lê o nível de som da saída padrão 5 vezes e registra o maior valor. Se o celular está tocando e o nível fica em zero, o áudio não está chegando na saída, e o log mostra isso na hora. A lista completa de pontos continua no log, mas só ao abrir o programa, porque ela não muda ao conectar, e o log ficou mais curto. Nada mudou na conexão em si, só no registro: é o próximo passo da investigação do áudio mudo.

O que mudou na versão 0.1.23
Novidade no diagnóstico: o registro de logs agora lista todos os pontos de áudio do Windows, de saída e de entrada, com o nome, o estado e o código de cada um, ao abrir o programa e depois de cada conexão. Na versão 0.1.22, o ponto do iPhone não aparecia entre os pontos de saída, mesmo com o iPhone conectado, então não dava para ler o estado nem o nível de som dele. Agora o log mostra todos os pontos, para descobrir como o ponto do iPhone se chama de verdade e se ele é de saída ou de entrada. Depois de conectar, o log também registra de novo qual é a saída de som padrão do Windows, para ver se conectar o aparelho muda a saída padrão. Nada mudou na conexão em si, só no registro: é o próximo passo da investigação do áudio mudo.

O que mudou na versão 0.1.22
Corrigido: o diagnóstico da versão 0.1.21 procurava o ponto de áudio no lugar errado e não conseguia ler nada: todo o log vinha como "não foi possível ler". Os códigos que o programa usa para conectar não são os códigos do ponto de áudio do Windows, então o diagnóstico não achava o ponto. Agora ele procura o ponto de áudio de verdade pelo nome do aparelho, por exemplo "iPhone", e consegue ler o estado dele e o nível de som depois de conectar. O resto do log continua igual: o que pediu cada conexão, os pontos considerados, qual ponto foi usado e quanto tempo a conexão levou. Nada mudou na conexão em si, só no diagnóstico.

O que mudou na versão 0.1.21
Novidade: o registro de logs ficou mais completo, para investigar o áudio mudo. Agora cada tentativa de conexão registra o que pediu a conexão (abertura do programa, Alt mais E, Alt mais C, Enter ou duplo clique), os pontos de áudio considerados com o estado de cada um no Windows, qual ponto foi usado e quanto tempo a conexão levou. Depois de conectar, o programa lê o nível de som do ponto usado, 5 vezes, e registra o maior valor: se o celular está tocando e o nível fica em zero, o áudio não está chegando no ponto. Ao abrir, também registra qual é a saída de som padrão do Windows. Nada mudou na conexão em si, só no registro: é um diagnóstico para descobrir por que o áudio fica mudo.

O que mudou na versão 0.1.20
Corrigido: nas janelas da lista de atalhos (F1) e do guia de uso (F2), a tentativa da versão 0.1.19 não funcionou: as setas só repetiam o título da janela. Agora o texto está numa lista, uma linha por item, e as setas andam de linha em linha, com o leitor de tela anunciando cada uma. O botão OK continua lá (Enter fecha, Esc também fecha). Os itens do menu não têm mais letras de atalho, então o leitor de tela anuncia só o nome do item, sem a letra. E no Colabore conosco, o botão Copiar chave Pix não anuncia mais a palavra retorno.

O que mudou na versão 0.1.19
Corrigido: nas janelas da lista de atalhos (F1) e do guia de uso (F2), agora dá para ler o texto linha por linha com as setas do teclado, e cada janela tem um botão OK (Enter fecha, Esc também fecha). O menu também ficou mais curto: agora os itens são só "Lista de atalhos: F1", "Guia de uso: F2", "Verificar atualização", "Gerar Logs", "Colabore conosco...", "Projeto no GitHub" e "Sobre...", sem as descrições longas que o leitor de tela lia depois do nome.

O que mudou na versão 0.1.18
Novidade: menu no topo da janela. Pressione Alt para abrir o menu e use as setas para navegar. O menu tem: teclas de atalho (também no F1), guia de uso (também no F2), verificar atualização, gerar logs, colabore conosco, abrir a página do projeto no GitHub e sobre. Ao abrir o programa, aparece uma mensagem falando do F1 e do F2, com uma caixa para não mostrar mais, se você quiser. A verificação de atualização também pode ser feita a qualquer hora pelo menu, e ela avisa o resultado: se já estiver na versão mais recente, se não deu para verificar, ou se tem uma versão nova. O gerador de logs salva um arquivo com a versão do programa, a versão do Windows, a lista de aparelhos e o registro das conexões, para ajudar a resolver problemas.

O que mudou na versão 0.1.17
Corrigido: a atualização automática não funcionava. O programa passava o endereço da pasta com uma aspa no fim, e o ajudante parava com erro de sintaxe. Agora o endereço é passado do jeito certo, o ajudante não tenta mais trocar os próprios arquivos, e o programa abre de novo mesmo se algum arquivo falhar. Importante: quem está na 0.1.16 precisa instalar a 0.1.17 extraindo o ZIP por cima da pasta do programa, porque o atualizador quebrado da 0.1.16 não consegue trazer ela sozinho. A partir da 0.1.17, a atualização automática volta a funcionar.

O que mudou na versão 0.1.16
Corrigido: antes de conectar, o programa agora busca o ponto de áudio atual do aparelho direto no Windows, em vez de usar só o ponto guardado na lista de quando abriu. O ponto guardado pode ser o da sessão antiga, que o Windows deixou para trás.

O que mudou na versão 0.1.15
Corrigido: ao conectar, o programa agora conecta uma vez só, sem fechar e abrir de novo por dentro, e a espera voltou a ser a simples de 2 segundos depois de desconectar, porque a espera pelo sinal de fechamento deixava tudo lento e não resolvia o mudo. O status continua sendo anunciado pelo leitor de tela com a mensagem completa.

O que mudou na versão 0.1.14
Corrigido: o áudio ainda podia ficar mudo ao reconectar, porque o programa esperava um tempo fixo depois de desconectar, e o tempo que o Windows leva para desfazer a sessão varia. Agora ele espera o sinal de verdade de que a sessão terminou, antes de conectar de novo. O status agora também é anunciado pelo leitor de tela com a mensagem completa.

O que mudou na versão 0.1.13
Novidade: atualização automática. Ao abrir, o programa olha no GitHub se saiu uma versão nova e pergunta antes de baixar qualquer coisa. Se você aceitar, ele baixa só os arquivos do programa (nunca o instalador do .NET), troca os arquivos e abre o programa de novo, sozinho. Suas configurações não se perdem.

O que mudou na versão 0.1.12
Corrigido: o áudio ainda podia ficar mudo ao conectar de novo. Agora, ao conectar, o programa espera um momento também entre fechar a primeira conexão e abrir a segunda, para não agarrar o ponto de áudio velho.

O que mudou na versão 0.1.11
Corrigido: ao fechar o programa com o celular conectado, ou ao pressionar Reconectar (Alt+E), o áudio podia ficar mudo ao conectar de novo. Agora o programa espera um momento depois de desconectar, antes de conectar de novo, e também espera um momento ao fechar com o celular conectado, antes de sair. Se pressionar Reconectar enquanto o programa já estiver conectando, ele avisa "Já estou conectando" em vez de não fazer nada.

O que vem dentro desta pasta?
1. ReceptorAudioAcessivel.exe - É o programa. Clique duas vezes nele para abrir.
2. Leia-me.txt - Este arquivo, com as instruções.
3. windowsdesktop-runtime-8.0.34-win-x64.exe - É o instalador do .NET Desktop Runtime 8, da Microsoft. Ele é necessário para o programa rodar. Você só precisa instalar uma vez. Se o seu computador já tiver o .NET 8 instalado, pode pular o passo 1.
4. Atualizador.exe e outros arquivos pequenos, com o mesmo nome do programa. O Atualizador.exe é o programa ajudante que troca os arquivos quando há uma atualização. Não apague nenhum deles, eles fazem parte do programa.

Requisitos
- Windows 10, versão 2004 ou mais nova, ou Windows 11.
- Bluetooth no computador.
- Celular pareado com o computador.
- .NET Desktop Runtime 8, versão 8.0.34, para Windows 64 bits.

Passo 1 - Instalar o .NET, só se precisar
Como saber se precisa? Se ao abrir o programa aparecer uma mensagem dizendo que você precisa instalar o .NET, ou um botão "Baixar agora", é porque precisa.
1. Na pasta do programa, procure o arquivo windowsdesktop-runtime-8.0.34-win-x64.exe.
2. Clique duas vezes nele para abrir o instalador.
3. Clique no botão Instalar.
4. Espere terminar e clique em Fechar.
5. Agora abra o programa de novo.
Se preferir baixar direto da Microsoft, o endereço oficial é:
https://dotnet.microsoft.com/download/dotnet/8.0
Lá, procure .NET Desktop Runtime 8.0.34, Windows, x64.

Passo 2 - Extrair o arquivo ZIP
1. Baixe o arquivo ReceptorAudioAcessivel.zip no computador, não no celular.
2. Clique com o botão direito no arquivo ZIP e escolha Extrair tudo.
3. Vai aparecer uma pasta chamada ReceptorAudioAcessivel. É dentro dela que estão o programa, este Leia-me e o instalador do .NET.

Passo 3 - Abrir o programa pela primeira vez
1. Dentro da pasta ReceptorAudioAcessivel, clique duas vezes em ReceptorAudioAcessivel.exe.
2. O Windows pode mostrar um aviso azul dizendo "O Windows protegeu o PC", porque o programa ainda não tem assinatura. Isso é normal.
3. Se aparecer, clique em "Mais informações" e depois em "Executar mesmo assim".
4. O programa abre com o título "Receptor de Áudio Bluetooth - Acessível".

Passo 4 - Parear o celular com o computador, só na primeira vez
1. No computador, abra Configurações, Bluetooth e dispositivos, e pareie o celular.
2. No celular, abra Ajustes (iPhone) ou Configurações (Android), Bluetooth, e toque no nome do computador para conectar o celular ao PC. Ele precisa aparecer como Conectado, não só Pareado.
3. Só depois abra o programa.

Passo 5 - Conectar e ouvir
1. No programa, pressione Alt mais A para Atualizar lista.
2. Use as setas para cima e para baixo para escolher o celular na lista.
3. Pressione Alt mais C para Conectar, ou Enter na lista.
4. O status vai dizer só o nome do celular e conectado. Por exemplo: iPhone conectado.
5. Toque uma música no celular. O som vai sair nas caixas do computador.

Atalhos do teclado
- Alt: abrir o menu.
- F1: mostrar a lista de teclas de atalho.
- F2: mostrar o guia de uso.
- Alt mais A: Atualizar lista.
- Alt mais C: Conectar ao aparelho escolhido.
- Alt mais D: Desconectar.
- Alt mais E: Reconectar.
- Enter, na lista: Conectar ao aparelho escolhido.
- Tab: passar de um botão para o outro.

Botão Reconectar, Alt mais E
Use este botão quando o áudio ficar mudo, sem precisar reiniciar o Bluetooth.
Ele desconecta e conecta de novo ao celular escolhido. Se o áudio continuar mudo, pressione de novo: geralmente o som volta na segunda ou terceira tentativa.
É a mesma coisa que dar Enter na lista, só que com um botão e um atalho próprios.

Se o áudio ficar mudo ao conectar de novo
Isso é uma falha conhecida do Windows no receptor de áudio Bluetooth. O Windows diz que conectou, mas o som não começa a transmitir, porque a sessão de áudio antiga ficou presa e a conexão nova agarrou essa sessão velha.
O que fazer: pressione Alt mais E para Reconectar, duas ou três vezes se precisar. Geralmente o som volta na segunda ou terceira tentativa. Se mesmo assim não voltar, desligue o Bluetooth e ligue de novo em Configurações, Bluetooth e dispositivos, no Windows, e conecte de novo.
Estamos trabalhando para resolver isso. Quando sair a correção, o programa vai avisar sozinho, pela atualização automática.

O que o programa não faz
- Não atende chamadas de telefone.
- Não controla play e pause no celular.
- Só recebe áudio, como música e vídeo.
- Só conecta um aparelho por vez.
- Fone de ouvido e caixa de som Bluetooth só recebem áudio, eles não mandam áudio para o computador, então não funcionam como fonte neste programa.
- Funciona com qualquer aparelho que manda áudio por Bluetooth, como iPhone, celular Android, tablet ou outro computador, depois de pareado.

Lista de aparelhos
A lista mostra os aparelhos já pareados com o computador.
O aparelho conectado aparece com o nome marcado, por exemplo: iPhone - conectado, ou o nome do seu celular Android - conectado.
A lista continua navegável mesmo quando conectado, com Tab e com as setas.

Reconectar automaticamente
Se marcar a caixa "Reconectar automaticamente ao abrir", o programa tenta conectar sozinho ao último aparelho usado, quando abrir.

Atualização automática
Ao abrir, o programa olha no GitHub se saiu uma versão nova. Se tiver, ele pergunta: "Nova versão disponível. Deseja atualizar agora?" Nada é baixado sem você aceitar. Se você disser não, o programa abre normal e pergunta de novo outro dia. Se você aceitar, ele baixa a atualização, mostrando o progresso no status, depois fecha, troca os arquivos do programa e abre de novo, sozinho. O download é pequeno, só os arquivos do programa, sem o instalador do .NET. Suas configurações, como o último aparelho e o reconectar automático, ficam guardadas num arquivo separado e não se perdem. Se não tiver internet, o programa só abre normal. Você também pode verificar a qualquer hora pelo menu, em Verificar atualização. Nesse caso o programa avisa o resultado: se já estiver na versão mais recente, se não deu para verificar, ou se tem uma versão nova.

Problemas comuns
- O programa não abre e pede o .NET: instale o arquivo windowsdesktop-runtime-8.0.34-win-x64.exe, no passo 1.
- O celular não aparece na lista: confira se ele está pareado e conectado ao PC no Ajustes ou Configurações, Bluetooth do celular, e pressione Alt mais A para atualizar a lista.
- Conectou, mas não sai som: pressione Alt mais E para Reconectar, duas ou três vezes se precisar, geralmente o som volta na segunda ou terceira tentativa. Se não voltar, desligue e ligue o Bluetooth em Configurações, Bluetooth e dispositivos, no Windows, e conecte de novo. Confira também o volume do celular e do computador.
- O Windows mostrou "O Windows protegeu o PC": clique em "Mais informações" e depois em "Executar mesmo assim".

Versão 0.1.22, 29 de dezembro de 2026.
Criado por Alex Oliveira.
Programa gratuito, feito para a comunidade de pessoas cegas e com baixa visão.
