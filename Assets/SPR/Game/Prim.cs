using System.Collections.Generic;
using UnityEngine;

namespace SPR.Game
{
    /// <summary>Greybox helpers: builds coloured primitives at runtime so the prototype needs no art assets.</summary>
    public static class Prim
    {
        static Shader _lit, _unlit;
        static readonly Dictionary<(Color, float, float), Material> _litCache = new Dictionary<(Color, float, float), Material>();

        /// <summary>Shared material per colour (use for static greybox parts).</summary>
        public static Material LitShared(Color c, float smoothness = 0.25f, float metallic = 0f)
        {
            var key = (c, smoothness, metallic);
            if (!_litCache.TryGetValue(key, out var m) || m == null) _litCache[key] = m = Lit(c, smoothness, metallic);
            return m;
        }

        public static Material Lit(Color c, float smoothness = 0.25f, float metallic = 0f)
        {
            if (_lit == null) _lit = Shader.Find("HDRP/Lit");
            if (_lit == null) _lit = Shader.Find("Standard");
            var m = new Material(_lit);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            m.color = c;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            return m;
        }

        public static Material Unlit(Color c)
        {
            if (_unlit == null) _unlit = Shader.Find("HDRP/Unlit");
            if (_unlit == null) _unlit = Shader.Find("Unlit/Color");
            var m = new Material(_unlit);
            if (m.HasProperty("_UnlitColor")) m.SetColor("_UnlitColor", c);
            m.color = c;
            return m;
        }

        public static void SetColor(Renderer r, Color c)
        {
            var m = r.material;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            m.color = c;
        }

        /// <summary>Box with its size in metres.</summary>
        public static GameObject Box(string name, Transform parent, Vector3 localPos, Vector3 size, Color c,
                                     Quaternion? localRot = null, bool collider = false)
        {
            return Make(PrimitiveType.Cube, name, parent, localPos, size, c, localRot, collider);
        }

        /// <summary>Cylinder whose axis runs along local Z (forward), diameter and length in metres.</summary>
        public static GameObject TubeZ(string name, Transform parent, Vector3 localPos, float diameter, float length,
                                       Color c, bool collider = false)
        {
            return Make(PrimitiveType.Cylinder, name, parent, localPos, new Vector3(diameter, length * 0.5f, diameter), c,
                        Quaternion.Euler(90f, 0f, 0f), collider);
        }

        /// <summary>Cylinder whose axis runs along local X (sideways).</summary>
        public static GameObject TubeX(string name, Transform parent, Vector3 localPos, float diameter, float length,
                                       Color c, bool collider = false)
        {
            return Make(PrimitiveType.Cylinder, name, parent, localPos, new Vector3(diameter, length * 0.5f, diameter), c,
                        Quaternion.Euler(0f, 0f, 90f), collider);
        }

        /// <summary>Cylinder standing upright along local Y.</summary>
        public static GameObject TubeY(string name, Transform parent, Vector3 localPos, float diameter, float length,
                                       Color c, bool collider = false)
        {
            return Make(PrimitiveType.Cylinder, name, parent, localPos, new Vector3(diameter, length * 0.5f, diameter), c,
                        Quaternion.identity, collider);
        }

        public static GameObject Make(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale,
                                      Color c, Quaternion? localRot = null, bool collider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot ?? Quaternion.identity;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = LitShared(c);
            if (!collider) Object.Destroy(go.GetComponent<Collider>());
            return go;
        }
    }
}
