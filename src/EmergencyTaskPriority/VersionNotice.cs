using UnityEngine;

namespace EmergencyTaskPriority
{
    /// <summary>
    /// A small on-screen notice shown when the game version is not one the mod was tested on.
    /// Drawn with Unity's IMGUI from our own object instead of the game's UI classes, so it keeps
    /// working after the game changes. Dismissing it is remembered per game version, so players see
    /// it once for each new game version instead of on every launch.
    /// </summary>
    internal class VersionNotice : MonoBehaviour
    {
        private const float Width = 560f;
        private const float Top = 16f;
        private const float Padding = 12f;
        private const float ButtonWidth = 110f;
        private const float ButtonHeight = 26f;
        private const float ButtonGap = 8f;
        private const int FontSize = 15;
        private static readonly Color Background = new Color(0.08f, 0.08f, 0.1f, 0.94f);

        private string _gameVersion;
        private GUIContent _message;
        private GUIStyle _boxStyle;
        private GUIStyle _textStyle;
        private Texture2D _backgroundTexture;

        public static void ShowIfNeeded(string gameVersion, string message)
        {
            if (Settings.DismissedVersionWarning.Value == gameVersion)
                return;

            var host = new GameObject("EmergencyTaskPriority.VersionNotice") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(host);
            var notice = host.AddComponent<VersionNotice>();
            notice._gameVersion = gameVersion;
            notice._message = new GUIContent(message);
        }

        private void OnGUI()
        {
            if (_textStyle == null)
                CreateStyles();

            float textWidth = Width - 2 * Padding;
            float textHeight = _textStyle.CalcHeight(_message, textWidth);
            float height = Padding + textHeight + ButtonGap + ButtonHeight + Padding;
            var area = new Rect((Screen.width - Width) / 2f, Top, Width, height);

            GUI.depth = -1000; // above the game's own IMGUI, if any
            GUI.Box(area, GUIContent.none, _boxStyle);
            GUI.Label(new Rect(area.x + Padding, area.y + Padding, textWidth, textHeight), _message, _textStyle);

            var button = new Rect(area.xMax - Padding - ButtonWidth, area.yMax - Padding - ButtonHeight, ButtonWidth, ButtonHeight);
            if (GUI.Button(button, "OK"))
            {
                Settings.DismissedVersionWarning.Value = _gameVersion;
                Destroy(gameObject);
            }
        }

        // GUI.skin is only valid inside OnGUI, so the styles are built on the first call.
        private void CreateStyles()
        {
            _backgroundTexture = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
            _backgroundTexture.SetPixel(0, 0, Background);
            _backgroundTexture.Apply();

            _boxStyle = new GUIStyle(GUI.skin.box);
            _boxStyle.normal.background = _backgroundTexture;
            _textStyle = new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = FontSize, richText = true };
            _textStyle.normal.textColor = Color.white;
        }

        private void OnDestroy()
        {
            if (_backgroundTexture != null)
                Destroy(_backgroundTexture);
        }
    }
}
