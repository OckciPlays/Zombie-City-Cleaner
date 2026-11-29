using System.Collections.Generic;
using UnityEngine;
using A = ZombieCityCleaner.Player.ArmadilhasDoJogador;

namespace ZombieCityCleaner.Loot
{
    /// <summary>
    /// As armadilhas montadas sem o kit da mochila, no anfitrião (28/11/2026, a etapa 3 do Docs/26-O-Ataque-dos-Rebeldes.md:
    /// a emboscada dos rebeldes no caminho do bunker e os pregos jogados na pista, World/LakewoodNaCena.Emboscada.cs). No jogo,
    /// o jogador monta o alarme, o tapete e as estacas pelo kit (o <c>MontarRpc</c>, com ele a até 5 m, no chão dele e com o
    /// <see cref="Cabe"/>); estas são postas direto num ponto. O resto é o do jogo: montadas, elas tocam, ferem, seguram e
    /// queimam sozinhas (Loot/ConstrucoesNoMundo.Armadilhas.cs, .CercaDeFogo.cs e .TiroNaCerca.cs).
    /// </summary>
    public partial class ConstrucoesNoMundo
    {
        /// <summary>
        /// Uma armadilha montada no ponto (o chão embaixo dele), virada para o giro, sem o kit: o valor é o de um kit novo no
        /// nível do Armadilheiro dado (os toques, os usos, a vida; a cerca, apagada). Com a Fortaleza, as estacas ficam com a
        /// vida em dobro e o bit dela (como as de quem tem o nó). Devolve o id (0: fora do anfitrião ou não é armadilha).
        /// </summary>
        internal ushort MontarArmadilhaSemKit(Item tipo, Vector3 ponto, float giro, ulong dono, int nivel, bool fortaleza)
        {
            if (!IsServer || !IsSpawned || !Itens.EhArmadilha(tipo)) return 0;
            if (Physics.Raycast(ponto + Vector3.up * 1.5f, Vector3.down, out var chao, 4f, 1, QueryTriggerInteraction.Ignore)) ponto = chao.point;
            nivel = Mathf.Clamp(nivel, 0, 2);
            bool comFortaleza = fortaleza && tipo == Item.Estacas;
            float valor = ValorDaArmadilha(tipo, 0, nivel);
            if (comFortaleza) valor *= A.FatorDaFortaleza;
            ushort id = _proximoId++;
            _lista.Add(new Construcao
            {
                id = id, tipo = tipo, pos = ponto, giro = giro, valor = valor, dono = dono, nivel = (byte)nivel,
                extra = comFortaleza ? BitFortaleza : (byte)0,
            });
            return id;
        }

        /// <summary>No anfitrião: tira da rua as armadilhas pelos ids (as que ainda estão lá). Quantas saíram.</summary>
        internal int TirarArmadilhas(IList<ushort> ids)
        {
            if (!IsServer || !IsSpawned || ids == null || ids.Count == 0) return 0;
            int n = 0;
            for (int k = _lista.Count - 1; k >= 0; k--)
            {
                if (!ids.Contains(_lista[k].id)) continue;
                _lista.RemoveAt(k);
                n++;
            }
            return n;
        }
    }
}
