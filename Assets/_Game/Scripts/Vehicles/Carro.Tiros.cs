using UnityEngine;

namespace ZombieCityCleaner.Vehicles
{
    /// <summary>
    /// O tiro e o carro com gente dentro (28/11/2026, a etapa 3 do Docs/26-O-Ataque-dos-Rebeldes.md: "também vão atirar na
    /// gente"; antes, quem estava dentro de um carro não era visto nem acertado pelos NPCs, o bug 162):
    ///  - <b>a janela</b> (<see cref="NaJanela"/>): da altura do quadril do motorista mais 35 cm para cima, a cabine é o vidro
    ///    (a perua a 0,93 m, a caminhonete a 1,35 m); embaixo, a porta e a lataria seguram a bala;
    ///  - <b>o vidro só deixa passar no carro com gente dentro</b> (um jogador sentado ou um NPC): o carro vazio continua
    ///    sendo a proteção de antes para quem se esconde atrás dele;
    ///  - <b>a visão</b> (<see cref="LinhaLivre"/>): quem olha para alguém dentro do carro o vê pela janela do carro dele, e
    ///    o próprio carro de quem olha (o rebelde sentado) não tapa.
    /// </summary>
    public partial class Carro
    {
        float _alturaDaJanela = -1f;
        static readonly RaycastHit[] _linha = new RaycastHit[16];

        /// <summary>A altura (no espaço do carro) de onde começa o vidro: o quadril do motorista mais 35 cm.</summary>
        public float AlturaDaJanela
        {
            get
            {
                if (_alturaDaJanela < 0f)
                    _alturaDaJanela = assentos != null && assentos.Length > 0 && assentos[0] != null
                        ? transform.InverseTransformPoint(assentos[0].position).y + 0.35f : 0.95f;
                return _alturaDaJanela;
            }
        }

        /// <summary>O ponto (no mundo, na superfície do carro) é do vidro da cabine (e não da porta ou da lataria)?</summary>
        public bool NaJanela(Vector3 ponto) => transform.InverseTransformPoint(ponto).y >= AlturaDaJanela - 0.02f;

        /// <summary>A bala que pega no vidro deste carro passa (tem gente dentro, e o ponto é da janela)?</summary>
        public bool VidroDeixaPassar(Vector3 ponto) => !Vazio && NaJanela(ponto);

        /// <summary>O carro do colisor (o corpo dele), ou null.</summary>
        public static Carro DoColisor(Collider c)
        {
            var rb = c != null ? c.attachedRigidbody : null;
            return rb != null ? rb.GetComponent<Carro>() : null;
        }

        /// <summary>
        /// A linha de 'de' até 'ate' está livre na máscara? O <paramref name="proprio"/> (o carro de quem olha) não tapa, e o
        /// <paramref name="doAlvo"/> (o carro de quem é olhado) só tapa pela porta e pela lataria (o vidro deixa ver).
        /// </summary>
        public static bool LinhaLivre(Vector3 de, Vector3 ate, int mascara, Carro proprio, Carro doAlvo)
        {
            var dir = ate - de;
            float dist = dir.magnitude;
            if (dist < 0.01f) return true;
            dir /= dist;
            int n = Physics.RaycastNonAlloc(de, dir, _linha, dist, mascara, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var h = _linha[i];
                var c = DoColisor(h.collider);
                if (c != null && (c == proprio || (c == doAlvo && c.NaJanela(h.point)))) continue;
                return false;
            }
            return true;
        }

        /// <summary>
        /// No anfitrião: uma bala de um NPC pegou esta roda (o furo de bala, com remendo, como o do jogador; os outros ouvem o
        /// estouro e o ar).
        /// </summary>
        public void FurarPeloTiro(int roda)
        {
            if (!IsServer || !IsSpawned || !PneuBomNaRoda(roda)) return;
            var p = _pneus.Value;
            p[roda] = 5;
            _pneus.Value = p;
            PararDeMurchar(roda);
            FurouRpc((byte)roda);
        }

        /// <summary>Quantos pneus estão furados (ou sem a roda) agora.</summary>
        public int PneusRuinsAgora
        {
            get
            {
                int n = 0;
                var p = Pneus;
                for (int i = 0; i < PneusDoCarro.Quantas; i++) if (!p.Tem(i) || p.Furado(i)) n++;
                return n;
            }
        }

        /// <summary>Onde mirar para pegar o pneu da roda (o meio do modelo dela, que gira e vira).</summary>
        public Vector3 MiraNaRoda(int roda) =>
            rodasVisuais != null && roda >= 0 && roda < rodasVisuais.Length && rodasVisuais[roda] != null ? rodasVisuais[roda].position : CentroDaRoda(roda);
    }
}
