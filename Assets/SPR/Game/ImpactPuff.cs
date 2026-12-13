using UnityEngine;

namespace SPR.Game
{
    /// <summary>Greybox impact signature: a dust puff in dirt, a spark flash on steel.</summary>
    public class ImpactPuff : MonoBehaviour
    {
        float _age, _life, _maxSize;
        Transform _t;

        public static void Spawn(Vector3 point, bool steel)
        {
            var go = Prim.Make(PrimitiveType.Sphere, steel ? "Steel splash" : "Dust", null, point, Vector3.one * 0.05f,
                               steel ? new Color(1f, 0.8f, 0.4f) : new Color(0.55f, 0.47f, 0.35f));
            var p = go.AddComponent<ImpactPuff>();
            p._t = go.transform;
            p._life = steel ? 0.25f : 0.9f;
            p._maxSize = steel ? 0.35f : 0.9f;
        }

        void Update()
        {
            _age += Time.deltaTime;
            float k = _age / _life;
            _t.localScale = Vector3.one * Mathf.Lerp(0.05f, _maxSize, Mathf.Sqrt(Mathf.Clamp01(k)));
            _t.position += Vector3.up * Time.deltaTime * 0.4f;
            if (k >= 1f) Destroy(gameObject);
        }
    }
}
