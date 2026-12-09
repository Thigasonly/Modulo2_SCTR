using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using Modulo2.Core.Pacotes;
using Modulo2.Core.Rede;

namespace Modulo2.Core.Protecao
{
    // Thread de proteção de uma MU (D5): uma por idMU, no máximo 10.
    // Tira os pacotes da própria fila, passa para a FSM e faz os envios que ela pede.
    public class ProtecaoMU
    {
        public int IdMU { get; }
        private readonly Configuracao config;
        private readonly Gerenciador gerenciador;

        // Fila entre a thread receptora (põe) e esta thread (tira). Já é protegida por dentro.
        private readonly BlockingCollection<MensagemRecebida> fila = new BlockingCollection<MensagemRecebida>();

        private readonly MaquinaEstados fsm; // a lógica: estados, curvas, prazos, D6
        private readonly Enviador enviador;  // socket próprio desta MU

        // De quanto em quanto tempo a thread acorda sem pacote, para conferir os prazos.
        private const int IntervaloVerificacaoMs = 10;

        // Descrições com vírgula decimal ("240,50 A"), como no exemplo combinado
        private static readonly CultureInfo Br = CultureInfo.GetCultureInfo("pt-BR");

        private long ultimaMedicao;   // Stopwatch.GetTimestamp() da última medição
        private long medicoes;        // quantas medições já chegaram
        private double cicloMs;       // intervalo médio entre medições (req. 1.1)
        private IPAddress ipMU = IPAddress.Loopback; // origem das medições: destino do 100/10

        // Transitórios no log: no máximo 1 linha por segundo nesta MU; os outros viram um resumo.
        // Com a corrente oscilando em volta do pickup, a MU entra e sai do E2 a cada amostra de 1 ms,
        // e uma enxurrada de linhas encheria o log (que descarta linhas novas quando cheio, inclusive a do trip).
        private const int IntervaloLogTransitorioMs = 1000;
        private long ultimoLogTransitorio;  // Stopwatch.GetTimestamp() da última linha de transitório (0 = nenhuma)
        private int transitoriosOmitidos;   // transitórios desde essa linha que não foram escritos

        public ProtecaoMU(int idMU, Configuracao config, Gerenciador gerenciador)
        {
            IdMU = idMU;
            this.config = config;
            this.gerenciador = gerenciador;
            ultimaMedicao = Stopwatch.GetTimestamp(); // conta o tempo sem pacote desde a criação
            fsm = new MaquinaEstados(config, Segundos(ultimaMedicao)); // nasce no E0
            enviador = new Enviador(config);
        }

        // --- Chamados por outras threads (com o mutex do Gerenciador travado) ---

        public void Enfileirar(MensagemRecebida msg)
        {
            fila.Add(msg);
        }

        public bool FilaVazia => fila.Count == 0;

        // Não aceita mais pacotes; a thread trata o que sobrou na fila e termina.
        public void Encerrar()
        {
            fila.CompleteAdding();
        }

        // --- Rotina da thread ---
        public void Executar()
        {
            while (true)
            {
                // Espera um pacote por até 10 ms.
                if (fila.TryTake(out MensagemRecebida? msg, IntervaloVerificacaoMs))
                {
                    if (msg.Pacote is PacoteMedicao medicao)
                        ProcessarMedicao(medicao, msg);
                    else if (msg.Pacote is PacoteParametrizacao parametro)
                        ProcessarParametrizacao(parametro);

                    TabelaStatus.ContarProcessado(IdMU);
                }
                else if (fila.IsCompleted)
                {
                    break; // Encerrar() foi chamado e a fila esvaziou: fim da thread
                }
                else
                {
                    // Fila vazia: tudo o que chegou já foi tratado. Confere os prazos sem pacote
                    // (fim do E0, watchdog do E5, 50BF do E4).
                    long agora = Stopwatch.GetTimestamp();
                    EstadoMU antes = fsm.Estado;
                    AcaoFSM acao = fsm.VerificarPrazos(Segundos(agora));
                    RealizarAcao(acao, antes, agora);
                    RegistrarTransicao(antes);
                }

                ResumirTransitorios(Stopwatch.GetTimestamp());

                // A9: sem medição há TempoRemocaoMs, a thread se remove e termina.
                // Só remove se não chegou nada no meio-tempo (o Gerenciador confere a fila).
                if (Stopwatch.GetElapsedTime(ultimaMedicao).TotalMilliseconds >= config.TempoRemocaoMs
                    && gerenciador.TentarRemover(this))
                {
                    // Decisão 13 com o M3: avisa a remoção, que encerra o alarme TIMEOUT_REDE_WDT no M3
                    enviador.EnviarEvento(IdMU, Constantes.EventoMuRemovida,
                        $"MU {IdMU} removida após {config.TempoRemocaoMs / 1000.0:0.#} s sem pacotes");
                    break;
                }
            }
            enviador.Fechar();
        }

        private void ProcessarMedicao(PacoteMedicao p, MensagemRecebida msg)
        {
            ipMU = msg.Origem.Address;

            // 1) FSM e envios primeiro: o trip não espera a atualização da tela (req. 3.1)
            EstadoMU antes = fsm.Estado;
            AcaoFSM acao = fsm.ProcessarMedicao(p.RmsFaseA, p.RmsFaseB, p.RmsFaseC, Segundos(msg.InstanteChegada));
            RealizarAcao(acao, antes, msg.InstanteChegada);
            RegistrarTransicao(antes);

            // 2) Tempo de ciclo: média móvel do intervalo entre chegadas (req. 1.1)
            if (medicoes > 0)
            {
                double intervaloMs = Stopwatch.GetElapsedTime(ultimaMedicao, msg.InstanteChegada).TotalMilliseconds;
                cicloMs = medicoes == 1 ? intervaloMs : 0.9 * cicloMs + 0.1 * intervaloMs;
            }
            ultimaMedicao = msg.InstanteChegada;
            medicoes++;

            // 3) Tela
            TabelaStatus.AtualizarMedicao(IdMU, ipMU.ToString(), p.RmsFaseA, p.RmsFaseB, p.RmsFaseC, cicloMs, fsm.F51.Valor * 100);
        }

        // 100/11 (req. 2.3): a FSM valida (D6); se aplicou, manda o ACK; se recusou, só log e sem ACK.
        private void ProcessarParametrizacao(PacoteParametrizacao p)
        {
            EstadoMU antes = fsm.Estado;
            string? erro = fsm.AplicarParametro(p.Parametro, p.Valor);
            if (erro != null)
            {
                TabelaStatus.Log($"MU {IdMU}: 100/11 recusado, {p.Parametro} = {p.Valor}: {erro} (D6, valor anterior mantido, sem ACK)");
                return;
            }

            enviador.EnviarAck(p); // vai para o Destino M3 da tela, como o 200/3 e o 200/4
            TabelaStatus.AtualizarParametros(IdMU, fsm.PickupF50, fsm.PickupF51, fsm.DialF51, fsm.TipoCurva);
            TabelaStatus.Log($"MU {IdMU}: {p.Parametro} = {p.Valor} aplicado, ACK enviado ao M3");
            RegistrarTransicao(antes);
        }

        // Faz os envios que a FSM pediu. "chegada" = instante do pacote que causou a ação (ou agora, nos prazos).
        private void RealizarAcao(AcaoFSM acao, EstadoMU antes, long chegada)
        {
            switch (acao)
            {
                case AcaoFSM.Trip:
                    // E3: 200/1 primeiro, porque o req. 3.1 mede da chegada do pacote até este envio
                    enviador.EnviarTrip(IdMU, fsm.FuncaoTrip, fsm.CorrenteTrip);
                    double latenciaMs = Stopwatch.GetElapsedTime(chegada).TotalMilliseconds;

                    bool f50 = fsm.FuncaoTrip == Constantes.FuncaoF50;
                    enviador.EnviarConfirmacaoCurto(IdMU, ipMU);
                    enviador.EnviarEvento(IdMU,
                        f50 ? Constantes.EventoInicioCurto50 : Constantes.EventoInicioCurto51,
                        string.Format(Br, "ANSI {0} atuada na fase {1}, {2:F2} A", f50 ? "50" : "51", fsm.FaseTrip, fsm.CorrenteTrip));
                    fsm.ConcluirTrip(); // E3 → E4: as 3 mensagens foram enviadas

                    TabelaStatus.AtualizarTrip(IdMU, $"{fsm.FuncaoTrip} em {latenciaMs:F3} ms");
                    TabelaStatus.Log($"MU {IdMU}: E3 trip {fsm.FuncaoTrip}, fase {fsm.FaseTrip}, {fsm.CorrenteTrip:F2} A; " +
                        $"200/1 enviado {latenciaMs:F3} ms após a chegada do pacote (req. 3.1: < 32 ms)");
                    break;

                case AcaoFSM.FimEvento:
                    string descricao = antes == EstadoMU.E4
                        ? $"Disjuntor {Constantes.IdAtivo(IdMU)} abriu: corrente abaixo do pickup"
                        : $"Retaguarda {Constantes.IdAtivoRetaguarda} abriu: corrente nula na MU {IdMU}";
                    enviador.EnviarEvento(IdMU, Constantes.EventoFim, descricao);
                    TabelaStatus.Log($"MU {IdMU}: {antes} → E1, fim do evento ({descricao})");
                    break;

                case AcaoFSM.ErroRede:
                    enviador.EnviarAlarme(IdMU, Constantes.ErroTimeoutRede,
                        $"MU {IdMU} sem pacotes há {Configuracao.WatchdogMs} ms", Constantes.EstadoErroRede);
                    TabelaStatus.Log($"MU {IdMU}: E5, sem pacotes há {Configuracao.WatchdogMs} ms (alarme enviado ao M3)");
                    break;

                case AcaoFSM.FalhaDisjuntor:
                    string motivo = $"Disjuntor {Constantes.IdAtivo(IdMU)} não abriu em {Configuracao.Tempo50BFMs} ms";
                    enviador.EnviarRetaguarda(IdMU, motivo);
                    enviador.EnviarAlarme(IdMU, Constantes.ErroFalhaDisjuntor, motivo, Constantes.EstadoFalhaDisjuntor);
                    TabelaStatus.Log($"MU {IdMU}: E6, {motivo}; 200/2 enviado para {Constantes.IdAtivoRetaguarda}");
                    break;

                case AcaoFSM.Transitorio:
                    RegistrarTransitorio(chegada);
                    break;
            }
        }

        // E2 → E1 sem trip: só log, sem pacote. Mostra quanto a F51 chegou perto de atuar.
        private void RegistrarTransitorio(long chegada)
        {
            // Já houve uma linha há menos de 1 s: só conta (vai no resumo)
            if (ultimoLogTransitorio != 0
                && Stopwatch.GetElapsedTime(ultimoLogTransitorio, chegada).TotalMilliseconds < IntervaloLogTransitorioMs)
            {
                transitoriosOmitidos++;
                return;
            }

            string omitidos = transitoriosOmitidos > 0 ? $" (+{transitoriosOmitidos} omitidos antes deste)" : "";
            TabelaStatus.Log(string.Format(Br, "MU {0}: transitório de {1:F1} ms, pico {2:F2} A, F51 chegou a {3:F1}% da curva; E2 → E1 sem trip{4}",
                IdMU, fsm.DuracaoTransitorioS * 1000, fsm.PicoTransitorio, fsm.FracaoCurvaTransitorio * 100, omitidos));
            ultimoLogTransitorio = chegada;
            transitoriosOmitidos = 0;
        }

        // Passado 1 s da última linha, escreve quantos transitórios ficaram de fora (para não sumirem do log).
        // Não reinicia a janela: o próximo transitório isolado sai com os detalhes.
        private void ResumirTransitorios(long agora)
        {
            if (transitoriosOmitidos == 0
                || Stopwatch.GetElapsedTime(ultimoLogTransitorio, agora).TotalMilliseconds < IntervaloLogTransitorioMs)
                return;

            string quantos = transitoriosOmitidos == 1 ? "mais 1 transitório" : $"mais {transitoriosOmitidos} transitórios";
            TabelaStatus.Log($"MU {IdMU}: {quantos} no último segundo (resumidos para não encher o log)");
            transitoriosOmitidos = 0;
        }

        // Mostra o estado novo na tela e registra as transições que não têm envio próprio.
        private void RegistrarTransicao(EstadoMU antes)
        {
            if (fsm.Estado == antes)
                return;
            TabelaStatus.AtualizarEstado(IdMU, MaquinaEstados.Nome(fsm.Estado));

            if (antes == EstadoMU.E0)
                TabelaStatus.Log($"MU {IdMU}: saiu do E0 com pickup F50 {fsm.PickupF50} A, pickup F51 {fsm.PickupF51} A, " +
                    $"dial {fsm.DialF51}, curva {fsm.TipoCurva}");
            else if (antes == EstadoMU.E5)
            {
                // Decisão 13 com o M3: avisa que a MU voltou, o que encerra o alarme TIMEOUT_REDE_WDT no M3
                enviador.EnviarEvento(IdMU, Constantes.EventoMuRestabelecida, $"MU {IdMU} voltou a mandar pacotes");
                TabelaStatus.Log($"MU {IdMU}: pacotes voltaram, E5 → E1 (MU_RESTABELECIDA enviado ao M3)");
            }
        }

        // Instante do Stopwatch em segundos: a unidade que a FSM usa
        private static double Segundos(long timestamp)
        {
            return (double)timestamp / Stopwatch.Frequency;
        }
    }
}
