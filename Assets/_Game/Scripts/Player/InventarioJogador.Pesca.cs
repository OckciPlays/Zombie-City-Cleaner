using Unity.Netcode;
using UnityEngine;
using ZombieCityCleaner.Loot;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// A pesca no anfitrião (06/11/2026, <see cref="PescaJogador"/>): o dono conta o lance, a mordida e a puxada, e manda
    /// o resultado; o anfitrião confere (a vara e a isca na mochila, água funda perto, um peixe a cada 3 s no máximo), gasta
    /// a isca (a Isca fina às vezes poupa: o dono decide), põe o peixe na mochila (sem lugar, aos pés) e dá o XP.
    /// </summary>
    public partial class InventarioJogador
    {
        float _ultimaPesca = -99f;

        /// <summary>
        /// A boia da pesca para todos (07/11/2026): xyz, o ponto dela (puxando, onde o peixe está); w, a fase
        /// (<see cref="PescaJogador.Fase"/>; 0, sem boia). O dono escreve; os outros desenham a linha da vara do corpo até ela
        /// (<see cref="PescaVista"/>).
        /// </summary>
        public readonly NetworkVariable<Vector4> BoiaNaRede = new(Vector4.zero, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        /// <summary>
        /// No dono: o peixe pego (Nada: escapou), se a isca foi gasta, se é a versão mutante e o peso dele (kg; o aviso
        /// mostra). Desde 27/11/2026, os 22 peixes do Docs/25-Os-Peixes.md (<see cref="JeitoDoPeixe"/>); desde 28/11/2026 (a
        /// etapa 3), o item da isca da vara (a minhoca, o milho, a perca-sol viva, as ovas, a colher, as carnes:
        /// <see cref="IscasDaPesca"/>); e a cor rara (a etapa 5: o albino e o escuro, <see cref="PeixeNaMochila.CorRara"/>).
        /// </summary>
        public void PegouOPeixe(Item peixe, bool gastouAIsca, bool mutante = false, float pesoKg = 0f, Item isca = Item.Isca,
                                PeixeNaMochila.CorRara cor = PeixeNaMochila.CorRara.Nenhuma, int especie = 0)
        {
            if (!IsOwner || !IsSpawned) return;
            PescaRpc((byte)peixe, gastouAIsca, mutante, (ushort)Mathf.Clamp(Mathf.RoundToInt(pesoKg * 100f), 0, ushort.MaxValue), (byte)isca, (byte)cor, (byte)Mathf.Clamp(especie, 0, 7));
        }

        [Rpc(SendTo.Server)]
        void PescaRpc(byte peixe, bool gastouAIsca, bool mutante, ushort pesoDag, byte isca, byte cor, byte especie, RpcParams parametros = default)
        {
            if (parametros.Receive.SenderClientId != OwnerClientId) return;
            var item = (Item)peixe;
            var itemDaIsca = (Item)isca;
            bool ehPeixe = JeitoDoPeixe.EhDaVara(item);
            if (item != Item.Nada && !ehPeixe) return;
            if (!IscasDaPesca.EhIsca(itemDaIsca) || !Varas.TemAlguma(this) || Quantos(itemDaIsca) <= 0) return;
            if (Time.time - _ultimaPesca < 3f || !AguaPerto(transform.position)) return;
            _ultimaPesca = Time.time;
            if (gastouAIsca) GastarItem(itemDaIsca, 1);
            if (!ehPeixe) return;
            // (28/11/2026, a etapa 5) o peixe guarda o peso, o tamanho, a versão e a cor rara (PeixeNaMochila); a pilha, só com
            // os iguais
            var ficha = JeitoDoPeixe.De(item, mutante, especie);   // (16/12/2026: o místico novo pela espécie)
            var corRara = (PeixeNaMochila.CorRara)Mathf.Clamp(cor, 0, 2);
            float kg = pesoDag / 100f;
            var faixa = PeixeNaMochila.FaixaPelo(ficha, kg);
            ulong cores = PeixeNaMochila.Cores(pesoDag, faixa, mutante, corRara, especie);
            // (16/12/2026, a pedido do Pedro) sentado no caiaque, o peixe grande vai direto para o compartimento dele
            bool noCompartimento = false;
            if (PeixeNaMochila.Pesado(item, cores))
            {
                var passageiro = GetComponent<PassageiroDoCaiaque>();
                var caiaque = passageiro != null ? passageiro.Caiaque : null;
                noCompartimento = caiaque != null && World.EstantesDoBunker.Instancia != null
                    && World.EstantesDoBunker.Instancia.GuardarNoAnfitriao(caiaque.Compartimento, item, Itens.QuantidadePadrao(item), cores);
            }
            bool cabe = noCompartimento || (Itens.EmPilha(item) ? ReceberEmPilha(item, 1, cores) < 1 : Receber(item, -1, 0, cores));
            if (!cabe) ItensNoMundo.Instancia?.Criar(item, transform.position + transform.forward * 0.6f, transform.eulerAngles.y + 30f, 1, 0, cores);
            // (27/11/2026) o peso e o mutante no aviso; o XP pela raridade. (28/11/2026) a cor rara, o troféu e o recorde também
            bool recorde = AnotarOPeixe(item, mutante, especie, pesoDag, corRara);
            // (16/12/2026) o místico: só 1 de cada espécie por dia no mapa (sai do sorteio de todos até amanhã)
            if (JeitoDoPeixe.UmPorDia(ficha)) World.CicloDoDia.MisticoPego(JeitoDoPeixe.Indice(item, mutante, especie));
            string peso = pesoDag > 0 ? $" ({kg:0.0} kg)" : "";
            string versao = corRara != PeixeNaMochila.CorRara.Nenhuma ? " " + PeixeNaMochila.NomeDa(corRara) : "";
            string extra = (faixa == PeixeNaMochila.Faixa.Trofeu ? " Um troféu!" : "") + (recorde ? " Recorde!" : "");
            bool pesado = PeixeNaMochila.Pesado(item, cores);   // (16/12/2026: nas duas mãos)
            AvisoRpc($"Pescou {NomeDoPeixe(item, mutante, especie)}{versao}{peso}!{extra}"
                     + (noCompartimento ? " Foi para o compartimento do caiaque." : cabe ? (pesado ? " Pesado: vai nas duas mãos." : "") : pesado ? " (as mãos estão ocupadas: ficou aos seus pés)" : " (sem lugar: ficou aos seus pés)"));
            GanharXp(ficha.Xp, "pesca");
        }

        /// <summary>
        /// No anfitrião (28/11/2026, a etapa 4 da pesca): o peixe entra no caderno da pesca (o ProgressoDoPersonagem: quantos e
        /// o recorde de peso); o primeiro de cada um avisa "Anotado no caderno", com a caneta. E as conquistas que esta pescaria
        /// fez sair vão para a máquina do dono (<see cref="Conquistas"/>). Devolve se bateu o recorde (de um peixe já pescado).
        /// </summary>
        bool AnotarOPeixe(Item item, bool mutante, int especie, int dag, PeixeNaMochila.CorRara cor)
        {
            int k = JeitoDoPeixe.Indice(item, mutante, especie);
            if (k < 0) return false;
            var p = Progresso.Value;
            var antes = p;
            bool primeiro = p.Pescados(k) == 0;
            bool recorde = !primeiro && dag > p.Recorde(k);
            p.Pescar(k);
            if (dag > p.Recorde(k)) p.PorRecorde(k, dag);
            Progresso.Value = p;
            var ficha = JeitoDoPeixe.PeloIndice(k);
            if (primeiro) AnotadoNoCadernoRpc($"Anotado no caderno: {NomeDoPeixe(item, mutante, especie)}");
            // as conquistas: as que esta pescaria fez valer (a Steam ignora a repetida; o dono avisa a dele)
            if (!JaPescou(antes)) ConquistaRpc(Conquistas.PrimeiroPeixe);
            if (!TodosOsComuns(antes) && TodosOsComuns(p)) ConquistaRpc(Conquistas.TodosOsComuns);
            if (ficha.raridade == RaridadeDoPeixe.Lendario) ConquistaRpc(Conquistas.PrimeiroLendario);
            if (!OsQuatroLendarios(antes) && OsQuatroLendarios(p)) ConquistaRpc(Conquistas.OsQuatroLendarios);
            if (ficha.raridade == RaridadeDoPeixe.Mistico) ConquistaRpc(Conquistas.UmMistico);
            if (dag >= 2000) ConquistaRpc(Conquistas.PeixeDe20Kg);
            if (cor != PeixeNaMochila.CorRara.Nenhuma) ConquistaRpc(Conquistas.CorRara);
            if (PescadosNoCaderno(antes) < JeitoDoPeixe.Quantos && PescadosNoCaderno(p) >= JeitoDoPeixe.Quantos) ConquistaRpc(Conquistas.CadernoCompleto);
            return recorde;
        }

        /// <summary>
        /// O nome do peixe com o artigo, para os avisos: "a perca-sol", "a perca-sol mutante" e, o mutante de nome próprio,
        /// "o Velho Contaminado" (e não "o Velho da Represa mutante").
        /// </summary>
        public static string NomeDoPeixe(Item item, bool mutante, int especie = 0)
        {
            if (item == Item.PeixeMistico) return JeitoDoPeixe.De(item, false, especie).nome;   // (16/12/2026: "o Abismo")
            if (!mutante) return Itens.NomeComArtigo(item);
            string nome = JeitoDoPeixe.De(item, true).nome;
            return nome.StartsWith("o ") || nome.StartsWith("a ") ? nome : Itens.NomeComArtigo(item) + " mutante";
        }

        /// <summary>Quantos peixes diferentes do caderno (de 30) ele já pescou.</summary>
        public static int PescadosNoCaderno(ProgressoDoPersonagem p)
        {
            int n = 0;
            for (int k = 0; k < JeitoDoPeixe.Quantos; k++) if (p.Pescados(k) > 0) n++;
            return n;
        }

        static bool JaPescou(ProgressoDoPersonagem p) => PescadosNoCaderno(p) > 0;

        static bool TodosOsComuns(ProgressoDoPersonagem p)
        {
            for (int k = 0; k < JeitoDoPeixe.Peixes.Count; k++)
                if (JeitoDoPeixe.Peixes[k].raridade == RaridadeDoPeixe.Comum && p.Pescados(k) == 0) return false;
            return true;
        }

        static bool OsQuatroLendarios(ProgressoDoPersonagem p)
        {
            for (int k = 0; k < JeitoDoPeixe.Peixes.Count; k++)
                if (JeitoDoPeixe.Peixes[k].raridade == RaridadeDoPeixe.Lendario && p.Pescados(k) == 0) return false;
            return true;
        }

        [Rpc(SendTo.Owner)]
        void ConquistaRpc(string id) => Conquistas.Conquistar(id);

        // água funda (pelo menos 0,8 m) a até 22 m: na margem ou no caiaque
        static bool AguaPerto(Vector3 p)
        {
            if (Agua.Fundura(p) >= PescaJogador.FundoMinimo) return true;
            for (float d = 2f; d <= PescaJogador.AlcanceDoLance + 4f; d += 2f)
                for (int k = 0; k < 16; k++)
                {
                    float a = k * Mathf.PI / 8f;
                    var q = p + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * d;
                    if (Agua.Fundura(q) >= PescaJogador.FundoMinimo) return true;
                }
            return false;
        }
    }
}
