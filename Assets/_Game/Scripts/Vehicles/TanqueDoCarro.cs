using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.Vehicles
{
    /// <summary>
    /// A tampa do tanque do carro (01/11/2026, a pedido: a gasolina e o galão): um gatilho do lado de fora da lataria, o
    /// que a mira procura (o Carro o cria no Awake, em <see cref="Carro.tampaDoTanque"/>). Mostra quanto há no tanque; com
    /// um galão com gasolina na mochila, E despeja o que couber (o galão mais cheio primeiro).
    /// Desde 04/12/2026 (a etapa 2 do Docs/28), na lista do E: "Abastecer com o galão (n L)" e, embaixo, quanto há no tanque
    /// (antes, tudo numa linha só, com "·").
    /// </summary>
    public class TanqueDoCarro : Interagivel
    {
        public Carro carro;

        // ------------------------------------------------------------------ a lista do E (04/12/2026, a etapa 2 do Docs/28)

        public const int Abastecer = 0;

        string _dicaDe, _dica;
        // os textos, guardados enquanto os litros não mudam (a lista é feita a cada quadro)
        float _gasolinaDe = -1f, _tanqueDe = -1f, _galaoDe = -1f;
        string _noTanque, _cheio, _abastecer;

        // a primeira linha, no jeito de antes (a mira e as bolinhas só perguntam se há o que fazer)
        public override string Dica(ArmaJogador quem) => PrimeiraDaLista.Dica(this, quem, ref _dicaDe, ref _dica);

        /// <summary>
        /// Com um galão com gasolina: "Abastecer com o galão (n L)" e, embaixo, quanto há no tanque. Sem ele, quanto há e o que
        /// falta; com o tanque cheio, só isso.
        /// </summary>
        public override void Opcoes(ArmaJogador quem, List<OpcaoDoE> lista)
        {
            if (!Pode(quem)) return;
            Textos();
            if (!AcharGalao(quem.Inventario, out _, out float litros))
            {
                lista.Add(Linha(_noTanque));
                lista.Add(Linha("Para abastecer, é preciso um galão com gasolina"));
                return;
            }
            if (carro.Gasolina >= carro.Tanque - 0.05f)
            {
                lista.Add(Linha(_cheio));
                return;
            }
            if (litros != _galaoDe)
            {
                _galaoDe = litros;
                _abastecer = $"Abastecer com o galão ({Litros(litros)} L)";
            }
            lista.Add(new OpcaoDoE { texto = _abastecer, dono = this, id = Abastecer });
            lista.Add(Linha(_noTanque));
        }

        // uma linha que só mostra (sem tecla, e o E não faz nada)
        OpcaoDoE Linha(string texto) => new OpcaoDoE { texto = texto, pronto = true, dono = this, id = -1 };

        void Textos()
        {
            float g = carro.Gasolina, t = carro.Tanque;
            if (g == _gasolinaDe && t == _tanqueDe && _noTanque != null) return;
            _gasolinaDe = g;
            _tanqueDe = t;
            _noTanque = $"Gasolina no tanque: {Litros(g)} de {t:0} L";
            _cheio = $"O tanque está cheio ({t:0} L)";
        }

        public override void UsarOpcao(ArmaJogador quem, int id)
        {
            if (id == Abastecer) Usar(quem);
        }

        public override void Usar(ArmaJogador quem)
        {
            if (!Pode(quem) || !AcharGalao(quem.Inventario, out ushort id, out _)) return;
            if (carro.Gasolina >= carro.Tanque - 0.05f) return;
            carro.PedirAbastecer(id);
        }

        // o tanque é do carro: de longe, uma bolinha só
        public override Object Grupo => carro != null ? carro : this;

        // (04/12/2026) a tampa é pequena e fica dentro de gatilhos maiores do mesmo carro (na caminhonete, o da subida da
        // caçamba e o da própria caçamba cobrem a tampa): com a mira na tampa, vale o tanque
        public override bool GanhaDe(Vector3 ponto, Interagivel antes)
        {
            if (carro == null || antes == null || antes == this) return false;
            bool doCarro = antes is PortaDoCarro p ? p.carro == carro : antes is PortaMalasDoCarro m && m.carro == carro;
            return doCarro && (ponto - Ancora).sqrMagnitude < 0.45f * 0.45f;
        }

        bool Pode(ArmaJogador quem)
        {
            if (carro == null || !carro.IsSpawned || carro.Virado || quem == null || quem.Inventario == null) return false;
            var p = quem.GetComponent<PassageiroDoCarro>();
            return p == null || !p.NoCarro;
        }

        /// <summary>O galão mais cheio da mochila (com alguma gasolina).</summary>
        static bool AcharGalao(InventarioJogador inv, out ushort id, out float litros)
        {
            id = 0;
            litros = 0f;
            if (inv == null || inv.Mochila == null) return false;
            foreach (var it in inv.Mochila)
            {
                if (it.item != Item.Galao) continue;
                float l = InventarioJogador.LitrosDe(it);
                if (l > litros + 0.001f)
                {
                    litros = l;
                    id = it.id;
                }
            }
            return id != 0 && litros > 0.05f;
        }

        static string Litros(float l) => l < 10f ? l.ToString("0.#") : l.ToString("0");
    }
}
