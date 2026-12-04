using UnityEngine;

namespace ArnoldsGambit
{
    public enum UnitType
    {
        Spearman,   // Tombak (Counter Kavaleri)
        Cavalry,    // Kavaleri (Counter Pemanah)
        Archer,     // Pemanah (Counter Tombak)
        Commander   // Komandan / Queen (Netral, Target Spesial)
    }

    public enum Team
    {
        Player,
        Enemy
    }

    [CreateAssetMenu(fileName = "NewUnitStats", menuName = "Arnold's Gambit/Unit Stats")]
    public class UnitStatsSO : ScriptableObject
    {
        [Header("Identity")]
        public string unitName = "Spearman";
        public UnitType unitType = UnitType.Spearman;

        [Header("Combat Stats (Deterministic, No RNG)")]
        public float maxHP = 120f;
        public float attackDamage = 20f;
        public float attackRange = 1.2f;
        public float attackInterval = 1.2f;
        public float moveSpeed = 1.8f;

        [Header("RPS Counter")]
        public float counterMultiplier = 2.0f;

        [Header("Ranged Settings")]
        public bool isRanged = false;
        public float projectileSpeed = 12f;

        [Header("Visual (Optional for Prototype)")]
        public GameObject modelPrefab;
        public Vector3 primitiveScale = new Vector3(0.55f, 1.0f, 0.55f);

        /// <summary>
        /// Kavaleri > Pemanah > Tombak > Kavaleri.
        /// Mengembalikan counterMultiplier jika attacker meng-counter defender, selain itu 1.0f.
        /// </summary>
        public float GetDamageMultiplierAgainst(UnitType targetType)
        {
            bool isCounter =
                (unitType == UnitType.Cavalry && targetType == UnitType.Archer) ||
                (unitType == UnitType.Archer && targetType == UnitType.Spearman) ||
                (unitType == UnitType.Spearman && targetType == UnitType.Cavalry);

            return isCounter ? counterMultiplier : 1f;
        }
    }
}
