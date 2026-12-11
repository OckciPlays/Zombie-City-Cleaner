using Unity.Netcode;
using UnityEngine;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// (10/12/2026, a Parte B do Docs/32) As três listas de rede da Parte B, no objeto Mundo (o SobreviventesDoMundo já está
    /// na cena e na rede; nenhum NetworkBehaviour novo entra por AddComponent): os acampamentos da mata (M5), os candidatos do
    /// convite (M6) e as fichas dos recrutados (M6 cria, M8 cuida). Criadas no Awake, limpas no OnNetworkSpawn do anfitrião;
    /// só o anfitrião escreve, todos leem. Aqui também o save (o Salvamento chama, só no anfitrião), a resposta da conversa
    /// (do anfitrião para quem perguntou) e os métodos parciais que os outros módulos implementam nos seus arquivos.
    /// </summary>
    public partial class SobreviventesDoMundo
    {
        NetworkList<AcampamentoDaMata> _mata;
        NetworkList<CandidatoNaRede> _candidatos;
        NetworkList<FichaNaRede> _fichas;

        internal NetworkList<AcampamentoDaMata> ListaDaMata => _mata;
        internal NetworkList<CandidatoNaRede> Candidatos => _candidatos;
        internal NetworkList<FichaNaRede> Fichas => _fichas;

        void CriarAsListasDaParteB()
        {
            // antes do spawn (o NGO junta as variáveis de rede ao spawnar): nunca depois
            _mata = new NetworkList<AcampamentoDaMata>();
            _candidatos = new NetworkList<CandidatoNaRede>();
            _fichas = new NetworkList<FichaNaRede>();
            PorAMata();      // M5: AddComponent<AcampamentosDaMata> (se não houver)
            PorORefugio();   // M6: AddComponent<RefugioDoMundo> (se não houver)
        }

        // só no anfitrião (o OnNetworkSpawn confere): cada partida começa vazia, o save entra depois pelo RestaurarAParteB
        void ZerarAsListasDaParteB()
        {
            _mata?.Clear();
            _candidatos?.Clear();
            _fichas?.Clear();
        }

        /// <summary>O GrupoDeSobreviventes.Hostil da mata (em qualquer máquina).</summary>
        internal static bool MataHostil(int a)
        {
            var s = Instancia;
            return s != null && s._mata != null && a >= 0 && a < s._mata.Count && s._mata[a].estado == (byte)EstadoDaMata.Hostis;
        }

        internal static EstadoDaMata EstadoDaMataDe(int a)
        {
            var s = Instancia;
            return s != null && s._mata != null && a >= 0 && a < s._mata.Count ? (EstadoDaMata)s._mata[a].estado : EstadoDaMata.Vazio;
        }

        // o save (o Salvamento chama, só no anfitrião). A ordem de restaurar importa: a mata (os saidos já no acampamento), os
        // candidatos (e o lugar do refúgio), os recrutados
        // (10/12/2026, a revisão integrada da rede e do save) cada parte num try: um erro da Parte B não pode derrubar o save
        // inteiro (o Salvar parava no meio e o mundo não era gravado) nem o resto do Restaurar (as mochilas, os carros, os
        // veículos vêm depois desta chamada no Salvamento)
        public void CopiarAParteB(Salvar.MundoSalvo m)
        {
            if (m == null) return;
            try { CopiarAMata(m); } catch (System.Exception e) { Debug.LogException(e); }
            try { CopiarOsCandidatos(m); } catch (System.Exception e) { Debug.LogException(e); }
            try { CopiarOsRecrutados(m); } catch (System.Exception e) { Debug.LogException(e); }
        }

        public void RestaurarAParteB(Salvar.MundoSalvo m)
        {
            if (m == null) return;
            try { RestaurarAMata(m); } catch (System.Exception e) { Debug.LogException(e); }
            try { RestaurarOsCandidatos(m); } catch (System.Exception e) { Debug.LogException(e); }
            try { RestaurarOsRecrutados(m); } catch (System.Exception e) { Debug.LogException(e); }
        }

        partial void PorAMata();
        partial void PorORefugio();
        partial void CopiarAMata(Salvar.MundoSalvo m);
        partial void RestaurarAMata(Salvar.MundoSalvo m);
        partial void CopiarOsCandidatos(Salvar.MundoSalvo m);
        partial void RestaurarOsCandidatos(Salvar.MundoSalvo m);
        partial void CopiarOsRecrutados(Salvar.MundoSalvo m);
        partial void RestaurarOsRecrutados(Salvar.MundoSalvo m);

        /// <summary>A resposta do anfitrião a quem pediu algo na conversa (só para ele).</summary>
        internal void Responder(ulong cliente, string fala)
        {
            if (!IsServer || !IsSpawned || string.IsNullOrEmpty(fala)) return;
            if (NetworkManager == null || !NetworkManager.ConnectedClients.ContainsKey(cliente)) return;   // saiu no meio
            RespostaDaConversaRpc(fala, RpcTarget.Single(cliente, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void RespostaDaConversaRpc(string fala, RpcParams parametros = default) => DiaZero.TelaDeConversa.Responder(fala);
    }
}
