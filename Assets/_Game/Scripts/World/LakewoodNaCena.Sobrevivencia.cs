using UnityEngine;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Network;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// A sobrevivência na cena (10/12/2026, a etapa 2 do Docs/32-Os-Dois-Modos-e-o-Mapa.md): sem a campanha, o anfitrião tira
    /// o Capitão, o Gus e o ataque dos rebeldes, mantém o portão, a portinhola e a porta da casinha do bunker fechados
    /// (trancados por dentro: <see cref="PortaDoBunkerDoMundo"/>), e manda quem chega sem um lugar neste mundo escolher a região
    /// (<see cref="MundoDeLakewood.VigiarOsQueChegam"/>). Em todas as cópias, os pontos de nascimento saem da sala de operações
    /// para o pátio, na frente do portão: são a volta de quem cai para fora do mapa.
    /// </summary>
    public partial class LakewoodNaCena
    {
        bool _nascimentosDaSobrevivencia;

        /// <summary>As portas do bunker que dão para fora: na sobrevivência, trancadas por dentro.</summary>
        public static bool TrancadaNaSobrevivencia(int porta) =>
            MundoDeLakewood.Sobrevivencia && (porta == BunkerDoMundo.Portao || porta == BunkerDoMundo.Portinhola || porta == BunkerDoMundo.PortaDaCasinha);

        // em todas as cópias: os nascimentos do modo (na sobrevivência, no pátio; na campanha, os da sala de operações)
        void NascimentosDoModo(MundoDeLakewood m)
        {
            bool sobrevivencia = m.NaSobrevivencia && !_antes;
            if (sobrevivencia == _nascimentosDaSobrevivencia) return;
            var b = Chao != null ? Chao.Bunker : null;
            if (b == null || _nascimentosNoBunker == null) return;
            _nascimentosDaSobrevivencia = sobrevivencia;
            if (!sobrevivencia)
            {
                PontosDeNascimento.Definir(_nascimentosNoBunker, _girosNoBunker);
                return;
            }
            int n = _nascimentosNoBunker.Length;
            var pontos = new Vector3[n];
            var giros = new float[n];
            var longe = b.NoMapa(PlantaDeBunker.PortaoX0 + PlantaDeBunker.PortaoLargura * 0.5f, PlantaDeBunker.Z0 - 40f);
            for (int i = 0; i < n; i++)
            {
                var noMapa = b.NoMapa(PlantaDeBunker.PortaoX0 + PlantaDeBunker.PortaoLargura * 0.5f + (i - (n - 1) * 0.5f) * 1.6f, PlantaDeBunker.Z0 - 9f);
                pontos[i] = OrigemDeLakewood.NoMundo(new Vector3(noMapa.x, b.Altura + 0.05f, noMapa.y));
                var fora = OrigemDeLakewood.NoMundo(new Vector3(longe.x, b.Altura, longe.y)) - pontos[i];
                giros[i] = Mathf.Atan2(fora.x, fora.z) * Mathf.Rad2Deg;
            }
            PontosDeNascimento.Definir(pontos, giros);
            Debug.Log("[Lakewood] A sobrevivência: os nascimentos no pátio do bunker, na frente do portão trancado.");
        }

        // no anfitrião, a cada quadro da sobrevivência
        void AcompanharASobrevivencia(MundoDeLakewood m)
        {
            // a campanha fora: o Capitão e o Gus saem (o F1 que troca o modo no meio da partida), e o ataque também
            if (_capitao != null)
            {
                if (_capitao.IsSpawned) _capitao.NetworkObject.Despawn(true);
                _capitao = null;
                Debug.Log("[Lakewood] A sobrevivência: sem o Capitão no pátio.");
            }
            PorOGus(false);
            if (_ataqueMontado || _rebeldes != null || _carrosDosRebeldes.Count > 0 || _armadilhasDoAtaque.Count > 0) LimparOAtaque();
            // o bunker trancado por dentro: as portas de fora fechadas
            var b = _bunker;
            if (b != null && b.IsSpawned)
                for (int porta = 0; porta <= BunkerDoMundo.CamaraFria; porta++)
                    if (TrancadaNaSobrevivencia(porta) && b.Aberta(porta)) b.PorAPorta(porta, false);
            m.VigiarOsQueChegam();
            AcompanharOsVeiculosDoMapa();
        }
    }
}
