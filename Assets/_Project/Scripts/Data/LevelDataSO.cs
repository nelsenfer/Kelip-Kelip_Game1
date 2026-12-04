using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArnoldsGambit
{
    public enum KingConditionType
    {
        MinEnemyKills,      // Bunuh minimal X unit musuh
        MinSurviveSeconds,  // Bertahan minimal X detik
        KillCommander       // Wajib bunuh unit bertipe Commander
    }

    [Serializable]
    public struct UnitPlacement
    {
        public UnitStatsSO unitStats;
        [Tooltip("Kolom 0..5 (kiri ke kanan)")]
        public int col;
        [Tooltip("Baris musuh untuk 6x6: 3..5 (3 = depan, 4 = tengah, 5 = belakang)")]
        public int row;
    }

    [CreateAssetMenu(fileName = "Level_01", menuName = "Arnold's Gambit/Level Data")]
    public class LevelDataSO : ScriptableObject
    {
        [Header("Level Info")]
        public string levelTitle = "Level 1: The First Misstep";
        [TextArea(2, 4)]
        public string arnoldBriefing = "Kirim pasukan ke arah yang salah... tapi pastikan Raja melihat pertarungan yang layak.";

        [Header("King's Requirement (Suspicion Safe Condition)")]
        public KingConditionType conditionType = KingConditionType.MinEnemyKills;
        [Tooltip("Jumlah kill minimal (MinEnemyKills) atau detik minimal (MinSurviveSeconds).")]
        public float conditionTargetValue = 1f;
        public string conditionDescription = "Bunuh minimal 1 unit musuh sebelum pasukanmu habis.";

        [Header("Enemy Formation (Rows 2..3, Cols 0..5)")]
        public List<UnitPlacement> enemyUnits = new List<UnitPlacement>();

        [Header("Player Roster (Spawned in Staging Slots)")]
        public List<UnitStatsSO> playerUnits = new List<UnitStatsSO>();
    }
}
