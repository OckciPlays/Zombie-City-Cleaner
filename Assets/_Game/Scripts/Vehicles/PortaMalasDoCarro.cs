using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.Vehicles
{
    /// <summary>
    /// O porta-malas do carro que se dirige: um gatilho na frente da tampa traseira (para fora da caixa de colisão de
    /// baixo, que tapava o que fica dentro), o que a mira procura. Fechado, E abre a tampa; aberto, E pega o que a mira
    /// aponta lá dentro (o macaco ou o estepe), guarda no lugar vazio o que o jogador leva, ou fecha a tampa.
    /// Na caminhonete (15/11/2026), é a caçamba aberta (<see cref="Carro.cacamba"/>): um gatilho em volta dela, sempre
    /// aberta, e a subida é a do lado onde o jogador está (a <see cref="PortaDoCarro"/> da caçamba).
    /// Desde 04/12/2026 (a etapa 2 do Docs/28), tudo vem na lista do E (subir, guardar itens, o macaco, o estepe; abrir e
    /// fechar o porta-malas), e a roda escolhe: antes, valia a peça na mira (a caixa da malha do macaco e do estepe) e o lado
    /// onde se estava, e era difícil subir na caçamba ("toda vez aparece a opção de pegar o estepe ou o macaco").
    /// </summary>
    public class PortaMalasDoCarro : Interagivel
    {
        public Carro carro;

        public const int Macaco = 0, Estepe = 1;

        // ------------------------------------------------------------------ a lista do E (04/12/2026, a etapa 2 do Docs/28)
        // A pedido do Pedro: "Chego perto da caçamba aparece as opções: E - Montar (Ai em baixo parece como um subtítulo -
        // Guardar itens, Macaco, Pneu.)". Saíram a escolha pelo lado onde se está (o "DeTras") e pela peça na mira (o
        // "Alvo"): tudo vem na lista, e a roda escolhe.

        public const int AbrirOuFechar = 0, OMacaco = 1, OEstepe = 2, GuardarItens = 3, SubirNaCacamba = 4;

        /// <summary>
        /// (05/12/2026, a decisão do Pedro, Docs/29) todo pneu fica nas mãos, e a caçamba guarda vários: "Guardar o pneu na
        /// caçamba" e "Pegar um pneu da caçamba". O porta-malas dos outros carros continua só com o estepe.
        /// </summary>
        public const int GuardarPneuNaCacamba = 5, PegarPneuDaCacamba = 6;

        static readonly List<OpcaoDoE> _paraADica = new List<OpcaoDoE>();

        // a primeira opção, no jeito de antes (a mira e as bolinhas só perguntam se há o que fazer)
        public override string Dica(ArmaJogador quem)
        {
            _paraADica.Clear();
            Opcoes(quem, _paraADica);
            if (_paraADica.Count == 0) return null;
            var o = _paraADica[0];
            return o.pronto ? o.texto : "[E] " + o.texto;
        }

        /// <summary>
        /// A caçamba: subir, guardar itens, o macaco e o estepe (nessa ordem). O porta-malas: fechado, abrir; aberto, fechar, o
        /// macaco e o estepe (o fechar primeiro: depois de abrir, a escolha fica nele, como nas gavetas).
        /// </summary>
        public override void Opcoes(ArmaJogador quem, List<OpcaoDoE> lista)
        {
            if (!Pode(quem)) return;
            if (!carro.cacamba)
            {
                if (!carro.PortaMalasAberto)
                {
                    if (carro.Velocidade <= 1.5f) lista.Add(new OpcaoDoE { texto = "Abrir o porta-malas", dono = this, id = AbrirOuFechar });
                    return;
                }
                lista.Add(new OpcaoDoE { texto = "Fechar o porta-malas", dono = this, id = AbrirOuFechar });
            }
            else
            {
                // a subida do lado onde o jogador está (sem lugar livre, ou com o macaco na roda: o porquê, ou nada)
                var subida = Subida(quem);
                string d = subida != null ? subida.Dica(quem) : null;
                if (d != null)
                {
                    string t = SemATecla(d, out bool pronto);
                    lista.Add(new OpcaoDoE { texto = t, pronto = pronto, dono = this, id = SubirNaCacamba, ponto = subida });
                }
                // o que está guardado na caçamba (as compras do Dia 0, 22/11/2026)
                var e = World.EstantesDoBunker.Instancia;
                if (e != null && e.IsSpawned && carro.CacambaDeGuardar >= 0)
                {
                    // (25/11/2026, a revisão: o bug 82) na fuga, a caçamba da família fica para trás: o porquê
                    if (World.EstantesDoBunker.FechadaNaFuga(carro.CacambaDeGuardar))
                        lista.Add(new OpcaoDoE { texto = World.EstantesDoBunker.MotivoNaFuga(carro.CacambaDeGuardar), pronto = true, dono = this, id = -1 });
                    else
                    {
                        // (05/12/2026, Docs/29) com o pneu nas mãos, guardar ele vem primeiro (a escolha cai nele); sem, pegar um
                        // dos que estão nela
                        int pneus = e.PneusNa(carro.CacambaDeGuardar, out _, out int melhor);
                        var maos = quem.Inventario;
                        if (maos.CarregandoPneu)
                            lista.Insert(0, e.CabePneu(carro.CacambaDeGuardar)
                                ? new OpcaoDoE { texto = $"Guardar o pneu na caçamba ({maos.EstadoDoPneuNasMaos}%)", dono = this, id = GuardarPneuNaCacamba }
                                : new OpcaoDoE { texto = "Não cabe mais um pneu na caçamba", pronto = true, dono = this, id = -1 });
                        else if (pneus > 0)
                            lista.Add(new OpcaoDoE
                            {
                                texto = pneus == 1 ? $"Pegar o pneu da caçamba ({melhor}%)" : $"Pegar um pneu da caçamba ({melhor}%; {pneus} pneus)",
                                dono = this, id = PegarPneuDaCacamba,
                            });
                        int n = Guardadas();
                        lista.Add(new OpcaoDoE
                        {
                            texto = n == 0 ? "Guardar itens na caçamba (vazia)" : $"Guardar itens na caçamba ({n} {(n == 1 ? "coisa" : "coisas")})",
                            dono = this, id = GuardarItens,
                        });
                    }
                }
            }
            var inv = quem.Inventario;
            // o macaco e o estepe: a bolinha de cada um fica na malha dele
            if (carro.TemMacaco)
            {
                bool cabe = inv.PodeReceber(Item.Macaco, out var motivo);
                lista.Add(new OpcaoDoE { texto = cabe ? "Pegar o macaco" : motivo, pronto = !cabe, dono = this, id = OMacaco, ponto = carro.macacoNoPortaMalas });
            }
            else if (Achar(inv, Item.Macaco, out _))
                lista.Add(new OpcaoDoE { texto = "Guardar o macaco", dono = this, id = OMacaco, ponto = carro.macacoNoPortaMalas });
            int estepe = carro.Estepe;
            if (estepe >= 0)
            {
                bool cabe = inv.PodeReceber(Item.Pneu, out var motivo);
                lista.Add(new OpcaoDoE
                {
                    texto = cabe ? $"Pegar o estepe ({estepe}%)" : motivo,   // (sempre nas mãos, desde 05/12/2026)
                    pronto = !cabe, dono = this, id = OEstepe, ponto = carro.estepeNoPortaMalas,
                });
            }
            else if (AcharPneu(inv, out int estado, out _))
                lista.Add(new OpcaoDoE { texto = carro.cacamba ? $"Pôr como estepe ({estado}%)" : $"Guardar o pneu ({estado}%)", dono = this, id = OEstepe, ponto = carro.estepeNoPortaMalas });
        }

        public override void Usar(ArmaJogador quem)
        {
            _paraADica.Clear();
            Opcoes(quem, _paraADica);
            if (_paraADica.Count > 0) UsarOpcao(quem, _paraADica[0].id);
        }

        public override void UsarOpcao(ArmaJogador quem, int id)
        {
            if (!Pode(quem)) return;
            var inv = quem.Inventario;
            switch (id)
            {
                case AbrirOuFechar:
                    if (!carro.cacamba) carro.PedirPortaMalas(!carro.PortaMalasAberto);
                    break;
                case OMacaco:
                    if (!carro.cacamba && !carro.PortaMalasAberto) break;
                    if (carro.TemMacaco) { if (inv.PodeReceber(Item.Macaco, out _)) carro.PedirDoPortaMalas(Macaco); }
                    else if (Achar(inv, Item.Macaco, out var m)) carro.PedirGuardar(Macaco, m.id);
                    break;
                case OEstepe:
                    if (!carro.cacamba && !carro.PortaMalasAberto) break;
                    if (carro.Estepe >= 0) { if (inv.PodeReceber(Item.Pneu, out _)) carro.PedirDoPortaMalas(Estepe); }
                    else if (AcharPneu(inv, out _, out ushort pneu)) carro.PedirGuardar(Estepe, pneu);
                    break;
                case GuardarItens:
                    if (carro.cacamba && carro.CacambaDeGuardar >= 0 && !World.EstantesDoBunker.FechadaNaFuga(carro.CacambaDeGuardar))
                        quem.GetComponent<TelaDoInventario>()?.AbrirEstante(carro.CacambaDeGuardar);
                    break;
                case GuardarPneuNaCacamba:
                    if (carro.cacamba && carro.CacambaDeGuardar >= 0 && inv.CarregandoPneu && !World.EstantesDoBunker.FechadaNaFuga(carro.CacambaDeGuardar))
                        World.EstantesDoBunker.Instancia?.GuardarPneuDasMaos(carro.CacambaDeGuardar);
                    break;
                case PegarPneuDaCacamba:
                    if (carro.cacamba && carro.CacambaDeGuardar >= 0 && !inv.CarregandoPneu && !World.EstantesDoBunker.FechadaNaFuga(carro.CacambaDeGuardar))
                        World.EstantesDoBunker.Instancia?.PegarPneu(carro.CacambaDeGuardar);
                    break;
                case SubirNaCacamba:
                    var subida = Subida(quem);
                    if (subida != null && subida.Dica(quem) != null) subida.Usar(quem);
                    break;
            }
        }

        // quantas coisas estão guardadas na caçamba
        int Guardadas()
        {
            int n = 0;
            foreach (var it in World.EstantesDoBunker.Instancia.Guardados) if (it.estante == carro.CacambaDeGuardar) n++;
            return n;
        }

        // a subida da caçamba do lado onde o jogador está (pelo x dele no espaço do carro)
        PortaDoCarro Subida(ArmaJogador quem)
        {
            if (carro.portas == null) return null;
            float x = carro.transform.InverseTransformPoint(quem.transform.position).x;
            PortaDoCarro achada = null;
            foreach (var p in carro.portas)
                if (p != null && p.cacamba && (achada == null || Mathf.Sign(p.lado) == Mathf.Sign(x))) achada = p;
            return achada;
        }

        bool Pode(ArmaJogador quem)
        {
            if (carro == null || !carro.IsSpawned || carro.Virado || quem == null || quem.Inventario == null) return false;
            var p = quem.GetComponent<PassageiroDoCarro>();
            return p == null || !p.NoCarro;
        }

        internal static bool Na(MeshRenderer r, Ray raio, out float t, float folga = 0.08f, float alcance = 3f)
        {
            t = 0f;
            if (r == null) return false;
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return false;
            var tr = r.transform;
            var local = new Ray(tr.InverseTransformPoint(raio.origin), tr.InverseTransformDirection(raio.direction));
            var caixa = mf.sharedMesh.bounds;
            caixa.Expand(folga);
            return caixa.IntersectRay(local, out t) && t < alcance;
        }

        /// <summary>
        /// O pneu para pôr numa roda ou no porta-malas: primeiro o das mãos (o Id 0), senão o melhor da mochila.
        /// </summary>
        internal static bool AcharPneu(InventarioJogador inv, out int estado, out ushort id)
        {
            id = 0;
            estado = inv.EstadoDoPneuNasMaos;
            if (estado >= 0) return true;
            if (!Achar(inv, Item.Pneu, out var it)) return false;
            id = it.id;
            estado = it.qtd;
            return true;
        }

        /// <summary>A peça desse tipo na mochila (o pneu: o melhor).</summary>
        internal static bool Achar(InventarioJogador inv, Item item, out ItemNaMochila achado)
        {
            achado = default;
            bool tem = false;
            foreach (var it in inv.Mochila)
                if (it.item == item && (!tem || it.qtd > achado.qtd))
                {
                    achado = it;
                    tem = true;
                }
            return tem;
        }
    }
}
