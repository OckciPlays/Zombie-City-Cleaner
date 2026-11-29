using System.Collections.Generic;
using UnityEngine;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// As conquistas (28/11/2026, a etapa 5 do Docs/25-Os-Peixes.md: "Isso futuramente teria algumas conquistas na steam"). O
    /// jogo ainda não tem a Steam: aqui ficam os nomes e o evento, prontos para ligar. Quando a Steam entrar, basta assinar o
    /// <see cref="AoConquistar"/> e chamar o SteamUserStats.SetAchievement(id) e o StoreStats() com o mesmo nome (os nomes daqui
    /// são os "API Name" que se cadastram no Steamworks).
    /// <para>
    /// Quem decide é o anfitrião (ele confere o peixe e o caderno), e o aviso vai só para a máquina do jogador que conquistou
    /// (InventarioJogador.Pesca.cs, o ConquistaRpc): cada um ganha na conta dele. O evento sai na primeira vez da partida; a
    /// Steam ignora a repetida.
    /// </para>
    /// </summary>
    public static class Conquistas
    {
        // a pesca (o Docs/25: as conquistas da Steam)
        /// <summary>O primeiro peixe.</summary>
        public const string PrimeiroPeixe = "PESCA_PRIMEIRO_PEIXE";
        /// <summary>Os 6 comuns (os peixes, sem os mutantes).</summary>
        public const string TodosOsComuns = "PESCA_TODOS_OS_COMUNS";
        /// <summary>O primeiro lendário (os mutantes lendários contam).</summary>
        public const string PrimeiroLendario = "PESCA_PRIMEIRO_LENDARIO";
        /// <summary>Os 4 lendários de nome (o Fantasma, a Anciã, o Velho e o Gigante).</summary>
        public const string OsQuatroLendarios = "PESCA_OS_4_LENDARIOS";
        /// <summary>Um místico (o Lúcio-Oco, o Guardião ou o Velho Contaminado).</summary>
        public const string UmMistico = "PESCA_UM_MISTICO";
        /// <summary>Um peixe de 20 kg ou mais.</summary>
        public const string PeixeDe20Kg = "PESCA_PEIXE_DE_20_KG";
        /// <summary>Um peixe de cor rara (albino ou escuro).</summary>
        public const string CorRara = "PESCA_COR_RARA";
        /// <summary>O caderno da pesca completo: os 22 peixes e os 8 mutantes.</summary>
        public const string CadernoCompleto = "PESCA_CADERNO_COMPLETO";

        /// <summary>Todas, na ordem (o menu do desenvolvedor e os testes).</summary>
        public static readonly string[] DaPesca =
        {
            PrimeiroPeixe, TodosOsComuns, PrimeiroLendario, OsQuatroLendarios, UmMistico, PeixeDe20Kg, CorRara, CadernoCompleto,
        };

        /// <summary>Nesta máquina: uma conquista saiu (o nome do Steamworks). A Steam liga aqui.</summary>
        public static event System.Action<string> AoConquistar;

        static readonly HashSet<string> _nestaPartida = new HashSet<string>();

        /// <summary>As que já saíram desde que o jogo abriu (os testes).</summary>
        public static IReadOnlyCollection<string> NestaPartida => _nestaPartida;

        /// <summary>Nesta máquina (o dono): a conquista saiu. Só a primeira de cada nome desde que o jogo abriu chama o evento.</summary>
        public static void Conquistar(string id)
        {
            if (string.IsNullOrEmpty(id) || !_nestaPartida.Add(id)) return;
            Debug.Log($"[Conquista] {id}");
            AoConquistar?.Invoke(id);
        }

        /// <summary>Os testes: esquece as que já saíram.</summary>
        public static void Esquecer() => _nestaPartida.Clear();
    }
}
