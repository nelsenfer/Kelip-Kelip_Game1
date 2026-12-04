using UnityEngine;

namespace ArnoldsGambit
{
    /// <summary>
    /// HUD cepat berbasis OnGUI khusus untuk fase prototype & balancing.
    /// Di Hari 2 bisa diganti dengan uGUI Canvas tanpa mengubah logika GameManager.
    /// </summary>
    public class PrototypeHUD : MonoBehaviour
    {
        private GUIStyle _boxStyle;
        private GUIStyle _titleStyle;
        private GUIStyle _bodyStyle;
        private GUIStyle _buttonStyle;

        private void InitStyles()
        {
            if (_boxStyle != null) return;

            _boxStyle = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(12, 12, 10, 10)
            };

            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            _titleStyle.normal.textColor = Color.white;

            _bodyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                wordWrap = true
            };
            _bodyStyle.normal.textColor = new Color(0.92f, 0.92f, 0.92f);

            _buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold
            };
        }

        private void OnGUI()
        {
            if (GameManager.Instance == null) return;
            InitStyles();

            GameManager gm = GameManager.Instance;
            LevelDataSO level = gm.CurrentLevel;

            // 1. Top Center: Objective & King's Requirement Banner + Quick Level Switcher
            float bannerW = 580f;
            float bannerH = 96f;
            GUILayout.BeginArea(new Rect((Screen.width - bannerW) * 0.5f, 12f, bannerW, bannerH), _boxStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("< Prev", GUILayout.Width(68f), GUILayout.Height(26f)))
            {
                gm.PrevLevel();
            }
            string titleText = level != null
                ? $"[{gm.currentLevelIndex + 1}/{gm.levels.Count}] {level.levelTitle}"
                : "Arnold's Gambit (Prototype)";
            GUILayout.Label(titleText, _titleStyle);
            if (GUILayout.Button("Next >", GUILayout.Width(68f), GUILayout.Height(26f)))
            {
                gm.NextLevel();
            }
            GUILayout.EndHorizontal();
            if (level != null)
            {
                GUILayout.Label($"Syarat Raja: {level.conditionDescription}", _bodyStyle);
            }
            GUILayout.EndArea();

            // 2. Top Right: Suspicion / King Condition Status
            float statusW = 240f;
            float statusH = 82f;
            GUILayout.BeginArea(new Rect(Screen.width - statusW - 14f, 12f, statusW, statusH), _boxStyle);
            bool safe = gm.IsKingConditionMet();
            GUI.color = safe ? new Color(0.4f, 1f, 0.5f) : new Color(1f, 0.55f, 0.4f);
            GUILayout.Label(safe ? "SUSPICION: AMAN" : "SUSPICION: CURIGA", _titleStyle);
            GUI.color = Color.white;
            GUILayout.Label(gm.GetKingConditionProgressText(), _bodyStyle);
            GUILayout.EndArea();

            // 3. Bottom Left: Arnold's Briefing & RPS Cheat Sheet
            float leftW = 340f;
            float leftH = 110f;
            GUILayout.BeginArea(new Rect(14f, Screen.height - leftH - 14f, leftW, leftH), _boxStyle);
            GUILayout.Label("Jenderal Arnold:", _bodyStyle);
            GUILayout.Label(level != null ? $"\"{level.arnoldBriefing}\"" : "\"Pastikan kita kalah dengan elegan.\"", _bodyStyle);
            GUILayout.Label("RPS (2x DMG): Kavaleri > Pemanah > Tombak > Kavaleri", _bodyStyle);
            GUILayout.EndArea();

            // 4. Bottom Right: Action Buttons
            float rightW = 240f;
            float rightH = 128f;
            GUILayout.BeginArea(new Rect(Screen.width - rightW - 14f, Screen.height - rightH - 14f, rightW, rightH), _boxStyle);

            if (gm.CurrentState == GameState.Setup)
            {
                int deployed = gm.boardManager != null ? gm.boardManager.GetDeployedPlayerCount() : 0;
                int total = gm.boardManager != null ? gm.boardManager.PlayerUnits.Count : 0;
                GUILayout.Label($"Pasukan Terpasang: {deployed} / {total}", _bodyStyle);

                GUI.enabled = gm.CanStartBattle();
                if (GUILayout.Button("ORDER ATTACK", _buttonStyle, GUILayout.Height(40f)))
                {
                    gm.StartBattle();
                }
                GUI.enabled = true;
            }
            else if (gm.CurrentState == GameState.Battle)
            {
                string speedLabel = gm.IsFastForward ? "SPEED: 2x (Klik -> 1x)" : "SPEED: 1x (Klik -> 2x)";
                if (GUILayout.Button(speedLabel, _buttonStyle, GUILayout.Height(40f)))
                {
                    gm.ToggleSpeed();
                }
            }

            GUILayout.Space(6f);
            if (GUILayout.Button("RESET LEVEL", _buttonStyle, GUILayout.Height(32f)))
            {
                gm.ResetLevel();
            }
            GUILayout.EndArea();

            // 5. Center Overlay: Result Panel (3 Outcomes)
            if (gm.CurrentState == GameState.Result)
            {
                DrawResultOverlay(gm);
            }
        }

        private void DrawResultOverlay(GameManager gm)
        {
            float panelW = 460f;
            float panelH = 210f;
            Rect rect = new Rect((Screen.width - panelW) * 0.5f, (Screen.height - panelH) * 0.5f, panelW, panelH);

            GUILayout.BeginArea(rect, _boxStyle);

            string header = "";
            string desc = "";
            Color headerColor = Color.white;

            switch (gm.CurrentOutcome)
            {
                case BattleOutcome.WinLoseToWin:
                    header = "YOU WIN — LOSE TO WIN!";
                    desc = "Pasukanmu hancur dengan terhormat dan Raja tidak curiga sedikit pun.";
                    headerColor = new Color(0.4f, 1f, 0.5f);
                    break;
                case BattleOutcome.LoseAccidentalWin:
                    header = "GAME OVER — MALAH MENANG!";
                    desc = "Semua musuh tewas duluan. Kesepakatan rahasiamu batal!";
                    headerColor = new Color(1f, 0.78f, 0.3f);
                    break;
                case BattleOutcome.LoseCaughtTraitor:
                    header = "GAME OVER — KETAHUAN PENGKHIANAT!";
                    desc = "Pasukanmu habis, tapi Syarat Raja tidak terpenuhi. Kamu dicurigai!";
                    headerColor = new Color(1f, 0.38f, 0.38f);
                    break;
            }

            GUI.color = headerColor;
            GUILayout.Label(header, _titleStyle);
            GUI.color = Color.white;

            GUILayout.Space(8f);
            GUILayout.Label(desc, _bodyStyle);
            GUILayout.Label(gm.GetKingConditionProgressText(), _bodyStyle);
            GUILayout.FlexibleSpace();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("RETRY", _buttonStyle, GUILayout.Height(40f)))
            {
                gm.ResetLevel();
            }
            if (gm.CurrentOutcome == BattleOutcome.WinLoseToWin)
            {
                if (GUILayout.Button("NEXT LEVEL", _buttonStyle, GUILayout.Height(40f)))
                {
                    gm.NextLevel();
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.EndArea();
        }
    }
}
