using System;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>Conta o tempo jogado no dia e a sessão, para a área dos pais; só soma com Playing ligado.</summary>
    public sealed class SessionClock
    {
        /// <summary>Chave do limite diário (minutos) no PlayerPrefs.</summary>
        public const string LimitKey = "bento.play.limit";
        /// <summary>Maior limite aceito, em minutos.</summary>
        public const int MaxLimitMinutes = 120;
        /// <summary>De quanto em quanto tempo somado o total do dia é gravado, em segundos.</summary>
        public const float SaveIntervalSeconds = 30f;

        private readonly Func<DateTime> _now;
        private DateTime _day;
        private float _unsaved;

        /// <summary>O relógio do dia entra por parâmetro para os testes; sem ele vale DateTime.Now.</summary>
        public SessionClock(Func<DateTime> now = null)
        {
            _now = now ?? (() => DateTime.Now);
            _day = _now().Date;
            TodaySeconds = PlayerPrefs.GetFloat(DayKey(_day), 0f);
            LimitMinutes = PlayerPrefs.GetInt(LimitKey, 0);
        }

        /// <summary>Chave do PlayerPrefs com o total de um dia.</summary>
        public static string DayKey(DateTime day) => "bento.play." + day.ToString("yyyyMMdd");

        /// <summary>Ligado enquanto a criança está jogando (fora de menu e pausa).</summary>
        public bool Playing { get; set; }
        /// <summary>Segundos jogados hoje.</summary>
        public float TodaySeconds { get; private set; }
        /// <summary>Segundos jogados desde que o app abriu.</summary>
        public float SessionSeconds { get; private set; }

        private int _limit;
        /// <summary>Limite diário em minutos (0 = sem limite); fica entre 0 e 120 e é guardado.</summary>
        public int LimitMinutes
        {
            get => _limit;
            set
            {
                _limit = Mathf.Clamp(value, 0, MaxLimitMinutes);
                PlayerPrefs.SetInt(LimitKey, _limit);
            }
        }

        /// <summary>Verdadeiro quando há limite e o dia já passou dele.</summary>
        public bool OverLimit => _limit > 0 && TodaySeconds >= _limit * 60f;

        /// <summary>Avança o relógio. Vira o dia sozinho: guarda o total de ontem e zera hoje.</summary>
        public void Tick(float dt)
        {
            var today = _now().Date;
            if (today != _day)
            {
                Flush();
                _day = today;
                TodaySeconds = PlayerPrefs.GetFloat(DayKey(_day), 0f);
            }
            if (!Playing || dt <= 0f) return;
            TodaySeconds += dt;
            SessionSeconds += dt;
            _unsaved += dt;
            if (_unsaved >= SaveIntervalSeconds) Flush();
        }

        /// <summary>Grava já o total do dia (chamar ao pausar e ao sair).</summary>
        public void Flush()
        {
            PlayerPrefs.SetFloat(DayKey(_day), TodaySeconds);
            PlayerPrefs.Save();
            _unsaved = 0f;
        }
    }
}
