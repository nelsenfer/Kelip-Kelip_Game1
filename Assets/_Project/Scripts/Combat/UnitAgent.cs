using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ArnoldsGambit
{
    public class UnitAgent : MonoBehaviour
    {
        public UnitStatsSO Stats { get; private set; }
        public Team Team { get; private set; }
        public GridTile CurrentTile { get; private set; }
        public float CurrentHP { get; private set; }
        public bool IsAlive { get; private set; } = true;

        private Transform _visualRoot;
        private readonly List<Renderer> _renderers = new List<Renderer>();
        private readonly List<Color> _originalColors = new List<Color>();
        private Collider _unitCollider;

        // Simple 3D World HP Bar
        private Transform _hpBarRoot;
        private Transform _hpBarFill;
        private Color _baseTeamColor;

        private float _attackCooldown;
        private UnitAgent _lockedTarget;
        private Coroutine _lungeCoroutine;
        private Coroutine _flashCoroutine;

        private const float SeparationRadius = 0.72f;
        private const float SeparationStrength = 1.6f;

        private static readonly Color PlayerColor = new Color(0.18f, 0.45f, 0.88f);
        private static readonly Color EnemyColor = new Color(0.85f, 0.22f, 0.22f);
        private static readonly Color CommanderAccent = new Color(0.95f, 0.78f, 0.18f);

        public void Initialize(UnitStatsSO stats, Team team, GridTile startTile)
        {
            Stats = stats;
            Team = team;
            CurrentHP = stats.maxHP;
            IsAlive = true;
            _attackCooldown = 0.2f; // Sedikit delay awal agar tidak serentak di frame 0
            _baseTeamColor = (team == Team.Player) ? PlayerColor : EnemyColor;

            BuildVisuals();
            BuildWorldHPBar();
            SnapToTile(startTile);

            // Face opposing side
            transform.rotation = Quaternion.Euler(0f, team == Team.Player ? 0f : 180f, 0f);
        }

        private void BuildVisuals()
        {
            _visualRoot = new GameObject("Visual").transform;
            _visualRoot.SetParent(transform, false);

            // Add collider on root for easy drag & drop raycasting
            BoxCollider col = gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.55f, 0f);
            col.size = new Vector3(0.8f, 1.1f, 0.8f);
            _unitCollider = col;

            if (Stats.modelPrefab != null)
            {
                GameObject model = Instantiate(Stats.modelPrefab, _visualRoot);
                model.transform.localPosition = Vector3.zero;
                foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
                {
                    _renderers.Add(r);
                    _originalColors.Add(r.material.color);
                }
                return;
            }

            // Placeholder low-poly chess silhouettes so prototype is immediately readable
            switch (Stats.unitType)
            {
                case UnitType.Spearman:
                    CreatePart(PrimitiveType.Cylinder, new Vector3(0f, 0.45f, 0f), new Vector3(0.48f, 0.45f, 0.48f), _baseTeamColor);
                    CreatePart(PrimitiveType.Sphere, new Vector3(0f, 0.98f, 0f), new Vector3(0.32f, 0.32f, 0.32f), _baseTeamColor);
                    // Spear shaft
                    CreatePart(PrimitiveType.Cube, new Vector3(0.28f, 0.75f, 0.15f), new Vector3(0.06f, 1.35f, 0.06f), new Color(0.82f, 0.82f, 0.85f));
                    break;

                case UnitType.Cavalry:
                    CreatePart(PrimitiveType.Cube, new Vector3(0f, 0.4f, 0f), new Vector3(0.45f, 0.55f, 0.78f), _baseTeamColor);
                    CreatePart(PrimitiveType.Cube, new Vector3(0f, 0.82f, 0.25f), new Vector3(0.34f, 0.42f, 0.38f), _baseTeamColor);
                    break;

                case UnitType.Archer:
                    CreatePart(PrimitiveType.Capsule, new Vector3(0f, 0.5f, 0f), new Vector3(0.42f, 0.5f, 0.42f), _baseTeamColor);
                    // Bow arc bar
                    CreatePart(PrimitiveType.Cube, new Vector3(0f, 0.65f, 0.32f), new Vector3(0.55f, 0.08f, 0.08f), new Color(0.55f, 0.35f, 0.18f));
                    break;

                case UnitType.Commander:
                    CreatePart(PrimitiveType.Cylinder, new Vector3(0f, 0.6f, 0f), new Vector3(0.62f, 0.6f, 0.62f), _baseTeamColor);
                    CreatePart(PrimitiveType.Cube, new Vector3(0f, 1.32f, 0f), new Vector3(0.42f, 0.28f, 0.42f), CommanderAccent);
                    break;
            }
        }

        private void CreatePart(PrimitiveType type, Vector3 localPos, Vector3 localScale, Color color)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            Destroy(part.GetComponent<Collider>());
            part.transform.SetParent(_visualRoot, false);
            part.transform.localPosition = localPos;
            part.transform.localScale = localScale;

            Renderer r = part.GetComponent<Renderer>();
            if (r != null)
            {
                r.material.color = color;
                _renderers.Add(r);
                _originalColors.Add(color);
            }
        }

        private void BuildWorldHPBar()
        {
            _hpBarRoot = new GameObject("HPBar").transform;
            _hpBarRoot.SetParent(transform, false);
            _hpBarRoot.localPosition = new Vector3(0f, 1.55f, 0f);

            GameObject bg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(bg.GetComponent<Collider>());
            bg.transform.SetParent(_hpBarRoot, false);
            bg.transform.localScale = new Vector3(0.85f, 0.1f, 0.04f);
            bg.GetComponent<Renderer>().material.color = new Color(0.12f, 0.12f, 0.12f);

            GameObject fill = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(fill.GetComponent<Collider>());
            fill.transform.SetParent(_hpBarRoot, false);
            fill.transform.localPosition = new Vector3(0f, 0f, -0.025f);
            fill.transform.localScale = new Vector3(0.8f, 0.07f, 0.03f);
            fill.GetComponent<Renderer>().material.color = (Team == Team.Player)
                ? new Color(0.25f, 0.85f, 0.4f)
                : new Color(0.95f, 0.3f, 0.25f);

            _hpBarFill = fill.transform;
        }

        public void SnapToTile(GridTile tile)
        {
            if (tile == null) return;
            CurrentTile = tile;
            tile.occupant = this;
            transform.position = tile.UnitSnapPosition;
        }

        public void SetColliderEnabled(bool enabled)
        {
            if (_unitCollider != null) _unitCollider.enabled = enabled;
        }

        private void Update()
        {
            // Keep HP bar facing camera
            if (_hpBarRoot != null && Camera.main != null && _hpBarRoot.gameObject.activeSelf)
            {
                _hpBarRoot.rotation = Camera.main.transform.rotation;
            }

            if (!IsAlive) return;
            if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Battle) return;

            if (_attackCooldown > 0f)
                _attackCooldown -= Time.deltaTime;

            // Sticky Target (Pin Lock): tetap kunci target yang sedang diserang selama masih hidup & dalam jangkauan
            UnitAgent target = null;
            if (_lockedTarget != null && _lockedTarget.IsAlive)
            {
                Vector3 toLocked = _lockedTarget.transform.position - transform.position;
                toLocked.y = 0f;
                if (toLocked.magnitude <= Stats.attackRange + 0.35f)
                {
                    target = _lockedTarget;
                }
            }

            if (target == null)
            {
                target = FindNearestEnemy();
                _lockedTarget = target;
            }

            if (target == null) return;

            Vector3 toTarget = target.transform.position - transform.position;
            toTarget.y = 0f;
            float dist = toTarget.magnitude;

            // Face target smoothly
            if (toTarget.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(toTarget.normalized);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 12f);
            }

            if (dist > Stats.attackRange)
            {
                // Move towards target + light separation so pieces don't stack
                Vector3 moveDir = toTarget.normalized + ComputeSeparation();
                moveDir.y = 0f;
                if (moveDir.sqrMagnitude > 0.001f)
                {
                    transform.position += moveDir.normalized * (Stats.moveSpeed * Time.deltaTime);
                }
            }
            else if (_attackCooldown <= 0f)
            {
                PerformAttack(target);
                _attackCooldown = Stats.attackInterval;
            }
        }

        private UnitAgent FindNearestEnemy()
        {
            IReadOnlyList<UnitAgent> enemies = GameManager.Instance.GetOpposingUnits(Team);
            UnitAgent nearest = null;
            float bestSqrDist = float.MaxValue;

            for (int i = 0; i < enemies.Count; i++)
            {
                UnitAgent candidate = enemies[i];
                if (candidate == null || !candidate.IsAlive) continue;

                float sqrDist = (candidate.transform.position - transform.position).sqrMagnitude;
                if (sqrDist < bestSqrDist)
                {
                    bestSqrDist = sqrDist;
                    nearest = candidate;
                }
            }

            return nearest;
        }

        private Vector3 ComputeSeparation()
        {
            Vector3 push = Vector3.zero;
            IReadOnlyList<UnitAgent> allies = GameManager.Instance.GetFriendlyUnits(Team);

            for (int i = 0; i < allies.Count; i++)
            {
                UnitAgent other = allies[i];
                if (other == null || other == this || !other.IsAlive) continue;

                Vector3 diff = transform.position - other.transform.position;
                diff.y = 0f;
                float dist = diff.magnitude;
                if (dist > 0.001f && dist < SeparationRadius)
                {
                    push += diff.normalized * ((SeparationRadius - dist) / SeparationRadius) * SeparationStrength;
                }
            }

            return push;
        }

        private void PerformAttack(UnitAgent target)
        {
            float mult = Stats.GetDamageMultiplierAgainst(target.Stats.unitType);
            float finalDamage = Stats.attackDamage * mult;
            bool isCounter = mult > 1.01f;

            if (Stats.isRanged)
            {
                Vector3 spawnPos = transform.position + Vector3.up * 0.7f + transform.forward * 0.35f;
                Color arrowColor = isCounter ? Color.yellow : Color.white;
                Projectile.Spawn(spawnPos, target, finalDamage, Stats.projectileSpeed, isCounter, arrowColor);
            }
            else
            {
                if (_lungeCoroutine != null) StopCoroutine(_lungeCoroutine);
                _lungeCoroutine = StartCoroutine(LungeTween());
                target.TakeDamage(finalDamage, isCounter);
            }
        }

        public void TakeDamage(float amount, bool isCounterHit)
        {
            if (!IsAlive) return;

            CurrentHP = Mathf.Max(0f, CurrentHP - amount);
            UpdateHPBarVisual();

            if (_flashCoroutine != null) StopCoroutine(_flashCoroutine);
            _flashCoroutine = StartCoroutine(HitFlashRoutine(isCounterHit ? Color.yellow : Color.white));

            if (CurrentHP <= 0f)
            {
                Die();
            }
        }

        private void UpdateHPBarVisual()
        {
            if (_hpBarFill == null) return;
            float ratio = Mathf.Clamp01(CurrentHP / Stats.maxHP);
            _hpBarFill.localScale = new Vector3(0.8f * ratio, 0.07f, 0.03f);
            _hpBarFill.localPosition = new Vector3(-0.4f * (1f - ratio), 0f, -0.025f);
        }

        private void Die()
        {
            IsAlive = false;
            SetColliderEnabled(false);
            if (_hpBarRoot != null) _hpBarRoot.gameObject.SetActive(false);

            StartCoroutine(TipOverRoutine());
            GameManager.Instance.OnUnitDied(this);
        }

        private IEnumerator LungeTween()
        {
            if (_visualRoot == null) yield break;
            float halfDur = 0.08f;
            float t = 0f;
            Vector3 start = Vector3.zero;
            Vector3 peak = new Vector3(0f, 0.08f, 0.32f);

            while (t < halfDur)
            {
                t += Time.deltaTime;
                _visualRoot.localPosition = Vector3.Lerp(start, peak, t / halfDur);
                yield return null;
            }

            t = 0f;
            while (t < halfDur)
            {
                t += Time.deltaTime;
                _visualRoot.localPosition = Vector3.Lerp(peak, start, t / halfDur);
                yield return null;
            }
            _visualRoot.localPosition = start;
        }

        private IEnumerator HitFlashRoutine(Color flashColor)
        {
            foreach (Renderer r in _renderers)
                if (r != null) r.material.color = flashColor;

            yield return new WaitForSeconds(0.08f);
            ApplyBaseColor();
        }

        private void ApplyBaseColor()
        {
            for (int i = 0; i < _renderers.Count; i++)
            {
                if (_renderers[i] == null) continue;
                _renderers[i].material.color = (i < _originalColors.Count) ? _originalColors[i] : _baseTeamColor;
            }
        }

        private IEnumerator TipOverRoutine()
        {
            if (_visualRoot == null) yield break;
            Quaternion startRot = _visualRoot.localRotation;
            Quaternion endRot = Quaternion.Euler(-85f, 0f, 0f);
            float dur = 0.25f;
            float t = 0f;

            while (t < dur)
            {
                t += Time.deltaTime;
                _visualRoot.localRotation = Quaternion.Slerp(startRot, endRot, t / dur);
                yield return null;
            }
            _visualRoot.localRotation = endRot;
        }
    }
}
