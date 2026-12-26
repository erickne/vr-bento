using System;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Os nomes do formato das cenas de história (Resources/Stories/&lt;historinha&gt;/cutscenes.json).
    /// Gatilhos, tipos de tomada de câmera e ações sobre atores: vocabulário pequeno de propósito.
    /// </summary>
    public static class Cutscene
    {
        /// <summary>Nome do arquivo (sem extensão) dentro da pasta da historinha.</summary>
        public const string FileName = "cutscenes";

        // Gatilhos
        /// <summary>A fase começou.</summary>
        public const string LevelStart = "level_start";
        /// <summary>A fase terminou (antes da fala do fim).</summary>
        public const string LevelEnd = "level_end";
        /// <summary>Uma missão começou (campo mission).</summary>
        public const string MissionStart = "mission_start";
        /// <summary>Uma missão terminou (campo mission).</summary>
        public const string MissionEnd = "mission_end";
        /// <summary>Um evento do jogo, escrito como os objetivos das missões (campo event): "collect:mask", "signal:boss".</summary>
        public const string Event = "event";

        /// <summary>Os gatilhos que o formato aceita.</summary>
        public static readonly string[] Triggers = { LevelStart, LevelEnd, MissionStart, MissionEnd, Event };

        // Tomadas de câmera
        /// <summary>A criança e o Bipe juntos (também é a tomada de reserva quando o alvo falta).</summary>
        public const string ShotHero = "hero";
        /// <summary>Por cima do ombro da criança, olhando o alvo.</summary>
        public const string ShotLook = "look";
        /// <summary>Bem perto do alvo, chegando devagar.</summary>
        public const string ShotCloseup = "closeup";
        /// <summary>Sobe por cima da criança e mostra o alvo lá longe (o vale).</summary>
        public const string ShotRise = "rise";
        /// <summary>Do alto, desce até o alvo.</summary>
        public const string ShotDescend = "descend";
        /// <summary>Parada ao lado da criança, gira devagar da criança até o alvo.</summary>
        public const string ShotPan = "pan";
        /// <summary>Dá a volta devagar em torno do alvo.</summary>
        public const string ShotOrbit = "orbit";
        /// <summary>Baixa, ao lado da criança, olhando o alvo no céu.</summary>
        public const string ShotSky = "sky";

        /// <summary>Close de frente de quem fala (o diretor monta estas tomadas sozinho a partir das falas; não vai no JSON).</summary>
        public const string ShotSpeak = "speak";

        /// <summary>As tomadas que o formato aceita.</summary>
        public static readonly string[] Shots = { ShotHero, ShotLook, ShotCloseup, ShotRise, ShotDescend, ShotPan, ShotOrbit, ShotSky };

        // Ações
        /// <summary>Cria um adereço (prop) no alvo mais o deslocamento, com nome (name) para ser alvo depois.</summary>
        public const string ActSpawn = "spawn";
        /// <summary>O ator cresce do zero até o tamanho dele.</summary>
        public const string ActAppear = "appear";
        /// <summary>O ator some numa nuvenzinha (color).</summary>
        public const string ActHide = "hide";
        /// <summary>O ator vira para o alvo.</summary>
        public const string ActLookAt = "lookat";
        /// <summary>O ator balança e pula (acena, treme, comemora).</summary>
        public const string ActWave = "wave";
        /// <summary>O ator inclina angle graus no eixo X (braço desce, cabeça inclina, alavanca).</summary>
        public const string ActTilt = "tilt";
        /// <summary>O ator vai até o alvo mais o deslocamento (arc: altura do arco; spin: giro em graus/s).</summary>
        public const string ActMove = "move";
        /// <summary>O ator foge da criança (dist metros) e some.</summary>
        public const string ActRunAway = "runaway";
        /// <summary>Uma luz que pulsa em volta do ator (o brilho da engrenagem, a pintura iluminada).</summary>
        public const string ActGlow = "glow";
        /// <summary>A câmera treme com um ronco grave.</summary>
        public const string ActShake = "shake";
        /// <summary>Um balão de ícone (campo prop = nome do ícone, sem texto) sobre o ator, por seconds.</summary>
        public const string ActEmote = "emote";
        /// <summary>O ator faz um gesto (campo prop): hop, jump, cower, dizzy, laugh, point ou cheer. Vira para o alvo.</summary>
        public const string ActGesture = "gesture";
        /// <summary>Valor do campo cam (da tomada ou da cena): a câmera como era antes, sem solver.</summary>
        public const string CamAuthor = "autor";

        /// <summary>As ações que o formato aceita.</summary>
        public static readonly string[] Actions =
            { ActSpawn, ActAppear, ActHide, ActLookAt, ActWave, ActTilt, ActMove, ActRunAway, ActGlow, ActShake, ActEmote, ActGesture };

        /// <summary>Caminho de Resources do arquivo de cenas de uma historinha.</summary>
        public static string Path(string story) => "Stories/" + story + "/" + FileName;
    }

    /// <summary>Uma tomada de câmera: tipo, alvo e duração (as durações se esticam até o tamanho da cena).</summary>
    [Serializable]
    public sealed class CutsceneShot
    {
        /// <summary>Um de Cutscene.Shots.</summary>
        public string type = Cutscene.ShotHero;
        /// <summary>Alvo (ver CutsceneDirector.Resolve): "hero", "bipe", "kind:rocket", "prop:nave", "sky"...</summary>
        public string target = "hero";
        /// <summary>Duração, em segundos.</summary>
        public float seconds = 3f;
        /// <summary>Distância da câmera ao que ela olha, em metros (0 = a do tipo).</summary>
        public float dist;
        /// <summary>Altura da câmera, em metros (0 = a do tipo). Não se chama "height": é a marca dos JSON de nível.</summary>
        public float lift;
        /// <summary>Fração da altura da tela que o alvo ocupa em look, closeup e orbit (0 = a do tipo). Bicho largo e fino pede mais.</summary>
        public float fill;
        /// <summary>Outros alvos que entram no quadro junto com target (um grupo: os três coelhinhos). Quem ainda não apareceu fica de fora.</summary>
        public string[] also = System.Array.Empty<string>();
        /// <summary>Quanto o assunto sobe na tela, em fração da altura (0 = no meio): a câmera inclina para baixo e deixa o rodapé livre (convite do chefão).</summary>
        public float lower;
        /// <summary>"autor": a câmera desta tomada fica exatamente como era antes do cartão 108 (sem solver, sem recuo de formato).</summary>
        public string cam;
    }

    /// <summary>Uma ação sobre um ator, num instante da cena.</summary>
    [Serializable]
    public sealed class CutsceneAction
    {
        /// <summary>Quando começa, em segundos desde o começo da cena.</summary>
        public float at;
        /// <summary>Um de Cutscene.Actions.</summary>
        public string act;
        /// <summary>Quem faz (mesmo formato dos alvos). spawn não usa.</summary>
        public string actor;
        /// <summary>Para onde (spawn, move, lookat).</summary>
        public string target = "hero";
        /// <summary>Deslocamento no quadro da cena: x = direita, y = cima, z = frente (da criança para o lugar da cena).</summary>
        public Vector3 offset;
        /// <summary>Quanto dura, em segundos.</summary>
        public float seconds = 1f;
        /// <summary>spawn: tipo do adereço (StoryProps). emote: nome do ícone. gesture: nome do gesto.</summary>
        public string prop;
        /// <summary>spawn: nome para usar como "prop:nome".</summary>
        public string name;
        /// <summary>spawn: escala do adereço (0 = 1).</summary>
        public float scale;
        /// <summary>spawn: "hero" olha para a criança, "away" de costas para ela; vazio = como a cena.</summary>
        public string face;
        /// <summary>spawn: assenta no chão (ou no telhado) logo abaixo.</summary>
        public bool ground;
        /// <summary>move: altura do arco (m). runaway: distância (m). tilt: graus. shake: força (m).</summary>
        public float amount;
        /// <summary>move: giro em graus por segundo enquanto vai (a nave rodopiando).</summary>
        public float spin;
        /// <summary>hide: cor da nuvenzinha ("#RRGGBB"); vazio = branca.</summary>
        public string color;
    }

    /// <summary>Uma fala de uma cena: o áudio (na pasta narration) e quem fala.</summary>
    [Serializable]
    public sealed class CutsceneLine
    {
        /// <summary>Nome do áudio, sem extensão.</summary>
        public string clip;
        /// <summary>Quem fala (bipe, heroi, magma, ferrugem, capuz, zuca); vazio = o Bipe.</summary>
        public string speaker;
        /// <summary>Opcional: o alvo da câmera nesta fala ("prop:nome", "bipe", "hero"); vazio = o próprio falante.</summary>
        public string look;
    }

    /// <summary>Uma cena de história: quando toca, quanto dura, a voz do Bipe, as tomadas e as ações.</summary>
    [Serializable]
    public sealed class CutsceneDef
    {
        /// <summary>Id da cena; também é o nome do áudio na pasta narration (cena-*.mp3) e a marca de "já vista".</summary>
        public string id;
        /// <summary>Fase onde ela toca.</summary>
        public string level;
        /// <summary>Um de Cutscene.Triggers.</summary>
        public string trigger;
        /// <summary>Missão do gatilho (mission_start, mission_end).</summary>
        public string mission;
        /// <summary>Evento do gatilho (event): "collect:mask".</summary>
        public string @event;
        /// <summary>Outro nome de áudio; vazio = o id.</summary>
        public string clip;
        /// <summary>Duração mínima, em segundos (a cena nunca acaba antes da fala).</summary>
        public float seconds = 8f;
        /// <summary>A fala desta cena é a fala do fim da fase: a do fim não toca (não falam as duas).</summary>
        public bool replacesOutro;
        /// <summary>Clima da música: "tense" liga a música de tensão de moodAt até moodEnd (0 = o fim da cena); vazio = a música não muda.</summary>
        public string mood;
        /// <summary>"autor": todas as tomadas desta cena usam a câmera de antes do cartão 108 (como o campo cam da tomada).</summary>
        public string cam;
        /// <summary>Quando a música vira, em segundos de cena.</summary>
        public float moodAt;
        /// <summary>Quando a música volta ao normal, em segundos de cena (0 = só ao fim da cena).</summary>
        public float moodEnd;
        /// <summary>Peças da fase que continuam vivas durante a pausa (ex.: "kind:hooded", cuja capa voa).</summary>
        public string[] keepAlive = Array.Empty<string>();
        /// <summary>Gira o palco em volta da criança até o lado mais livre (chão firme, sem parede no caminho nem logo atrás dos atores).</summary>
        public bool stageFree;
        /// <summary>Cena montada no código que, ao chegar no fim, fica parada na última tomada até alguém chamar ReleaseHold (entrada de chefão).</summary>
        public bool hold;
        /// <summary>As falas em ordem, cada uma com a voz de quem fala; vazio = só o áudio único de Clip.</summary>
        public CutsceneLine[] lines = Array.Empty<CutsceneLine>();
        /// <summary>As tomadas, em ordem.</summary>
        public CutsceneShot[] shots = Array.Empty<CutsceneShot>();
        /// <summary>As ações, por instante.</summary>
        public CutsceneAction[] actions = Array.Empty<CutsceneAction>();

        /// <summary>O áudio que esta cena usa.</summary>
        public string Clip => string.IsNullOrEmpty(clip) ? id : clip;
    }

    /// <summary>O arquivo cutscenes.json de uma historinha.</summary>
    [Serializable]
    public sealed class CutsceneBook
    {
        /// <summary>Id da historinha (só informativo).</summary>
        public string story;
        /// <summary>As cenas.</summary>
        public CutsceneDef[] scenes = Array.Empty<CutsceneDef>();

        /// <summary>Lê o JSON; vazio ou inválido devolve um livro vazio.</summary>
        public static CutsceneBook FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return new CutsceneBook();
            try
            {
                var book = JsonUtility.FromJson<CutsceneBook>(json) ?? new CutsceneBook();
                book.scenes ??= Array.Empty<CutsceneDef>();
                foreach (var s in book.scenes)
                {
                    if (s == null) continue;
                    s.lines ??= Array.Empty<CutsceneLine>();
                    s.shots ??= Array.Empty<CutsceneShot>();
                    s.actions ??= Array.Empty<CutsceneAction>();
                    s.keepAlive ??= Array.Empty<string>();
                }
                return book;
            }
            catch (ArgumentException) { return new CutsceneBook(); }
        }

        /// <summary>A cena com este id, ou null.</summary>
        public CutsceneDef Find(string id)
        {
            foreach (var s in scenes) if (s != null && s.id == id) return s;
            return null;
        }
    }
}
