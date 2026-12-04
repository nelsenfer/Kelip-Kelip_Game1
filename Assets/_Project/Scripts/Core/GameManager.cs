using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArnoldsGambit
{
    public enum GameState
    {
        Setup,
        Battle,
        Result
    }

    public enum BattleOutcome
    {
        None,
        WinLoseToWin,       // Semua unit pemain mati + Syarat Raja terpenuhi
        LoseAccidentalWin,  // Semua musuh mati duluan (Kesepakatan batal!)
        LoseCaughtTraitor   // Semua unit pemain mati + Syarat Raja GAGAL (Ketahuan!)
    }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("References")]
        public BoardManager boardManager;

        [Header("Levels")]
        public List<LevelDataSO> levels = new List<LevelDataSO>();
        public int currentLevelIndex = 0;

        public GameState CurrentState { get; private set; } = GameState.Setup;
        public BattleOutcome CurrentOutcome { get; private set; } = BattleOutcome.None;

        public float BattleElapsedTime { get; private set; }
        public int EnemiesKilled { get; private set; }
        public bool CommanderKilled { get; private set; }
        public bool IsFastForward { get; private set; }

        public LevelDataSO CurrentLevel =>
            (levels != null && levels.Count > 0 && currentLevelIndex >= 0 && currentLevelIndex < levels.Count)
                ? levels[currentLevelIndex]
                : null;

        public event Action OnStateChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            LoadCurrentLevel();
        }

        private void Update()
        {
            if (CurrentState == GameState.Battle)
            {
                BattleElapsedTime += Time.deltaTime;
            }
        }

        public void LoadCurrentLevel()
        {
            Time.timeScale = 1f;
            IsFastForward = false;
            CurrentState = GameState.Setup;
            CurrentOutcome = BattleOutcome.None;
            BattleElapsedTime = 0f;
            EnemiesKilled = 0;
            CommanderKilled = false;

            if (boardManager != null)
            {
                boardManager.LoadLevel(CurrentLevel);
            }

            OnStateChanged?.Invoke();
        }

        public void NotifyDeploymentChanged()
        {
            OnStateChanged?.Invoke();
        }

        public bool CanStartBattle()
        {
            return CurrentState == GameState.Setup &&
                   boardManager != null &&
                   boardManager.AreAllPlayerUnitsDeployed();
        }

        public void StartBattle()
        {
            if (!CanStartBattle()) return;

            CurrentState = GameState.Battle;
            CurrentOutcome = BattleOutcome.None;
            BattleElapsedTime = 0f;
            EnemiesKilled = 0;
            CommanderKilled = false;

            OnStateChanged?.Invoke();
        }

        public void ToggleSpeed()
        {
            if (CurrentState != GameState.Battle) return;
            IsFastForward = !IsFastForward;
            Time.timeScale = IsFastForward ? 2f : 1f;
            OnStateChanged?.Invoke();
        }

        public void ResetLevel()
        {
            LoadCurrentLevel();
        }

        public void NextLevel()
        {
            if (levels == null || levels.Count == 0) return;
            currentLevelIndex = (currentLevelIndex + 1) % levels.Count;
            LoadCurrentLevel();
        }

        public void PrevLevel()
        {
            if (levels == null || levels.Count == 0) return;
            currentLevelIndex = (currentLevelIndex - 1 + levels.Count) % levels.Count;
            LoadCurrentLevel();
        }

        public IReadOnlyList<UnitAgent> GetOpposingUnits(Team myTeam)
        {
            return (myTeam == Team.Player) ? boardManager.EnemyUnits : boardManager.PlayerUnits;
        }

        public IReadOnlyList<UnitAgent> GetFriendlyUnits(Team myTeam)
        {
            return (myTeam == Team.Player) ? boardManager.PlayerUnits : boardManager.EnemyUnits;
        }

        public bool IsKingConditionMet()
        {
            LevelDataSO level = CurrentLevel;
            if (level == null) return true;

            switch (level.conditionType)
            {
                case KingConditionType.MinEnemyKills:
                    return EnemiesKilled >= Mathf.RoundToInt(level.conditionTargetValue);
                case KingConditionType.MinSurviveSeconds:
                    return BattleElapsedTime >= level.conditionTargetValue;
                case KingConditionType.KillCommander:
                    return CommanderKilled;
                default:
                    return true;
            }
        }

        public string GetKingConditionProgressText()
        {
            LevelDataSO level = CurrentLevel;
            if (level == null) return "Tidak ada level";

            switch (level.conditionType)
            {
                case KingConditionType.MinEnemyKills:
                    return $"Musuh Terbunuh: {EnemiesKilled} / {Mathf.RoundToInt(level.conditionTargetValue)}";
                case KingConditionType.MinSurviveSeconds:
                    return $"Bertahan: {BattleElapsedTime:0.0}s / {level.conditionTargetValue:0.0}s";
                case KingConditionType.KillCommander:
                    return CommanderKilled ? "Komandan Musuh: TEWAS" : "Komandan Musuh: HIDUP";
                default:
                    return "";
            }
        }

        public void OnUnitDied(UnitAgent deadUnit)
        {
            if (CurrentState != GameState.Battle) return;

            if (deadUnit.Team == Team.Enemy)
            {
                EnemiesKilled++;
                if (deadUnit.Stats != null && deadUnit.Stats.unitType == UnitType.Commander)
                {
                    CommanderKilled = true;
                }
            }

            EvaluateBattleEnd();
        }

        private void EvaluateBattleEnd()
        {
            int alivePlayers = CountAlive(boardManager.PlayerUnits);
            int aliveEnemies = CountAlive(boardManager.EnemyUnits);

            // Outcome 2: Semua musuh mati duluan -> Malah Menang!
            if (aliveEnemies == 0)
            {
                EndBattle(BattleOutcome.LoseAccidentalWin);
                return;
            }

            // Outcome 1 atau 3: Semua pasukan pemain habis
            if (alivePlayers == 0)
            {
                if (IsKingConditionMet())
                    EndBattle(BattleOutcome.WinLoseToWin);
                else
                    EndBattle(BattleOutcome.LoseCaughtTraitor);
            }
        }

        private void EndBattle(BattleOutcome outcome)
        {
            CurrentState = GameState.Result;
            CurrentOutcome = outcome;
            Time.timeScale = 1f;
            IsFastForward = false;
            OnStateChanged?.Invoke();
        }

        private static int CountAlive(IReadOnlyList<UnitAgent> units)
        {
            int count = 0;
            for (int i = 0; i < units.Count; i++)
            {
                if (units[i] != null && units[i].IsAlive) count++;
            }
            return count;
        }
    }
}
