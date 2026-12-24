namespace Bento.Core
{
    /// <summary>Juntas que um boneco pode ter. Nenhuma é obrigatória: o Rig anima só as que existem.</summary>
    public enum RigJoint
    {
        Hips, Torso, Head,
        ArmL, ArmR, ElbowL, ElbowR,
        LegL, LegR, KneeL, KneeR, FootL, FootR,
        /// <summary>Patas da frente de bicho de quatro patas (as de trás são LegL e LegR).</summary>
        FrontL, FrontR,
        Tail, Tail2, EarL, EarR, WingL, WingR,
        /// <summary>Peça mole que balança com atraso (antena, crista, pompom).</summary>
        Antenna,
        Count
    }

    /// <summary>Clipes que ficam tocando enquanto durarem (o andar e o parado vêm sozinhos da velocidade).</summary>
    public enum RigMode
    {
        /// <summary>Parado, andar e correr, misturados pela velocidade.</summary>
        Normal,
        /// <summary>No ar: braços para cima ou abertos, pernas soltas.</summary>
        Air,
        /// <summary>Comemorando: pulinhos com braços para cima.</summary>
        Cheer,
        /// <summary>Tonto: cabeça rodando e corpo bambo.</summary>
        Dizzy,
        /// <summary>Preso na bolha: flutua devagar e nada no ar.</summary>
        Trapped,
        /// <summary>Fugindo: corre encolhido, orelhas para trás.</summary>
        Flee,
        /// <summary>Voando parado: asas batendo, pernas penduradas.</summary>
        Fly,
        Count
    }

    /// <summary>Movimentos de uma vez só, somados por cima do que estiver tocando.</summary>
    public enum RigShot
    {
        None,
        /// <summary>Saída do pulo: estica para cima.</summary>
        Jump,
        /// <summary>Pouso: amassa e volta com sobra.</summary>
        Land,
        /// <summary>Susto: pulinho para trás, braços para cima.</summary>
        Scared,
        /// <summary>Aviso ou ataque: recua (antecipação), avança e volta.</summary>
        Attack,
        /// <summary>Olha para um lado e para o outro.</summary>
        Look,
        /// <summary>Pulinho no lugar com agachada antes.</summary>
        Hop,
        /// <summary>Levou um golpe: encolhe e treme.</summary>
        Hit,
        Count
    }

    /// <summary>Jeito de andar: decide quais pernas trabalham juntas.</summary>
    public enum RigGait
    {
        /// <summary>Duas pernas e dois braços (robô, vilões de pé).</summary>
        Biped,
        /// <summary>Quatro patas em trote (diagonais juntas).</summary>
        Quadruped,
        /// <summary>Anda pulando com as duas pernas juntas (coelho, sapo).</summary>
        Hopper,
        /// <summary>Duas perninhas e o corpo rebolando (pato, pinguim).</summary>
        Waddle,
        /// <summary>Não anda: flutua e voa (Bipe, morcego, fantasma).</summary>
        Float
    }

    /// <summary>Camada extra sobre a pose misturada do quadro (pose de quem usa o boneco: cansado, preso, fugindo).</summary>
    public delegate void RigLayer(in RigFrame frame, RigPose pose);

    /// <summary>Cara que o boneco faz; o Rig escolhe pela situação, a não ser que alguém mande.</summary>
    public enum RigFace { Neutral, Happy, Scared, Angry, Dizzy, Asleep, Count }
}
