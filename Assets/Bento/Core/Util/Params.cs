using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Argumentos de uma entidade do nível, escritos como "chave=valor;outra=valor".
    /// Todo Get tem valor padrão: argumento ausente ou inválido nunca derruba o jogo.
    /// </summary>
    public sealed class Params
    {
        public static readonly Params Empty = new Params(null);
        private readonly Dictionary<string, string> _values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public Params(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            foreach (var pair in text.Split(';'))
            {
                var cut = pair.IndexOf('=');
                if (cut <= 0) continue;
                _values[pair.Substring(0, cut).Trim()] = pair.Substring(cut + 1).Trim();
            }
        }

        public bool Has(string key) => _values.ContainsKey(key);

        public string GetString(string key, string fallback = "") =>
            _values.TryGetValue(key, out var value) ? value : fallback;

        public float GetFloat(string key, float fallback = 0f) =>
            _values.TryGetValue(key, out var value) &&
            float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number : fallback;

        public int GetInt(string key, int fallback = 0) =>
            _values.TryGetValue(key, out var value) &&
            int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) ? number : fallback;

        public bool GetBool(string key, bool fallback = false) =>
            _values.TryGetValue(key, out var value) ? value == "1" || value.Equals("true", StringComparison.OrdinalIgnoreCase) : fallback;

        /// <summary>Cor em hexadecimal, com ou sem '#': "ff8800".</summary>
        public Color GetColor(string key, Color fallback) =>
            _values.TryGetValue(key, out var value) && ColorUtility.TryParseHtmlString(value.StartsWith("#") ? value : "#" + value, out var color)
                ? color : fallback;
    }
}
