using Unity.Netcode;
using UnityEngine;

namespace ZombieCityCleaner.Vehicles
{
    /// <summary>
    /// O carro dirigido por um NPC (28/11/2026, a etapa 2 do Docs/26-O-Ataque-dos-Rebeldes.md, a pedido: "Seria interessante
    /// a gente começar a programar aqui os npcs dirigindo já, onde poderíamos fazer uma espécie de perseguição"):
    ///  - <b>o motorista NPC</b> (<see cref="LigarMotoristaNpc"/>, no anfitrião, dono do carro sem jogador no volante): o
    ///    carro aceita os comandos (<see cref="Comandar"/>) como se alguém estivesse no volante, e o motor fica ligado
    ///    sozinho enquanto puder (a vela boa, sem ferver, com gasolina). Quem decide os comandos é o
    ///    <see cref="World.MotoristaNpc"/>. Com ele, o carro nunca fica "parado" longe dos jogadores (Carro.Parado.cs), a não
    ///    ser sem chão embaixo;
    ///  - <b>os lugares dos NPCs</b> (<see cref="_npcNosLugares"/>, um bit por lugar): o NPC sentado (Sobrevivente.Banco.cs)
    ///    ocupa o lugar, e nenhum jogador entra nele; o carro com NPCs não está <see cref="Vazio"/>;
    ///  - <b>o carro dos rebeldes</b> (<see cref="DosRebeldes"/>): a lataria pintada de grafite em todas as máquinas;
    ///  - <b>o atropelamento</b> (29/11/2026, os bugs 189 e 190; Carro.Atropelar): com o NPC no volante, o carro passa pelos
    ///    bichos pequenos e por cima dos painéis de sucata (<see cref="PassarPorCimaDosPaineis"/>) e atropela os zumbis pelo
    ///    motorista NPC (<see cref="NpcNoVolante"/>), menos o Brutamonte e os chefes.
    /// </summary>
    public partial class Carro
    {
        /// <summary>Os lugares com um NPC sentado (o bit 0, o motorista), do anfitrião.</summary>
        readonly NetworkVariable<byte> _npcNosLugares = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        /// <summary>O carro é dos rebeldes (a lataria escura), do anfitrião.</summary>
        readonly NetworkVariable<bool> _dosRebeldes = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        /// <summary>A cor da lataria dos carros dos rebeldes (o grafite fosco).</summary>
        static readonly Color CorDosRebeldes = new Color(0.17f, 0.165f, 0.155f);

        // no anfitrião: um NPC dirige (os comandos vêm do MotoristaNpc)
        bool _motoristaNpc;
        bool _pintado;
        MaterialPropertyBlock _pintura;

        /// <summary>No anfitrião: um NPC está no volante (o carro anda pelos comandos dele).</summary>
        public bool MotoristaNpc => _motoristaNpc;
        /// <summary>O carro é dos rebeldes (em todas as máquinas).</summary>
        public bool DosRebeldes => IsSpawned && _dosRebeldes.Value;

        /// <summary>Tem um NPC sentado no lugar (em todas as máquinas).</summary>
        public bool NpcNoLugar(int lugar) => IsSpawned && lugar >= 0 && lugar < Lugares && (_npcNosLugares.Value & (1 << lugar)) != 0;

        /// <summary>No anfitrião: o NPC sentou (ou levantou) no lugar.</summary>
        public void MarcarNpcNoLugar(int lugar, bool sentado)
        {
            if (!IsServer || !IsSpawned || lugar < 0 || lugar >= Lugares) return;
            int bits = _npcNosLugares.Value;
            bits = sentado ? bits | (1 << lugar) : bits & ~(1 << lugar);
            if (_npcNosLugares.Value != (byte)bits) _npcNosLugares.Value = (byte)bits;
        }

        /// <summary>
        /// (29/11/2026) No anfitrião, com o NPC no volante: o carro passa para outro lugar, já andando para a frente na
        /// velocidade dada (o carro dos rebeldes que ficou para trás, fora da vista de todos: LakewoodNaCena.Perseguicao.cs).
        /// Os NPCs sentados vão junto (eles seguem o assento); os outros não o veem voar até lá.
        /// </summary>
        public void AdiantarComNpc(Vector3 ponto, Quaternion giro, float velocidade)
        {
            if (!IsServer || !IsSpawned || !_motoristaNpc || _corpo == null) return;
            _corpo.position = ponto;
            _corpo.rotation = giro;
            transform.SetPositionAndRotation(ponto, giro);
            var rede = GetComponent<Unity.Netcode.Components.NetworkTransform>();
            if (rede != null && rede.IsSpawned && rede.CanCommitToTransform) rede.Teleport(ponto, giro, transform.localScale);
            if (!_corpo.isKinematic)
            {
                _corpo.linearVelocity = giro * Vector3.forward * Mathf.Max(0f, velocidade);
                _corpo.angularVelocity = Vector3.zero;
            }
        }

        // (29/11/2026, o bug 189) os painéis de sucata no chão (Mundo/Gerador/PaineisDeSucata.cs: a chapa, a porta e a placa, de
        // 8 a 15 cm) têm a caixa sólida da mira; a 80 km/h, a roda e a lataria baixa da perua pegavam nela como num meio-fio, e o
        // tranco jogava o carro na beira da estrada (a rodada 16 do teste: as duas batidas fortes começaram assim). Com o NPC no
        // volante, o carro passa por cima deles (a colisão entre os dois fica ignorada, como a dos bichos pequenos); o carro do
        // jogador continua sentindo o painel
        readonly System.Collections.Generic.HashSet<Collider> _paineisIgnorados = new System.Collections.Generic.HashSet<Collider>();

        // no dono, do Atropelar, com o NPC no volante: os painéis no chão logo à frente (mais longe quanto mais rápido)
        void PassarPorCimaDosPaineis(float v, float adiante)
        {
            var centro = transform.TransformPoint(new Vector3(0f, 0.2f, (v >= 0f ? 1f : -1f) * (1.9f + adiante * 0.5f)));
            var meia = new Vector3(1.2f, 0.3f, 0.9f + adiante * 0.5f);
            int n = Physics.OverlapBoxNonAlloc(centro, meia, _encostados, transform.rotation, 1, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = _encostados[i];
                if (c == null || _paineisIgnorados.Contains(c) || c.GetComponent<World.PainelDeSucata>() == null) continue;
                _paineisIgnorados.Add(c);
                if (_meusColisores == null) _meusColisores = GetComponentsInChildren<Collider>(true);
                foreach (var cc in _meusColisores) if (cc != null) Physics.IgnoreCollision(cc, c, true);
            }
            if (_paineisIgnorados.Count > 512) _paineisIgnorados.Clear();
        }

        World.MotoristaNpc _quemDirige;

        // (29/11/2026, o bug 190) no anfitrião: o NPC no volante (o Sobrevivente do MotoristaNpc), vivo; null sem ele (o robô
        // dos testes dirige sem ninguém)
        Sobreviventes.Sobrevivente NpcNoVolante()
        {
            if (!_motoristaNpc) return null;
            if (_quemDirige == null) _quemDirige = GetComponent<World.MotoristaNpc>();
            var s = _quemDirige != null ? _quemDirige.motorista : null;
            return s != null && s.IsSpawned && !s.Morto ? s : null;
        }

        /// <summary>No anfitrião, antes ou depois do Spawn: o carro dos rebeldes (a lataria escura).</summary>
        public void MarcarDosRebeldes()
        {
            if (IsSpawned && IsServer) _dosRebeldes.Value = true;
        }

        /// <summary>
        /// No anfitrião (dono do carro, sem jogador no volante): um NPC passa a dirigir (ou deixa de dirigir). Ligando, o
        /// motor pega na hora, se puder; desligando, o carro fica freado (o freio de mão) e o motor ligado, como quem sai
        /// sem desligar.
        /// </summary>
        public void LigarMotoristaNpc(bool ligar)
        {
            if (!IsServer || !IsSpawned) return;
            if (ligar && Ocupado(0) && !NpcNoLugar(0)) return;   // (um jogador no volante manda)
            _motoristaNpc = ligar;
            if (!ligar) Comandar(0f, 0f, true);
        }

        // no dono, no Ignicao, com o NPC no volante: o motor ligado enquanto puder (sem a chave nem o mini-game)
        void MotorDoNpc()
        {
            bool pode = Pecas.VelaBoa && !Fervendo && !SemGasolina;
            var e = _estadoLocal;
            _presaNaPartida = false;
            if (pode)
            {
                _anguloDaChave = ChaveLiga;
                if (e != EstadoDoMotor.Ligado) MudarEstado(EstadoDoMotor.Ligado);
            }
            else if (e == EstadoDoMotor.Ligado || e == EstadoDoMotor.SemChave) MudarEstado(EstadoDoMotor.Ignicao);
        }

        // em todas as máquinas (do Update): a lataria dos rebeldes, uma vez
        void PintarDosRebeldes()
        {
            if (_pintado || !_dosRebeldes.Value || carroceria == null) return;
            _pintado = true;
            _pintura ??= new MaterialPropertyBlock();
            carroceria.GetPropertyBlock(_pintura, 0);
            _pintura.SetColor("_BaseColor", CorDosRebeldes);
            _pintura.SetColor("_Color", CorDosRebeldes);
            carroceria.SetPropertyBlock(_pintura, 0);
        }
    }
}
