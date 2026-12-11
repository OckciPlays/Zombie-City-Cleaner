using Unity.Netcode;
using UnityEngine;
using ZombieCityCleaner.Combat;
using ZombieCityCleaner.Loot;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// O peixe cru que cai mal (07/11/2026, a pedido: "comer cru pode fazer mal"; o InventarioJogador.ConsumirRpc sorteia,
    /// <see cref="ChanceDoPeixeCru"/>): no anfitrião, o enjoo tira <see cref="VidaDoEnjoo"/> de vida (do tronco) aos
    /// poucos, em <see cref="SegundosDoEnjoo"/> s, e o dono é avisado. Assado na fogueira (a receita "perto do fogo"), não.
    /// </summary>
    public partial class VidaJogador
    {
        public const float ChanceDoPeixeCru = 0.4f, SegundosDoEnjoo = 45f, VidaDoEnjoo = 12f;

        /// <summary>
        /// A colheita da mata (06/12/2026, o Docs/31-A-Vegetacao-Nova.md): a chance de os cogumelos comestíveis crus caírem
        /// mal e a da amanita, e o enjoo forte dela (a vida e o tempo).
        /// </summary>
        public const float ChanceDoCogumelo = 0.15f, ChanceDaAmanita = 0.8f, VidaDaAmanita = 28f, SegundosDaAmanita = 90f;

        /// <summary>
        /// O teste (o F1 liga): os cogumelos e a amanita sempre caem mal, sem o sorteio. Só vale no anfitrião, onde o
        /// ConsumirRpc sorteia.
        /// </summary>
        public static bool CogumeloSempreFazMal;

        float _enjooFalta, _enjooPerda, _proximoVomito;
        // (06/12/2026) o que o enjoo ainda vai tirar de vida (o ritmo é isso dividido pelo tempo que falta)
        float _enjooVidaFalta;
        int _vomitosFaltam;
        string _causaDoEnjoo = "Passou mal com o peixe cru.";

        /// <summary>Só no anfitrião: o peixe cru caiu mal (um enjoo novo recomeça o tempo).</summary>
        public void EnjoarDoPeixeCru() =>
            Enjoar("O peixe cru caiu mal: enjoo (asse na fogueira da próxima vez)", "Passou mal com o peixe cru.");

        /// <summary>Só no anfitrião: a carne de caça crua caiu mal (a fauna, 12/11/2026; a mesma chance do peixe cru).</summary>
        public void EnjoarDaCarneCrua() =>
            Enjoar("A carne crua caiu mal: enjoo (asse na fogueira da próxima vez)", "Passou mal com a carne crua.");

        void Enjoar(string aviso, string causa) => Enjoar(aviso, causa, VidaDoEnjoo, SegundosDoEnjoo);

        /// <summary>
        /// Só no anfitrião (06/12/2026, a colheita da mata, o Docs/31-A-Vegetacao-Nova.md): o enjoo que tira <paramref name="vida"/>
        /// em <paramref name="segundos"/>. Um enjoo novo nunca alivia o que já está agindo (antes, o peixe cru logo depois da
        /// amanita cortaria o veneno dela pela metade): o que falta perder fica com o maior dos dois, e o tempo também; o
        /// ritmo é o que falta dividido pelo tempo que falta. Os enjoos longos (mais de um minuto) fazem vomitar três vezes.
        /// </summary>
        void Enjoar(string aviso, string causa, float vida, float segundos)
        {
            if (!IsServer || Caido.Value) return;
            // sem enjoo agindo (passou ou caiu), nada sobra do anterior: nem a vida nem os vômitos marcados
            bool agindo = _enjooFalta > 0f;
            if (!agindo)
            {
                _enjooVidaFalta = 0f;
                _vomitosFaltam = 0;
            }
            // a causa da morte é a do enjoo que mais pesa
            if (vida >= _enjooVidaFalta) _causaDoEnjoo = causa;
            _enjooFalta = Mathf.Max(_enjooFalta, segundos);
            _enjooVidaFalta = Mathf.Max(_enjooVidaFalta, vida);
            // (20/11/2026, o som do sfxjar) o enjoo faz vomitar duas vezes: a primeira logo, a outra no meio; o que já estava
            // marcado não fica para mais tarde
            int vomitos = segundos > 60f ? 3 : 2;
            float proximo = Time.time + Random.Range(4f, 8f);
            _proximoVomito = agindo && _vomitosFaltam > 0 ? Mathf.Min(_proximoVomito, proximo) : proximo;
            _vomitosFaltam = Mathf.Max(_vomitosFaltam, vomitos);
            AvisarAoDono(aviso);
        }

        /// <summary>
        /// A chance de os cogumelos caírem mal (06/12/2026, o Docs/31-A-Vegetacao-Nova.md): os comestíveis crus, às vezes
        /// (<see cref="ChanceDoCogumelo"/>); a amanita, quase sempre (<see cref="ChanceDaAmanita"/>); o resto (o mirtilo
        /// também), nunca.
        /// </summary>
        public static float ChanceDeCairMal(Item i) => i == Item.Cogumelos ? ChanceDoCogumelo : i == Item.Amanita ? ChanceDaAmanita : 0f;

        /// <summary>
        /// Só no anfitrião, depois do sorteio do InventarioJogador.ConsumirRpc: os cogumelos crus fazem o enjoo leve (o do
        /// peixe cru); a amanita tira <see cref="VidaDaAmanita"/> de vida em <see cref="SegundosDaAmanita"/> s, abala a
        /// mente (a dor) e faz vomitar três vezes.
        /// </summary>
        public void EnjoarDoCogumelo(Item i)
        {
            if (i == Item.Amanita)
            {
                Enjoar("A amanita era venenosa: o estômago revira e a cabeça gira", "Envenenado pela amanita.", VidaDaAmanita, SegundosDaAmanita);
                AbalarAgora(5f, MotivoDaMente.Dor);
            }
            else if (i == Item.Cogumelos)
                Enjoar("Os cogumelos crus caíram mal: enjoo", "Passou mal com os cogumelos.");
        }

        // no anfitrião, a cada quadro: a vida sai de 1 em 1, até o enjoo passar
        void AtualizarEnjoo(float dt)
        {
            if (_enjooFalta <= 0f) return;
            if (Caido.Value)
            {
                // (06/12/2026, a revisão) caído, o enjoo acaba inteiro: os vômitos marcados e a vida que faltava também (senão o
                // próximo enjoo, depois de levantado, herdaria um _proximoVomito já vencido e vomitaria logo no aviso)
                _enjooFalta = 0f;
                _enjooVidaFalta = 0f;
                _vomitosFaltam = 0;
                return;
            }
            if (_vomitosFaltam > 0 && Time.time >= _proximoVomito)
            {
                _vomitosFaltam--;
                _proximoVomito = Time.time + Random.Range(14f, 22f);
                VomitarRpc();
            }
            // (06/12/2026) o ritmo: o que falta perder pelo tempo que falta (o enjoo de antes era 12 em 45 s, o mesmo de agora)
            float agora = _enjooFalta > dt ? _enjooVidaFalta * dt / _enjooFalta : _enjooVidaFalta;
            _enjooFalta -= dt;
            _enjooVidaFalta = Mathf.Max(0f, _enjooVidaFalta - agora);
            _enjooPerda += agora;
            if (_enjooPerda < 1f) return;
            float d = Mathf.Floor(_enjooPerda);
            _enjooPerda -= d;
            Perder(d, _causaDoEnjoo);
        }

        // (06/12/2026) o teste do F1 não passa de uma partida para a outra (sem o recarregar do domínio, o static ficaria)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarOTesteDoCogumelo() => CogumeloSempreFazMal = false;

        // em todas as máquinas: o vômito gravado (o dono ouve perto, os outros no lugar dele)
        [Rpc(SendTo.Everyone)]
        void VomitarRpc()
        {
            var clip = SonsGravados.Um("Corpo", "vomito_");
            if (clip == null) return;
            if (IsOwner) Efeitos.Som(clip, transform.position + Vector3.up * 1.4f, 0.6f, false);
            else Efeitos.Som(clip, transform.position + Vector3.up * 1.4f, 0.85f, true, 25f);
        }
    }
}
