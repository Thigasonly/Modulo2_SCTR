# Módulo 2 — Proteção contra curto-circuito (ANSI 50 / 51 / 50BF)

Trabalho de Sistemas Computacionais em Tempo Real (UFU). O Módulo 2 (M2) é o núcleo de proteção do sistema: recebe as medições das *merging units* (MUs) do M1, roda uma máquina de estados por MU com as funções de sobrecorrente instantânea (50), temporizada com curvas IEC (51) e falha de disjuntor (50BF), manda o trip aos disjuntores (M6), informa eventos e alarmes ao supervisório (M3), de onde recebe a parametrização, e manda os alarmes à filtragem de eventos (M4).

Feito em C# (.NET 10), WinForms. Toda a comunicação é por UDP, com um objeto JSON em UTF-8 por datagrama.

## 1. Visão geral da integração

No teste com o switch do laboratório (rede 192.168.0.x), o grupo usou: **todos mandam para o broadcast da rede, `192.168.0.255`**. O M1 envia as medições para a porta 5001; o M2 envia tudo para a 5002, e o M3 manda o 100/11 também para a 5002. A exceção é o 100/10, que vai em unicast para o IP da MU, na porta 5001. Quem escuta uma porta separa os pacotes pela `URI`.

```mermaid
flowchart LR
    M1["M1 — Merging Units<br/>(placa idMU 1 + mockup idMU 2–10)"]
    M2["M2 — Proteção<br/>(este repositório)"]
    M3["M3 — Supervisório"]
    M6["M6 — Disjuntores<br/>(simulador à parte ou simulado no M3)"]
    M4["M4 — Filtragem de eventos"]

    M1 -- "99/1, 99/2 medições<br/>broadcast → :5001" --> M2
    M2 -- "100/10 curto identificado<br/>unicast → IP da MU :5001" --> M1
    M3 -- "100/11 parametrização<br/>broadcast → :5002" --> M2
    M2 -- "200/3 eventos · 200/4 alarmes · ACK do 100/11<br/>broadcast → :5002" --> M3
    M2 -- "200/1 trip · 200/2 trip de retaguarda<br/>broadcast → :5002" --> M6
    M2 -- "200/4 alarmes (só ida)<br/>broadcast → :5002" --> M4
    M3 -. "103/2 CMD_CHAVE<br/>→ :5006" .-> M6
    M6 -. "103/1 EST_CHAVE<br/>broadcast → :5003" .-> M3
```

**Broadcast da rede** é o endereço de broadcast da sub-rede usada: `10.132.160.255` no ZeroTier do grupo; no switch do laboratório, `192.168.0.255` (rede 192.168.0.x).

O M2 troca pacotes com o M1 e o M3, manda o trip ao M6 e os alarmes ao M4. Ninguém do grupo implementa o M6 em hardware: o M3 simula as chaves por dentro e recebe o 200/1 e o 200/2 na porta 5002. O M4 (filtragem de eventos) escuta os alarmes do M2 na mesma porta 5002 e monta os filtros com eles; é uma comunicação de uma via só, o M4 não manda nada ao M2. O M5 não troca pacotes com o M2.

Os padrões da tela do M2 são os do teste no switch do grupo (portas 5001 e 5002, destinos em `192.168.0.255`). Para o teste local com o simulador, num PC só, os valores ficam comentados em `Configuracao.cs` (portas 5000, 53002, 53003 e 53006, destinos em `127.0.0.1`). A seção 6 mostra como trocar; o código é o mesmo.

## 2. O que manda pra quem

| URI | De → Para | Esquema do grupo | Teste local (simulador) | Quando |
| --- | --- | --- | --- | --- |
| **99/1** | M1 → M2 | broadcast :5001 | :5000 | Medição normal. A cada 100 ms; a cada 1 ms quando a corrente passa do pickup do M1 |
| **99/2** | M1 → M2 | broadcast :5001 | :5000 | Medição com provável curto (> 50 A), a cada 1 ms |
| **100/11** | M3 → M2 | broadcast :5002 | :53002 | O operador muda um parâmetro de proteção de uma MU |
| **100/11 (ACK)** | M2 → M3 | Destino M3: broadcast :5002 | `127.0.0.1`:53003 | Parâmetro aceito e aplicado. Recusado = sem ACK |
| **100/10** | M2 → M1 | unicast, IP da MU :5001 | IP da MU :5002 | Trip (E3): confirmação de "curto identificado" |
| **200/1** | M2 → M6 | Destino M6: broadcast :5002 | `127.0.0.1`:53006 | Trip (E3): abrir o disjuntor da MU (`DJ-NN`) |
| **200/2** | M2 → M6 | Destino M6: broadcast :5002 | `127.0.0.1`:53006 | Falha de disjuntor (E6): abrir o disjuntor de retaguarda (`DJ-MONTANTE`) |
| **200/3** | M2 → M3 | Destino M3: broadcast :5002 | `127.0.0.1`:53003 | Início de curto, fim de evento, MU restabelecida ou removida |
| **200/4** | M2 → M3 e M4 | Destino M3: broadcast :5002 | `127.0.0.1`:53003 | Alarme: MU sem pacotes (E5) ou falha de disjuntor (E6) |

Todos os pacotes têm `URI` e `idMU`. O M2 classifica o que recebe **só pela `URI`**. O Destino M3 e o Destino M6 da tela aceitam qualquer IPv4: o broadcast da rede ou o IP do PC do M3. Com o IP de um PC no lugar do broadcast, o M4 só recebe os alarmes se rodar nesse mesmo PC.

### Por módulo

**M1 (Merging Units)**
- Recebe do M1: 99/1 e 99/2, na porta de escuta do M1 (5001 no grupo). A porta é aberta com `ReuseAddress`, para outro programa no mesmo PC (o M3, por exemplo) também poder escutá-la.
- Envia ao M1: 100/10 no trip, sempre em unicast para o IP de onde vieram as medições daquela MU, porta 5001 no grupo. O M1 só registra no log.
- O M2 não usa o `timestamp` nem o `seq` do M1 para calcular: mede o tempo com o próprio relógio, na chegada.

**M3 (Supervisório)**
- Recebe do M3: 100/11 na porta de escuta do M3 (5002 no grupo), um parâmetro por pacote. Como o M2 também envia em broadcast para a 5002, os próprios 200/x e ACKs voltam para essa escuta e são descartados (contador "Descartados" da barra de status). Pacotes com `reconhecimento: true` são descartados (são ACKs, não pedidos).
- Envia ao M3: 200/3, 200/4 e o ACK do 100/11, todos para o Destino M3 da tela. O ACK não volta para a porta de origem do pedido, porque o M3 pode mandar o 100/11 de uma porta qualquer.
- 100/11 de uma MU que o M2 ainda não viu é descartado.

**M6 (Disjuntores)**
- Envia ao M6: 200/1 (trip do disjuntor da MU) e 200/2 (trip do disjuntor de montante), para o Destino M6 da tela.
- O M2 não espera confirmação do M6. Sabe que o disjuntor abriu pela corrente: 3 amostras seguidas abaixo do pickup em até 100 ms.
- O requisito original fala em "broadcast de trip": no esquema do grupo o trip sai em broadcast. Nos padrões da tela (teste local) sai em unicast para `127.0.0.1`. Trocar é só configuração; o socket já está com `EnableBroadcast`.

**M4 (Filtragem de eventos)**
- Comunicação de uma via: o M2 envia, o M4 só escuta. O M4 escuta a porta 5002 e usa os alarmes do M2 (200/4) para montar os filtros.
- Não há pacote só para o M4: os alarmes são os mesmos que vão ao M3, em broadcast. Pelo mesmo motivo ele também recebe os 200/1, 200/2, 200/3 e ACKs. O 100/10 é unicast para a MU e não chega a ele.
- Nas regras, os campos têm os nomes exatos do JSON: o trip do M2 é `URI` = `200/1`, a MU é `idMU`, e a corrente do trip vem no próprio 200/1 (`correnteTrip`). Exemplo: `URI = 200/1 && idMU = 3 && correnteTrip > 15`. Para saber se a MU *está* em curto, use o 200/3: começa no `INICIO_CURTO_50/51` e termina no `FIM_EVENTO`.
- Se o M4 rodar no mesmo PC que o M3, os dois escutam a 5002 e precisam abrir o socket com `ReuseAddress`.

## 3. Formato dos pacotes

Exemplos reais, tirados da captura do Wireshark em [`Validacao/captura_wireshark.txt`](Validacao/captura_wireshark.txt).

### Recebidos pelo M2

```jsonc
// 99/1 e 99/2 — M1 → M2. timestamp = µs desde que a MU ligou; fases B e C são cópias da A (um TC só)
{"URI":"99/1","idMU":1,"seq":1532,"timestamp":18274635,"rms_fase_a":12.04,"rms_fase_b":12.04,"rms_fase_c":12.04,"pickup_ativo":false}

// 100/11 — M3 → M2. parametro: pickup_F50 | pickup_F51 | dial_F51 | tipo_curva
{"URI":"100/11","idMU":1,"parametro":"pickup_F51","valor":20,"reconhecimento":false}
```

### Enviados pelo M2

```jsonc
// 100/11 ACK — M2 → M3: o mesmo pedido, com reconhecimento = true e o valor aplicado
{"URI":"100/11","idMU":1,"parametro":"pickup_F51","valor":20,"reconhecimento":true}

// 100/10 — M2 → M1 (IP da MU)
{"URI":"100/10","idMU":3,"comando":0}

// 200/1 — M2 → M6. comando 1 = abrir
{"URI":"200/1","idMU":3,"idAtivo":"DJ-03","timeStamping":"2026-12-06T16:09:21.238Z","funcaoAtuada":"F51","correnteTrip":40,"comando":1}

// 200/2 — M2 → M6. Sempre para o disjuntor de montante
{"URI":"200/2","idMU":1,"idAtivo":"DJ-MONTANTE","timeStamping":"2026-12-06T16:09:24.242Z","motivoFalha":"Disjuntor DJ-01 não abriu em 100 ms","comando":1}

// 200/3 — M2 → M3
{"URI":"200/3","idMU":3,"timeStamping":"2026-12-06T16:09:21.240Z","tipoEvento":"INICIO_CURTO_51","descricao":"ANSI 51 atuada na fase A, 40,00 A"}
{"URI":"200/3","idMU":3,"timeStamping":"2026-12-06T16:09:21.280Z","tipoEvento":"FIM_EVENTO","descricao":"Disjuntor DJ-03 abriu: corrente abaixo do pickup"}

// 200/4 — M2 → M3
{"URI":"200/4","idMU":1,"timeStamping":"2026-12-06T16:09:24.244Z","codigoErro":"FALHA_MECANICA_50BF","descricao":"Disjuntor DJ-01 não abriu em 100 ms","estadoSistema":"E6 - Falha de disjuntor"}
{"URI":"200/4","idMU":2,"timeStamping":"2026-12-06T16:09:26.267Z","codigoErro":"TIMEOUT_REDE_WDT","descricao":"MU 2 sem pacotes há 300 ms","estadoSistema":"E5 - Erro de rede"}
```

`timeStamping` é gerado pelo M2: ISO 8601, UTC, com milissegundos (`yyyy-MM-ddTHH:mm:ss.fffZ`).

### Valores combinados

Ficam todos em [`Modulo2.Core/Pacotes/Constantes.cs`](Modulo2.Core/Pacotes/Constantes.cs); se algo mudar, muda só a linha.

| Campo | Valores |
| --- | --- |
| `tipoEvento` (200/3) | `INICIO_CURTO_50`, `INICIO_CURTO_51` (ligam o TRIP no M3), `FIM_EVENTO` (desliga), `MU_RESTABELECIDA`, `MU_REMOVIDA` (encerram o alarme de rede no M3) |
| `codigoErro` (200/4) | `TIMEOUT_REDE_WDT` (E5), `FALHA_MECANICA_50BF` (E6) |
| `estadoSistema` (200/4) | `E5 - Erro de rede`, `E6 - Falha de disjuntor` (o M3 só exibe) |
| `idAtivo` (200/1, 200/2) | `DJ-NN` = disjuntor da MU com 2 dígitos (`DJ-03`); `DJ-MONTANTE` = retaguarda, um só para todas as MUs |
| `funcaoAtuada` (200/1) | `F50`, `F51` |
| `comando` (200/1, 200/2) | `1` = abrir |
| `parametro` (100/11) | `pickup_F50` (A), `pickup_F51` (A), `dial_F51`, `tipo_curva` (0 Normal Inversa, 1 Muito Inversa, 2 Extremamente Inversa, 3 Inversa Longa) |

## 4. Sequências

### Curto com o disjuntor abrindo normalmente

```mermaid
sequenceDiagram
    participant M1 as M1 (MU 3)
    participant M2 as M2
    participant M6 as M6 (no M3)
    participant M3 as M3

    M1->>M2: 99/1 a cada 100 ms (E1, normal)
    M1->>M2: corrente passa do pickup: 99/1 ou 99/2 a cada 1 ms
    Note over M2: E2: F50 instantânea ou curva IEC da F51 acumulando
    M2->>M6: 200/1 trip, DJ-03 (sempre o primeiro, req. 3.1 < 32 ms)
    M2->>M1: 100/10 curto identificado
    M2->>M3: 200/3 INICIO_CURTO_50 ou INICIO_CURTO_51
    Note over M2: E4: espera o disjuntor abrir
    M1->>M2: 3 amostras seguidas abaixo do pickup em até 100 ms
    M2->>M3: 200/3 FIM_EVENTO (volta ao E1)
```

### Disjuntor que não abre (50BF)

```mermaid
sequenceDiagram
    participant M1 as M1 (MU 1)
    participant M2 as M2
    participant M6 as M6 (no M3)
    participant M3 as M3

    M2->>M6: 200/1 trip, DJ-01
    M2->>M1: 100/10
    M2->>M3: 200/3 INICIO_CURTO_50
    Note over M2: 100 ms sem 3 amostras abaixo do pickup
    M2->>M6: 200/2 trip de retaguarda, DJ-MONTANTE
    M2->>M3: 200/4 FALHA_MECANICA_50BF (E6)
    M1->>M2: corrente abaixo do limiar de corrente nula (1 A)
    M2->>M3: 200/3 FIM_EVENTO (volta ao E1)
```

### MU que para de mandar (watchdog)

```mermaid
sequenceDiagram
    participant M1 as M1 (MU 2)
    participant M2 as M2
    participant M3 as M3

    Note over M1,M2: 300 ms sem pacote da MU 2 (no E1 ou E2)
    M2->>M3: 200/4 TIMEOUT_REDE_WDT (E5)
    alt a MU volta a mandar
        M1->>M2: 99/x
        M2->>M3: 200/3 MU_RESTABELECIDA (volta ao E1)
    else 10 s sem pacote
        M2->>M3: 200/3 MU_REMOVIDA (thread da MU é finalizada)
    end
```

### Parametrização

```mermaid
sequenceDiagram
    participant M3 as M3
    participant M2 as M2

    M3->>M2: 100/11 {"parametro":"pickup_F51","valor":20,"reconhecimento":false}
    alt valor válido
        Note over M2: aplica na próxima amostra, sem sair do estado
        M2->>M3: 100/11 igual, com "reconhecimento":true
    else valor recusado
        Note over M2: mantém o valor anterior, registra no log, sem ACK
    end
```

Regras de validação: `tipo_curva` inteiro de 0 a 3; pickups e dial maiores que 0; `pickup_F50` sempre acima do `pickup_F51` em vigor (para subir os dois, mande o F50 primeiro).

## 5. Máquina de estados (uma por MU)

| Estado | O que faz | Sai para |
| --- | --- | --- |
| E0 Inicialização | Thread criada no 1º pacote de um `idMU` novo (máx. 10 MUs). Espera um 100/11 por 1 s; senão usa os padrões da tela | E1 |
| E1 Normal | Monitora a corrente | E2 (acima do pickup), E5 (300 ms sem pacote) |
| E2 Pickup | F50 instantânea; F51 acumula a fração da curva IEC cumprida a cada amostra | E3 (trip), E1 (transitório: voltou abaixo do pickup; só uma linha no log, sem pacote), E5 |
| E3 Trip | Envia 200/1, 100/10 e 200/3, nessa ordem | E4 |
| E4 Supervisão do disjuntor | Espera 3 amostras seguidas abaixo do pickup | E1 (`FIM_EVENTO`), E6 (100 ms sem confirmar) |
| E5 Erro de rede | Alarme `TIMEOUT_REDE_WDT` enviado | E1 com qualquer pacote (`MU_RESTABELECIDA`) |
| E6 Falha de disjuntor | 200/2 e alarme `FALHA_MECANICA_50BF` enviados | E1 com corrente nula (`FIM_EVENTO`) |

## 6. Configuração

Tudo editável na tela antes de clicar em **Iniciar** (a configuração trava enquanto o M2 roda).

### Integração com o grupo

| Campo da tela | Valor |
| --- | --- |
| Escuta do M1 (porta) | 5001 |
| Escuta do M3 (porta) | 5002 |
| Destino M3 (IP, porta) | `192.168.0.255` : 5002 |
| Destino M6 (IP, porta) | `192.168.0.255` : 5002 |
| 100/10 ao M1 (porta) | 5001 |

Antes de clicar em Iniciar:
- **Modulo2.Simulador fechado** (ele escuta a 5002, a mesma porta em que o M2 recebe o 100/11 no grupo) e um M2 só aberto na rede.
- **Firewall:** liberar o `Modulo2.App` nas redes particulares **e** públicas. Uma rede sem internet costuma ser classificada como pública, e os pacotes chegam bloqueados sem aviso. A permissão vale para o caminho do exe: rodar de outra pasta pede de novo.
- **Switch sem roteador:** ninguém recebe IP automático. Ponha um IP fixo na placa Ethernet, na faixa combinada, com máscara 255.255.255.0.
- **Wi-Fi e VPNs** (Radmin, ZeroTier) desligados no teste com o switch, para os pacotes não saírem pela placa errada.

### Padrões (switch do grupo) e teste local com o simulador

Os padrões estão em [`Modulo2.Core/Protecao/Configuracao.cs`](Modulo2.Core/Protecao/Configuracao.cs): são os valores usados no teste com o switch do grupo. Os valores do teste local ficam comentados logo abaixo de cada linha de rede.

O simulador só funciona com os valores do teste local. Com os do switch, o trip vai para `192.168.0.255`, que só volta ao próprio PC se ele estiver na rede 192.168.0.x; além disso, o M2 e o simulador disputariam as portas 5001 e 5002. Para usar o simulador, escolha uma das duas formas:
- **Na tela**, antes de clicar em Iniciar: digite os valores da coluna "Teste local" nos campos de rede. Não precisa recompilar.
- **No código**: em `Configuracao.cs`, comente as 7 linhas do switch e descomente as 7 linhas "simulador"; recompile.

| Item | Padrão (switch) | Teste local (simulador) |
| --- | --- | --- |
| Escuta do M1 (99/x) | porta 5001 | porta 5000 |
| Escuta do M3 (100/11) | porta 5002 | porta 53002 |
| Destino M3 (200/3, 200/4, ACK) | `192.168.0.255` : 5002 | `127.0.0.1` : 53003 |
| Destino M6 (200/1, 200/2) | `192.168.0.255` : 5002 | `127.0.0.1` : 53006 |
| 100/10 ao M1 | IP de origem da MU : 5001 | IP de origem da MU : 5002 |

| Item | Padrão |
| --- | --- |
| Pickup F50 / F51 | 50 A / 15 A |
| Dial F51 / tipo de curva | 0,1 / 0 (Normal Inversa) |
| Remoção da thread sem pacotes | 10 s |
| Limiar de corrente nula (fim do E6) | 1,0 A |
| Fixos (só exibidos) | máx. 10 MUs, watchdog 300 ms, 50BF 100 ms, espera do E0 1 s, 3 amostras estáveis |

## 7. Como rodar

No Visual Studio 2026 (carga de trabalho de desktop .NET):

1. Abra `Modulo2.slnx`.
2. Para testar sem os outros módulos, inicie o **Modulo2.App** e o **Modulo2.Simulador** juntos: clique com o botão direito na solução → **Configurar Projetos de Inicialização** → **Vários projetos de inicialização** → marque os dois como **Iniciar**.
3. Na tela do M2, troque os campos de rede para os valores do teste local (seção 6) e clique em **Iniciar**. O simulador já começa a mandar 99/1 de 3 MUs para `127.0.0.1:5000`.
4. Testes unitários: **Teste → Gerenciador de Testes → Executar Todos**.

O simulador imita o M1 (com a cadência combinada de 100 ms / 1 ms), o M6 (o 200/1 abre o disjuntor em 30 ms) e o M3 (manda 100/11 e mostra tudo o que chega nas portas 53003, 53006 e 5002). O laço M1 → M2 → M6 → M1 fecha num PC só. Comandos no console:

| Comando | Efeito |
| --- | --- |
| `n <qtd>` | quantidade de MUs (ex. `n 11` testa o limite de 10) |
| `i <idMU> <A>` | corrente da MU (ex. `i 3 200` para um curto; `i * 20` em todas) |
| `x <idMU>` | desliga/religa a MU (testa o watchdog) |
| `f <idMU>` | trava/destrava o disjuntor da MU (testa o 50BF) |
| `r` | fecha todos os disjuntores |
| `p <idMU> <parametro> <valor>` | manda um 100/11 (ex. `p 3 pickup_F51 20`) |
| `s` | mostra as MUs |
| `q` | sai e mostra o total enviado |

## 8. Estrutura do repositório

| Pasta | Conteúdo |
| --- | --- |
| `Modulo2.Core` | Lógica sem tela: pacotes e serializador (`Pacotes/`), receptoras e envio UDP (`Rede/`), curvas IEC, FSM, threads e dados compartilhados (`Protecao/`) |
| `Modulo2.App` | Tela WinForms: configuração, Iniciar/Parar, monitoramento das MUs com a cor do estado |
| `Modulo2.Testes` | Testes xUnit: JSON combinado, curvas IEC, acumulador da F51 e FSM com relógio simulado |
| `Modulo2.Simulador` | Console que imita M1, M3 e M6 |
| `Validacao` | Teste de carga (10 MUs a 1 ms por 60 s) e captura do Wireshark com todos os pacotes de saída |
