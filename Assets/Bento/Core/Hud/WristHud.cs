using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>HUD pequeno para o óculos: um painel no espaço, perto da mão, com porcas e o passo da missão.</summary>
    public sealed class WristHud : MonoBehaviour
    {
        // Medidas em metros e graus, relativas à cabeça.
        private const float PanelWidthM = 0.22f;
        private const float PanelHeightM = 0.12f;
        private const float PanelPixelsWide = 440f;
        private const float PanelPixelsHigh = 240f;
        private static readonly Vector3 LocalPosition = new Vector3(-0.22f, -0.2f, 0.5f);
        // Positivo inclina o painel para a frente por cima, de modo que o rosto dele olha para cima, para os olhos.
        private const float TiltDegrees = 35f;
        // Dancinha no óculos: o painel balança de leve no ritmo (a câmera nunca mexe, para não enjoar).
        private const float DanceSwayM = 0.012f;
        private const float DanceBeatSeconds = 0.4f;
        private GameContext _game;

        private readonly List<IDisposable> _subs = new List<IDisposable>();
        private Text _nutText, _stepText;
        private Image _stepIcon;

        /// <summary>Quantas porcas aparecem agora (para os testes).</summary>
        public int ShownNuts { get; private set; }
        /// <summary>Texto "feitos/total" do passo atual; vazio se o passo é único.</summary>
        public string StepText => _stepText != null ? _stepText.text : "";

        /// <summary>Cria o painel como filho de head.</summary>
        public static WristHud Create(GameContext game, Transform head)
        {
            var go = new GameObject("WristHud", typeof(RectTransform));
            go.transform.SetParent(head, false);
            go.transform.localPosition = LocalPosition;
            go.transform.localRotation = Quaternion.Euler(TiltDegrees, 0f, 0f);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(PanelPixelsWide, PanelPixelsHigh);
            rt.localScale = Vector3.one * (PanelWidthM / PanelPixelsWide);
            var hud = go.AddComponent<WristHud>();
            hud.Init(game);
            return hud;
        }

        private void Init(GameContext game)
        {
            _game = game;
            var center = new Vector2(0.5f, 0.5f);
            var bg = UiKit.Panel("Back", transform, new Color(0.08f, 0.06f, 0.14f, 0.7f), center, center, Vector2.zero, new Vector2(PanelPixelsWide, PanelPixelsHigh));
            var left = new Vector2(0f, 0.5f);
            UiKit.Picture("NutIcon", bg.transform, Icons.Get("nut"), left, left, new Vector2(24f, 55f), new Vector2(84f, 84f));
            _nutText = UiKit.Label("NutCount", bg.transform, left, left, new Vector2(130f, 55f), new Vector2(260f, 100f));
            _stepIcon = UiKit.Picture("StepIcon", bg.transform, Icons.Get("circle"), left, left, new Vector2(24f, -55f), new Vector2(84f, 84f));
            _stepText = UiKit.Label("StepCount", bg.transform, left, left, new Vector2(130f, -55f), new Vector2(260f, 100f));
            _stepIcon.gameObject.SetActive(false);

            ShowNuts(game.Inventory.Get("nut"));
            _subs.Add(game.Events.Subscribe<InventoryChanged>(e => { if (e.Kind == "nut") ShowNuts(e.Total); }));
            _subs.Add(game.Events.Subscribe<MissionStepStarted>(e =>
            {
                _stepIcon.gameObject.SetActive(true);
                _stepIcon.sprite = Icons.Get(e.Icon);
                _stepText.text = e.Count > 1 ? "0/" + e.Count : "";
            }));
            _subs.Add(game.Events.Subscribe<MissionProgressed>(e =>
                _stepText.text = e.Count > 1 ? e.Done + "/" + e.Count : ""));
            _subs.Add(game.Events.Subscribe<MissionCompleted>(e =>
            {
                _stepIcon.gameObject.SetActive(true);
                _stepIcon.sprite = Icons.Get("star");
                _stepText.text = "";
            }));
        }

        private void ShowNuts(int total)
        {
            ShownNuts = total;
            _nutText.text = total.ToString();
        }

        /// <summary>O painel está balançando com a dancinha.</summary>
        public bool Swaying { get; private set; }

        private void Update()
        {
            var motor = _game?.Player as PlayerMotor;
            Swaying = motor != null && motor.Dancing;
            var beat = Swaying ? motor.DanceTime / DanceBeatSeconds * Mathf.PI : 0f;
            transform.localPosition = LocalPosition + new Vector3(Mathf.Sin(beat) * DanceSwayM, Mathf.Abs(Mathf.Sin(beat)) * DanceSwayM, 0f);
        }

        private void OnDestroy()
        {
            foreach (var sub in _subs) sub.Dispose();
            _subs.Clear();
        }
    }
}
