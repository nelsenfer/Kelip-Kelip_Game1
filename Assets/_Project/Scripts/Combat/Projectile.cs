using UnityEngine;

namespace ArnoldsGambit
{
    public class Projectile : MonoBehaviour
    {
        private UnitAgent _target;
        private float _damage;
        private float _speed;
        private bool _isCounterHit;
        private Vector3 _lastTargetPos;

        public static void Spawn(Vector3 origin, UnitAgent target, float damage, float speed, bool isCounterHit, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "ArrowProjectile";
            Destroy(go.GetComponent<Collider>());
            go.transform.position = origin;
            go.transform.localScale = new Vector3(0.08f, 0.08f, 0.42f);

            Renderer r = go.GetComponent<Renderer>();
            if (r != null) r.material.color = color;

            Projectile proj = go.AddComponent<Projectile>();
            proj._target = target;
            proj._damage = damage;
            proj._speed = speed;
            proj._isCounterHit = isCounterHit;
            proj._lastTargetPos = target.transform.position + Vector3.up * 0.5f;
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Battle)
            {
                Destroy(gameObject);
                return;
            }

            if (_target != null && _target.IsAlive)
            {
                _lastTargetPos = _target.transform.position + Vector3.up * 0.5f;
            }

            Vector3 dir = _lastTargetPos - transform.position;
            float distThisFrame = _speed * Time.deltaTime;

            if (dir.sqrMagnitude <= distThisFrame * distThisFrame || dir.magnitude < 0.15f)
            {
                if (_target != null && _target.IsAlive)
                {
                    _target.TakeDamage(_damage, _isCounterHit);
                }
                Destroy(gameObject);
                return;
            }

            transform.position += dir.normalized * distThisFrame;
            transform.rotation = Quaternion.LookRotation(dir.normalized);
        }
    }
}
