using Unity.Netcode;
using UnityEngine;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// A morte do jogador animada (29/11/2026, a etapa 3 do plano do Mixamo): antes o corpo tombava duro, 90° para trás. Agora,
    /// morto (não no desmaio nem no sono, que deitam como antes), ele toca a morte do Mixamo pelo lado do golpe que matou
    /// (<see cref="MorteDoCorpo"/>) e fica na última pose até renascer. O golpe vai pela rede no
    /// <see cref="GolpeQueMatou"/> (o rumo do empurrão); sem golpe (a fome, a sede, a infecção), cai para a frente. Sem espaço
    /// para cair (uma parede, um carro), ou sem os clipes, tomba como antes.
    /// </summary>
    public partial class VidaJogador
    {
        /// <summary>O rumo do empurrão do golpe que matou (graus, no mundo), ou -1 sem golpe. Escrito pelo anfitrião ao cair.</summary>
        public readonly NetworkVariable<short> GolpeQueMatou = new(-1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        Vector3 _golpeDe;
        bool _girouOCorpo;

        /// <summary>No anfitrião, ao cair: o golpe que matou (o último, se foi agora há pouco).</summary>
        void MarcarOGolpeQueMatou()
        {
            short rumo = -1;
            if (Time.time - _ultimoGolpe < 0.25f)
            {
                Vector3 d = transform.position - _golpeDe;
                d.y = 0f;
                if (d.sqrMagnitude > 0.0001f) rumo = (short)Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 360f));
            }
            GolpeQueMatou.Value = rumo;
        }

        /// <summary>
        /// Em todas as máquinas, quando o corpo deita ou levanta: morto, a morte animada (true se tocou); de pé de novo, para
        /// ela (true se estava tocando).
        /// </summary>
        bool DeitarMorto(bool caido)
        {
            var morte = MorteDoCorpo.De(_rede.animadorCorpo);
            if (morte == null) return false;
            if (!caido)
            {
                if (!morte.Ativa) return false;
                morte.Parar();
                return true;
            }
            if (!Caido.Value) return false;   // (o desmaio e o sono deitam como antes)
            Vector3 empurrao = GolpeQueMatou.Value >= 0 ? Quaternion.Euler(0f, GolpeQueMatou.Value, 0f) * Vector3.forward : Vector3.zero;
            return morte.Tocar(MorteDoCorpo.LadoDoGolpe(_rede.animadorCorpo.transform, empurrao), true);
        }
    }
}
