namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// Uma linha da lista do E (04/12/2026, a etapa 2 do Docs/28, a pedido do Pedro: "parecido com o gta 6"): a coisa da mira
    /// mostra a opção escolhida em destaque ("E - Abrir a gaveta de cima") e, menores, a de antes e a de depois; a roda do
    /// mouse anda pela lista. Cada opção só chama os pedidos que já existem (nada muda na rede).
    /// </summary>
    public struct OpcaoDoE
    {
        /// <summary>O texto, sem a tecla ("Abrir a gaveta de cima"); com <see cref="pronto"/>, já com as teclas.</summary>
        public string texto;
        /// <summary>Segurar o E por tantos segundos (0: um toque).</summary>
        public float segurar;
        /// <summary>Segurando, um toque curto usa (a porta com as tábuas na mochila: o toque abre, segurar prega).</summary>
        public bool toqueUsa;
        /// <summary>O texto já traz as teclas (a dica de antes, com várias ações: mostra como está).</summary>
        public bool pronto;
        /// <summary>Quem faz: a própria coisa da mira, ou outra parte dela (a outra gaveta do mesmo móvel).</summary>
        public Interagivel dono;
        /// <summary>Qual das opções do dono (o <see cref="Interagivel.UsarOpcao"/> recebe este número).</summary>
        public int id;
        /// <summary>
        /// Onde vai a bolinha desta opção, quando não é a do dono (o macaco e o estepe na caçamba: a malha deles; a subida da
        /// caçamba). Null: a <see cref="Interagivel.Ancora"/> do dono.
        /// </summary>
        public UnityEngine.Component ponto;

        public bool Mesma(OpcaoDoE outra) => outra.dono == dono && outra.id == id;

        /// <summary>A linha em destaque: "E - Abrir a gaveta" ou "Segure E - Desmontar".</summary>
        public string ComTecla => pronto ? texto : (segurar > 0f && !toqueUsa ? "Segure E - " : "E - ") + texto;
    }
}
