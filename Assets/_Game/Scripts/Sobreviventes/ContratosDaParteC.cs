using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Mundo;

namespace ZombieCityCleaner.Sobreviventes
{
    // Os contratos da Parte C do Docs/33 (11/12/2026, a Parte C, lote 1: as etapas 1 a 5, as fazendas). Este arquivo é do C1:
    // os outros módulos leem e se inscrevem nos ganchos, sem mudar o que está aqui. Os tipos puros dos lugares e das fazendas
    // ficam no assembly do Mundo (Mundo/Lakewood/LugaresDaParteC.cs e FazendasDaParteC.cs).

    /// <summary>Quando a Parte C vale (os zumbis do lugar, o reforço, a exclusão do povoamento comum, o estado dos lugares).</summary>
    public static class RegrasDaParteC
    {
        /// <summary>
        /// A Parte C liga junto com a B e, na campanha, só depois do ataque dos rebeldes (pela Ordem, nunca por Fase == Livre).
        /// </summary>
        public static bool Ligada
        {
            get
            {
                if (!RegrasDaParteB.Ligada) return false;
                var l = World.MundoDeLakewood.Instancia;
                if (l == null || l.NaSobrevivencia) return true;
                return World.CampanhaDeLakewood.Ordem(l.Fase) > World.CampanhaDeLakewood.Ordem(World.FaseDaCampanha.SobrevivaAoAtaque);
            }
        }

        /// <summary>O porquê, para o F1 e o log: "ligada", "desligada (no Dia 0 / na fuga / antes do ataque / sem a Parte B)".</summary>
        public static string PorQue
        {
            get
            {
                if (Ligada) return "ligada";
                return $"desligada ({Motivo})";
            }
        }

        /// <summary>Só o motivo de estar desligada ("no Dia 0", "na fuga", "antes do ataque", "sem a Parte B"); vazio se ligada.</summary>
        public static string Motivo
        {
            get
            {
                if (Ligada) return "";
                var l = World.MundoDeLakewood.Instancia;
                if (l == null || !l.Pronto) return "sem a Parte B";
                // (11/12/2026, o T1: o Dia 0 e a fuga antes do MundoDoJogo, que fica null no Dia 0: o motivo dizia "sem a Parte B";
                // e a fuga antes do Antes, que vale também nela: a época de antes)
                if (l.NaFuga) return "na fuga";
                if (l.NoDiaZero || l.Antes) return "no Dia 0";
                if (World.MundoDoJogo.Pronto == null) return "sem a Parte B";
                if (RegrasDaParteB.Ligada) return "antes do ataque";
                return "sem a Parte B";
            }
        }
    }

    /// <summary>As faixas dos grupos dos NPCs (o IdentidadeDoSobrevivente.grupo) que a Parte C reserva.</summary>
    public static class GruposDaParteC
    {
        // as faixas de hoje: 1000+i acampamentos, 2000 carros, 3000 militares, 4000 emboscadas, 5000 mata, 6000 recrutados,
        // 64990 rebeldes, 64998 Gus, 64999 Capitão
        public const ushort Pedreira = 7000, Cristian = 7900, BasesAliadas = 8000, Invasores = 9000, FortCrowley = 10000;
        /// <summary>Só o F1 (as ações 8 e 9 da aba Lugares: a calibragem da régua).</summary>
        public const ushort TesteDaRegua = 11000;
    }

    /// <summary>
    /// Os ganchos entre os módulos da Parte C (o molde do GanchosDoRefugio). Quem se inscreve faz no OnEnable (+=) e sai no
    /// OnDisable (-=); quem chama confere null (o ?.Invoke). Todos zeram no SubsystemRegistration (o Play não recarrega o
    /// domínio).
    /// </summary>
    public static class GanchosDaParteC
    {
        /// <summary>
        /// A obra de um lote acabou de entrar na cena (main thread): o índice em TodosOsLotes, o objeto e a obra pronta (com os
        /// PontosDeCaixa e os QueGiram). Chamado pelo LakewoodNaCena.Obras antes de a obra pronta ser solta (C2c). Inscritos: o
        /// C2b (as caixas), o C3 (o rotor), o C2c (a silhueta), o C5 (os bilhetes).
        /// </summary>
        public static System.Action<int, GameObject, ObraPronta> AoMontarAObra;

        /// <summary>A obra saiu da cena (o índice em TodosOsLotes).</summary>
        public static System.Action<int> AoTirarAObra;

        /// <summary>O estado de um lugar mudou no anfitrião (o índice no registro, o antes, o depois).</summary>
        public static System.Action<int, EstadoDoLugar, EstadoDoLugar> AoMudarOEstado;

        /// <summary>
        /// A partida começou (as duas máquinas, no OnNetworkSpawn do SobreviventesDoMundo): cada módulo zera o estado de partida
        /// (a tabela do ciclo de vida, o projeto 5.8). A cena do Lakewood não recarrega entre as partidas.
        /// </summary>
        public static System.Action AoComecarAPartida;

        /// <summary>
        /// As âncoras de NavMesh dos lugares (no mundo: o centro e o raio do chão pronto), escritas pelo C2a, lidas pelo C2c para
        /// as obras dos lugares montarem antes de o jogador chegar. Só no anfitrião.
        /// </summary>
        public static readonly List<(Vector3 centro, float raio)> AncorasDosLugares = new List<(Vector3, float)>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarAoComecar()
        {
            AoMontarAObra = null;
            AoTirarAObra = null;
            AoMudarOEstado = null;
            AoComecarAPartida = null;
            AncorasDosLugares.Clear();
        }
    }
}
