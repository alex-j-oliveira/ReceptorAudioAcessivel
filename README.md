Receptor de Áudio Bluetooth - Acessível
Versão 0.1.11
Criado por Alex Oliveira
Leia-me - Como instalar e usar

O que é este programa?
Este programa transforma o seu computador Windows em uma caixa de som Bluetooth.
Você pareia o celular com o computador, conecta no programa, toca uma música no celular e o som sai nas caixas do computador.
Ele foi feito para ser usado com leitor de tela: NVDA, JAWS e Narrador do Windows.
Não precisa de internet para usar, só para baixar.

O que mudou na versão 0.1.11
Corrigido: ao fechar o programa com o celular conectado, ou ao pressionar Reconectar (Alt+E), o áudio podia ficar mudo ao conectar de novo. Agora o programa espera um momento depois de desconectar, antes de conectar de novo, e também espera um momento ao fechar com o celular conectado, antes de sair. Se pressionar Reconectar enquanto o programa já estiver conectando, ele avisa "Já estou conectando" em vez de não fazer nada.

O que vem dentro desta pasta?
1. ReceptorAudioAcessivel.exe - É o programa. Clique duas vezes nele para abrir.
2. Leia-me.txt - Este arquivo, com as instruções.
3. windowsdesktop-runtime-8.0.34-win-x64.exe - É o instalador do .NET Desktop Runtime 8, da Microsoft. Ele é necessário para o programa rodar. Você só precisa instalar uma vez. Se o seu computador já tiver o .NET 8 instalado, pode pular o passo 1.
4. Outros arquivos pequenos, com o mesmo nome do programa. Não apague nenhum deles, eles fazem parte do programa.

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
- Alt mais A: Atualizar lista.
- Alt mais C: Conectar ao aparelho escolhido.
- Alt mais D: Desconectar.
- Alt mais E: Reconectar.
- Enter, na lista: Conectar ao aparelho escolhido.
- Tab: passar de um botão para o outro.

Botão Reconectar, Alt mais E
Use este botão quando o áudio ficar mudo, sem precisar reiniciar o Bluetooth.
Ele desconecta e conecta de novo ao celular escolhido, e já faz a correção de fechar e abrir a conexão uma vez, para o som voltar direto.
É a mesma coisa que dar Enter na lista, só que com um botão e um atalho próprios.

Se o áudio ficar mudo ao conectar de novo
Isso é uma falha conhecida do Windows no receptor de áudio Bluetooth. O Windows diz que conectou, mas o som não começa a transmitir.
A versão 0.1.11 já faz sozinha o conserto: depois da primeira conexão, ela fecha e abre de novo uma vez, sem falar nada no meio, para acordar o som. Além disso, ao reconectar ela espera um momento depois de desconectar, antes de conectar de novo. No final, o status diz só o nome do celular e conectado. Por exemplo: "iPhone conectado".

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

Problemas comuns
- O programa não abre e pede o .NET: instale o arquivo windowsdesktop-runtime-8.0.34-win-x64.exe, no passo 1.
- O celular não aparece na lista: confira se ele está pareado e conectado ao PC no Ajustes ou Configurações, Bluetooth do celular, e pressione Alt mais A para atualizar a lista.
- Conectou, mas não sai som: pressione Alt mais E para Reconectar. Confira também o volume do celular e do computador.
- O Windows mostrou "O Windows protegeu o PC": clique em "Mais informações" e depois em "Executar mesmo assim".

Versão 0.1.11, 28 de dezembro de 2026.
Criado por Alex Oliveira.
Programa gratuito, feito para a comunidade de pessoas cegas e com baixa visão.
