using System.Collections.Generic;
using UnityEngine;

namespace ZombieCityCleaner.Zombies
{
    /// <summary>
    /// Os corpos que caem (ragdoll), em todas as máquinas. Cada modelo tem um pool de corpos com física, criados no começo
    /// da partida. O zumbi morto some e um corpo do pool dele cai no lugar; depois de um tempo a física para (o corpo fica
    /// parado no chão), ele afunda devagar (a neblina e o escuro escondem) e volta ao pool. Com todos em uso, o corpo mais
    /// antigo daquele modelo que está fora da tela é reaproveitado (se todos estão na tela, o mais antigo).
    /// </summary>
    public partial class ZombieManager
    {
        [Header("Corpos (ragdoll)")]
        [Tooltip("Corpos de cada modelo, criados no começo da partida.")]
        public int corposPorModelo = 12;
        [Tooltip("Tempo até a física do corpo parar (s): depois ele fica parado no lugar.")]
        public float tempoAteAssentar = 6f;
        [Tooltip("Tempo que o corpo fica no chão antes de afundar e voltar ao pool (s).")]
        public float tempoDoCorpo = 15f;
        [Tooltip("O empurrão do tiro na parte do corpo atingida (N·s).")]
        public float empurraoDoTiro = 30f;
        [Tooltip("A espingarda de perto joga o corpo inteiro: a velocidade para trás e para cima (m/s).")]
        public Vector2 arremesso = new Vector2(4.5f, 2.2f);

        List<CorpoDeZumbi>[] _corpos;

        void PrepararCorpos()
        {
            if (_corpos != null || corpos == null) return;
            var pasta = new GameObject("Corpos").transform;
            _corpos = new List<CorpoDeZumbi>[corpos.Length];
            for (int m = 0; m < corpos.Length; m++)
            {
                _corpos[m] = new List<CorpoDeZumbi>();
                for (int i = 0; i < corposPorModelo; i++)
                {
                    var c = Instantiate(corpos[m], pasta);
                    c.Guardar();
                    _corpos[m].Add(c);
                }
            }
        }

        /// <summary>
        /// Um corpo do modelo deste zumbi cai no lugar dele, com a velocidade dele e o empurrão do tiro. Arremessado (a
        /// espingarda de perto), o corpo inteiro voa para trás.
        /// </summary>
        internal void Cair(Zumbi z, Vector3 velocidade, bool semCabeca, int parte, Vector3 direcao, bool arremessado, byte cortes)
        {
            if (_corpos == null || z.modelo >= _corpos.Length) return;
            var lista = _corpos[z.modelo];
            CorpoDeZumbi livre = null;
            foreach (var c in lista)
                if (!c.emUso)
                {
                    livre = c;
                    break;
                }
            if (livre == null)
            {
                // todos em uso: some o mais antigo, de preferência um que ninguém está vendo aqui (nunca o boneco de um zumbi
                // vivo caindo sem uma perna)
                foreach (var c in lista)
                    if (!c.vivo && !c.pele.isVisible && (livre == null || c.caiuEm < livre.caiuEm)) livre = c;
                if (livre == null)
                    foreach (var c in lista)
                        if (!c.vivo && (livre == null || c.caiuEm < livre.caiuEm)) livre = c;
                if (livre == null) return;
                livre.Guardar();
            }
            // um pouco para cima: o tiro tira o pé do chão, e o corpo não arrasta
            Vector3 empurrao = (direcao.normalized + Vector3.up * 0.15f) * empurraoDoTiro;
            // o jeito de cair (CorpoDeZumbi.Musculos.cs): o arremesso desliga quase na hora; o tiro na cabeça cai de joelhos
            // e depois de peito; o que corria mergulha; os outros seguram um pouco e cedem nos joelhos
            var jeito = z.Desligou ? CorpoDeZumbi.Morte.Desligou
                : arremessado ? CorpoDeZumbi.Morte.Arremesso
                : semCabeca || parte == CorpoDeZumbi.ParteCabeca ? CorpoDeZumbi.Morte.Cabeca
                : new Vector2(velocidade.x, velocidade.z).magnitude > 2.2f ? CorpoDeZumbi.Morte.Correndo
                : CorpoDeZumbi.Morte.Comum;
            if (arremessado) velocidade = direcao.normalized * arremesso.x + Vector3.up * arremesso.y;
            // (29/11/2026, a etapa 3 do Mixamo) a morte animada: o Oco inteiro na morte comum; o Brutamonte em qualquer uma
            // que não o arremesse (o tiro no olho também). O corpo ainda confere se estava de pé e se a queda tem espaço
            bool animar = !arremessado && !z.Desligou && z.Pedra < 0.5f && cortes == 0 && !semCabeca
                          && (z.tipo == TipoDeZumbi.Brutamonte || jeito == CorpoDeZumbi.Morte.Comum);
            livre.Cair(z.raizDoModelo, z.esqueleto, velocidade, semCabeca, parte, empurrao, cortes, z.MaterialDaPele, z.Pedra, false, jeito, animar);
        }

        /// <summary>
        /// Um zumbi vivo cai sem uma perna (Zumbi.Equilibrio.cs): um corpo livre do modelo dele cai no lugar, com a pose de
        /// agora, a velocidade dele e o empurrão para o lado da queda, e volta quando a queda acaba. Sem corpo livre, null
        /// (a queda é só a animação).
        /// </summary>
        internal CorpoDeZumbi CairVivo(Zumbi z, Vector3 velocidade, Vector3 empurrao)
        {
            if (_corpos == null || z.modelo >= _corpos.Length) return null;
            foreach (var c in _corpos[z.modelo])
                if (!c.emUso)
                {
                    c.Cair(z.raizDoModelo, z.esqueleto, velocidade, false, 1, empurrao, z.Cortes, z.MaterialDaPele, 0f, true);
                    return c;
                }
            return null;
        }

        internal void DevolverBoneco(CorpoDeZumbi c) => c.Guardar();

        /// <summary>O zumbi morreu caindo: o boneco dele vira o corpo (o rosto de morto, a cabeça e o empurrão do tiro).</summary>
        internal void MorrerNoBoneco(CorpoDeZumbi c, Zumbi z, bool semCabeca, int parte, Vector3 direcao)
        {
            c.VirarMorto(semCabeca, parte, (direcao.normalized + Vector3.up * 0.15f) * empurraoDoTiro, z.Cortes, z.MaterialDaPele);
        }

        void AtualizarCorpos(float agora, float dt)
        {
            RestosDosCorpos.Atualizar(agora, dt);
            if (_corpos == null) return;
            foreach (var lista in _corpos)
                foreach (var c in lista)
                {
                    if (!c.emUso || c.vivo || c.NoTornado || c.Animando) continue;   // (29/11/2026: tocando a morte, o tempo espera)   // (rodando no tornado, ele espera: CorpoDeZumbi.Tornado.cs)
                    float t = agora - c.caiuEm;
                    if (t > tempoDoCorpo)
                    {
                        // (12/11/2026, a fauna) em vez de afundar, vira o resto parado: os últimos 20 ficam uns minutos, e os
                        // urubus descem neles (RestosDosCorpos.cs)
                        var quadril = c.partes != null && c.partes.Length > 0 && c.partes[0] != null ? c.partes[0].position : c.transform.position;
                        RestosDosCorpos.Criar(c.pele, quadril);
                        c.Guardar();
                    }
                    else if (t > tempoAteAssentar) c.Assentar();
                }
        }

        void GuardarCorpos()
        {
            RestosDosCorpos.Limpar();
            if (_corpos == null) return;
            foreach (var lista in _corpos)
                foreach (var c in lista) c.Guardar();
        }
    }
}
