using UnityEngine;

namespace Bento.Core
{
    // Todos os eventos do jogo. Mecânicas publicam; missões, HUD, som e save escutam.
    // Para um evento novo, acrescente uma struct aqui e documente quem publica.

    /// <summary>A criança pegou um coletável. Kind: "nut", "gear" ou outro nome livre.</summary>
    public struct Collected { public string Kind; public int Amount; public Vector3 Position; }

    /// <summary>O total de um tipo no inventário mudou. Publicado pelo Inventory.</summary>
    public struct InventoryChanged { public string Kind; public int Total; }

    /// <summary>Um bicho foi envolvido por uma bolha (ainda falta levar ao cercadinho).</summary>
    public struct CreatureBubbled { public string Species; public GameObject Creature; }

    /// <summary>Um bicho escapou da bolha antes de ser entregue.</summary>
    public struct CreatureEscaped { public string Species; public GameObject Creature; }

    /// <summary>Um bicho na bolha chegou ao cercadinho.</summary>
    public struct CreatureDelivered { public string Species; public Vector3 Position; }

    /// <summary>A criança ganhou uma habilidade permanente (ver Ability).</summary>
    public struct AbilityGranted { public string Ability; }

    /// <summary>Um efeito temporário começou (ver Stat).</summary>
    public struct BuffStarted { public string Stat; public float Multiplier; public float Seconds; }

    public struct PlayerJumped { public bool Double; public Vector3 Position; }
    public struct PlayerLanded { public float FallSpeed; public Vector3 Position; }
    /// <summary>A criança foi lançada por uma mola ou parecido.</summary>
    public struct PlayerLaunched { public Vector3 Position; }
    /// <summary>A criança caiu num buraco ou perigo e voltou ao último ponto seguro. Nunca há "morte".</summary>
    public struct PlayerRespawned { public Vector3 Position; }

    /// <summary>Os corações da criança mudaram (perdeu, achou ou encheu de novo). Max 0 = sem corações (HUD escondido). Publicado por Lives.</summary>
    public struct LivesChanged { public int Left; public int Max; }

    /// <summary>A criança perdeu um coração e ainda tem outros (cartão 119): pisca e fica protegida por Seconds, sem sair do lugar. Publicado por Lives.</summary>
    public struct PlayerHurt { public string By; public Vector3 Position; public float Seconds; }

    /// <summary>A vida do chefão mudou (Visible falso quando a luta acaba ou recomeça). Publicado pela arena; o HUD desenha a barra.</summary>
    public struct BossHealthChanged { public string Id; public int Current; public int Max; public bool Visible; }

    /// <summary>Acabaram os corações: o app recomeça a fase. Ninguém morre. Publicado uma vez só por Lives, até o Reset.</summary>
    public struct OutOfLives { public int Max; }

    public struct CheckpointReached { public string Id; public Vector3 Position; }

    /// <summary>A criança entrou numa zona nomeada do nível.</summary>
    public struct ZoneEntered { public string Zone; }

    /// <summary>A criança fez um movimento especial. Kind: "pound" (barrigada ao bater no chão), "dash", "roll", "walljump", "dive" (corrida + pulo), "spin" (cambalhota no ar) ou "slide" (corrida + ação; repete ao longo do caminho).</summary>
    public struct ActionMove { public string Kind; public Vector3 Position; public float Power; }

    /// <summary>A criança achou um item escondido (equipamento ou skin). Id é o nome do item.</summary>
    public struct SecretFound { public string Id; public Vector3 Position; }

    /// <summary>A criança venceu um vilão (pisão ou bolha): ele encolheu e foi para a mochila. Look diz qual.</summary>
    public struct VillainCaptured { public string Look; public Vector3 Position; }

    /// <summary>Um vilão (ou perigo) pegou a criança: o boneco leva o susto e o som toca. Ninguém se machuca; quem decide o que perde é Lives.</summary>
    public struct PlayerCaught { public string By; public Vector3 Position; }

    /// <summary>Sinal genérico de uma mecânica (alavanca, botão, porta). Missões podem esperar por ele.</summary>
    public struct Signal { public string Name; }

    /// <summary>A ferramenta da mão foi usada. Tool: "bubbler", "lantern"...</summary>
    public struct ToolUsed { public string Tool; public Vector3 Origin; public Vector3 Direction; }

    /// <summary>O cinto de itens mudou: item na mão, itens que a criança tem ou os que a fase deixa usar. Publicado pelo ItemBelt.</summary>
    public struct BeltChanged { public string Active; public int Available; }

    /// <summary>A criança ganhou um item de uso novo (mochila a jato, arma de brinquedo). Publicado pelo ItemBelt, uma vez por item.</summary>
    public struct ItemGranted { public string Item; }

    /// <summary>Recarga da ferramenta da mão. Left é quanto falta: 1 logo depois de disparar, 0 quando já pode disparar.</summary>
    public struct ToolRecharge { public string Tool; public float Left; }

    public struct MissionStepStarted { public string Mission; public int Step; public string Icon; public int Count; public string Goal; }
    public struct MissionProgressed { public string Mission; public int Step; public int Done; public int Count; }
    public struct MissionCompleted { public string Mission; }
    public struct LevelCompleted { public string Level; }

    /// <summary>O jeito de jogar mudou: toque, joystick ou teclado.</summary>
    public struct InputDeviceChanged { public InputDeviceKind Device; }

    /// <summary>Um vilão começou o aviso de um ataque (Move: hop, superjump, sprint, shoot, pop...). Publica: vilões do cartão 61.</summary>
    public struct VillainWarned { public string Look; public string Move; public Vector3 Position; }

    /// <summary>Desafio de missão vencido (Kind: race, escape, chase, defend). Publica: a peça do desafio. Escuta: MissionRunner ("kind:id").</summary>
    public struct ChallengeWon { public string Kind; public string Id; }
    /// <summary>Desafio falhou e vai recomeçar do começo dele; Fails conta as falhas desta fase. Nada do que a criança juntou se perde.</summary>
    public struct ChallengeFailed { public string Kind; public string Id; public int Fails; }
    /// <summary>
    /// Barra do desafio no HUD (cartão 123): Fill de 0 a 1 (tempo, vida da fogueira, caminho), PipsDone de Pips (argolas, ondas).
    /// Low = acabando (barra vermelha). Visible falso esconde. Publica: a peça do desafio. Escuta: Hud.
    /// </summary>
    public struct ChallengeMeter { public string Kind; public string Icon; public float Fill; public int Pips; public int PipsDone; public bool Low; public bool Visible; }
}
