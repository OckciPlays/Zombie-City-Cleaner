using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Combat;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.Vehicles
{
    /// <summary>
    /// A porta de um lugar do carro. O colisor (um gatilho do lado de fora da porta fechada) é o que a mira procura:
    /// "[E] Dirigir" na do motorista, "[E] Entrar no carro" nas outras. A folha (a malha da porta, com a origem na
    /// dobradiça) abre, espera a pessoa entrar ou sair e bate (<see cref="Ciclo"/>, tocado pelo carro em cada máquina
    /// quando o lugar muda).
    /// </summary>
    public class PortaDoCarro : Interagivel
    {
        public Carro carro;
        public int lugar;
        [Tooltip("A malha da porta (a origem na dobradiça).")]
        public Transform folha;
        [Tooltip("-1 na esquerda, +1 na direita: para que lado ela abre.")]
        public int lado = -1;
        [Tooltip("Quanto ela abre (graus).")]
        public float abertura = 62f;
        [Tooltip("A subida da caçamba (a caminhonete, 15/11/2026): sem folha, \"[E] Subir na caçamba\".")]
        public bool cacamba;

        Quaternion _repouso;
        float _tempo = -1f;
        bool _bateu = true;

        void Awake()
        {
            if (folha != null) _repouso = folha.localRotation;
        }

        /// <summary>Abre, fica aberta enquanto a pessoa entra ou sai e bate.</summary>
        public void Ciclo()
        {
            if (folha == null) return;   // a moto não tem porta: quem sobe monta direto
            // se ela já estava aberta (alguém entrou logo depois de outro sair), não estala de novo
            if (_tempo < 0f || _tempo > Carro.FecharEm) Efeitos.Som(SomDoCarro.PortaAbrir, folha.position, 0.7f, true, 20f);
            _tempo = _tempo >= 0f && _tempo <= Carro.FecharEm ? Mathf.Min(_tempo, Carro.AbrirPorta) : 0f;
            _bateu = false;
        }

        void Update()
        {
            if (_tempo < 0f || folha == null) return;
            _tempo += Time.deltaTime;
            float aberta;
            if (_tempo < Carro.AbrirPorta)
            {
                float t = _tempo / Carro.AbrirPorta;
                aberta = 1f - (1f - t) * (1f - t);   // começa rápido e chega devagar
            }
            else if (_tempo < Carro.FecharEm) aberta = 1f;
            else if (_tempo < Carro.FecharEm + Carro.FecharPorta)
            {
                float t = (_tempo - Carro.FecharEm) / Carro.FecharPorta;
                aberta = 1f - t * t;   // ganha velocidade até bater
            }
            else
            {
                aberta = 0f;
                _tempo = -1f;
                if (!_bateu)
                {
                    _bateu = true;
                    Efeitos.Som(SomDoCarro.PortaFechar, folha.position, 0.9f, true, 30f);
                }
            }
            folha.localRotation = _repouso * Quaternion.Euler(0f, -lado * abertura * aberta, 0f);
        }

        [Tooltip("O lugar de trás que esta porta também serve (no carro de 2 portas: o banco de trás do mesmo lado), usado " +
                 "quando o da frente está ocupado. -1: nenhum.")]
        public int lugarDeTras = -1;

        // o lugar que o E pede: o desta porta; ocupado, o de trás que ela também serve (no cupê, a mira na porta comprida
        // ia ora para o volante, ora para o banco de trás, a pedido em 29/10/2026). -1: nenhum livre
        int LugarLivre()
        {
            if (lugar >= carro.lugaresUsados) return -1;
            if (!carro.Ocupado(lugar)) return lugar;
            return lugarDeTras >= 0 && lugarDeTras < carro.lugaresUsados && !carro.Ocupado(lugarDeTras) ? lugarDeTras : -1;
        }

        public override string Dica(ArmaJogador quem)
        {
            if (carro == null || !carro.IsSpawned || carro.Velocidade > Carro.VelocidadeParaEntrar) return null;
            int livre = LugarLivre();
            if (livre < 0) return null;
            var p = quem.GetComponent<PassageiroDoCarro>();
            if (p != null && p.Sentado) return null;
            if (carro.MacacoNaRoda >= 0) return "Tire o macaco para entrar no carro";
            if (quem.Inventario != null && quem.Inventario.MaosCheias)
                return carro.moto ? $"Largue {quem.Inventario.OQueCarrega} (G) para subir na moto" : cacamba ? $"Largue {quem.Inventario.OQueCarrega} (G) para subir na caçamba"
                    : $"Largue {quem.Inventario.OQueCarrega} (G) para entrar no carro";
            if (cacamba) return "[E] Subir na caçamba";
            // a moto (06/11/2026): o mesmo gatilho serve o piloto e, com ele ocupado, a garupa
            if (carro.moto) return livre == 0 ? "[E] Pilotar a moto" : "[E] Subir na garupa";
            return livre == 0 ? "[E] Dirigir" : livre == lugarDeTras ? "[E] Entrar no banco de trás" : "[E] Entrar no carro";
        }

        public override void Usar(ArmaJogador quem)
        {
            if (carro == null || !carro.IsSpawned || carro.MacacoNaRoda >= 0 || (quem.Inventario != null && quem.Inventario.MaosCheias)) return;
            int livre = LugarLivre();
            if (livre >= 0) carro.PedirEntrar(livre);
        }

        // ------------------------------------------------------------------ a lista do E (04/12/2026, a etapa 2 do Docs/28)

        // o anfitrião aceita quem está a até 3,5 m da porta do lugar pedido (Carro.EntrarRpc)
        const float Alcance = 3.3f;

        /// <summary>
        /// Cada lugar livre do carro que dá para pedir daqui, na ordem dos bancos ("Dirigir", "Entrar no banco do passageiro",
        /// "Entrar no banco de trás", "Subir na caçamba"); cada opção é da porta do lugar dela (a bolinha fica nela), e a escolha
        /// começa na porta da mira.
        /// </summary>
        public override void Opcoes(ArmaJogador quem, List<OpcaoDoE> lista)
        {
            if (carro == null || !carro.IsSpawned || carro.Velocidade > Carro.VelocidadeParaEntrar || carro.portas == null) return;
            var sentado = quem.GetComponent<PassageiroDoCarro>();
            if (sentado != null && sentado.Sentado) return;
            if (carro.MacacoNaRoda >= 0 || (quem.Inventario != null && quem.Inventario.MaosCheias))
            {
                // o porquê (sem a tecla), como antes
                string d = Dica(quem);
                if (d != null) lista.Add(new OpcaoDoE { texto = d, pronto = true, dono = this, id = -1 });
                return;
            }
            Vector3 pes = quem.transform.position;
            // a moto: o mesmo gatilho serve o piloto e a garupa
            if (carro.moto)
            {
                int l = LugarLivre();
                if (l >= 0) lista.Add(new OpcaoDoE { texto = l == 0 ? "Pilotar a moto" : "Subir na garupa", dono = this, id = l });
                return;
            }
            int n = Mathf.Min(Carro.Lugares, Mathf.Min(carro.lugaresUsados, carro.portas.Length));
            int livresAtras = 0;
            for (int l = 2; l < n; l++)
                if (!carro.NaCacamba(l) && !carro.Ocupado(l)) livresAtras++;
            bool subir = false;
            for (int l = 0; l < n; l++)
            {
                var porta = carro.portas[l];
                if (porta == null) continue;
                if (carro.NaCacamba(l))
                {
                    // a caçamba é uma opção só: pela subida mais perto, no lugar livre dela (o dela ou o do outro lado)
                    if (subir) continue;
                    subir = true;
                    var s = SubidaMaisPerto(pes);
                    int ls = s != null ? s.LugarLivre() : -1;
                    if (ls < 0 || ls >= carro.portas.Length || carro.portas[ls] == null
                        || Vector3.Distance(pes, carro.portas[ls].transform.position) > Alcance) continue;
                    lista.Add(new OpcaoDoE { texto = "Subir na caçamba", dono = s, id = ls });
                    continue;
                }
                if (carro.Ocupado(l) || Vector3.Distance(pes, porta.transform.position) > Alcance) continue;
                string texto = l == 0 ? "Dirigir" : l == 1 ? "Entrar no banco do passageiro"
                    : "Entrar no banco de trás" + (livresAtras > 1 ? (porta.lado < 0 ? ", à esquerda" : ", à direita") : "");
                lista.Add(new OpcaoDoE { texto = texto, dono = porta, id = l });
            }
        }

        // a subida da caçamba mais perto dos pés de quem pede (pelo gatilho dela: na caminhonete, o objeto das portas fica no
        // meio do carro, e só o colisor está no lugar da porta)
        PortaDoCarro SubidaMaisPerto(Vector3 pes)
        {
            PortaDoCarro achada = null;
            float menor = float.MaxValue;
            foreach (var p in carro.portas)
            {
                if (p == null || !p.cacamba) continue;
                float d = (p.Ancora - pes).sqrMagnitude;
                if (d < menor) { menor = d; achada = p; }
            }
            return achada;
        }

        /// <summary>O E no lugar 'id' (o anfitrião confere tudo de novo: livre, perto, parado).</summary>
        public override void UsarOpcao(ArmaJogador quem, int id)
        {
            if (id < 0 || carro == null || !carro.IsSpawned || carro.MacacoNaRoda >= 0 || (quem.Inventario != null && quem.Inventario.MaosCheias)) return;
            if (id < Mathf.Min(Carro.Lugares, carro.lugaresUsados) && !carro.Ocupado(id)) carro.PedirEntrar(id);
        }

        // as portas do carro são uma bolinha só (no meio delas); mirando, cada porta ganha a sua
        public override Object Grupo => carro != null ? carro : this;
    }
}
