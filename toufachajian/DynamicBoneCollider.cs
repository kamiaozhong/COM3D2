using System;
using System.IO;
using UnityEngine;

// =================================================================================================
// DYNAMIC BONE COLLIDER - FINAL, CLEAN, NO DUPLICATES VERSION
// =================================================================================================

    [AddComponentMenu("Dynamic Bone/Dynamic Bone Collider")]
    public class DynamicBoneCollider : DynamicBoneColliderBase
    {
        [Tooltip("The radius of the sphere or capsule.")]
        public float m_Radius = 0.5f;

        [Tooltip("The height of the capsule.")]
        public float m_Height = 0;

        public override string TypeName
        {
            get { return "dbc"; }
        }

        public override void Serialize(BinaryWriter f_bw, int f_nVersion)
        {
            base.Serialize(f_bw, f_nVersion);
            f_bw.Write(this.m_Radius);
            f_bw.Write(this.m_Height);
        }

        public override void Deserialize(BinaryReader f_br, int f_nVersion, Transform f_trBodyBoneRoot)
        {
            base.Deserialize(f_br, f_nVersion, f_trBodyBoneRoot);
            this.m_Radius = f_br.ReadSingle();
            this.m_Height = f_br.ReadSingle();
        }

        private void OnValidate()
        {
            this.m_Radius = Mathf.Max(this.m_Radius, 0f);
            this.m_Height = Mathf.Max(this.m_Height, 0f);
        }

        public override bool Collide(ref Vector3 particlePosition, float particleRadius)
        {
            float num = this.m_Radius * Mathf.Abs(base.transform.lossyScale.x);
            float num2 = this.m_Height * 0.5f - this.m_Radius;

            if (num2 <= 0f) // Sphere
            {
                if (this.m_Bound == Bound.Outside)
                {
                    return OutsideSphere(ref particlePosition, particleRadius, base.transform.TransformPoint(this.m_Center), num);
                }
                return InsideSphere(ref particlePosition, particleRadius, base.transform.TransformPoint(this.m_Center), num);
            }
            else // Capsule
            {
                Vector3 center = this.m_Center;
                Vector3 center2 = this.m_Center;
                switch (this.m_Direction)
                {
                    case Direction.X: center.x -= num2; center2.x += num2; break;
                    case Direction.Y: center.y -= num2; center2.y += num2; break;
                    case Direction.Z: center.z -= num2; center2.z += num2; break;
                }
                if (this.m_Bound == Bound.Outside)
                {
                    return OutsideCapsule(ref particlePosition, particleRadius, base.transform.TransformPoint(center), base.transform.TransformPoint(center2), num);
                }
                return InsideCapsule(ref particlePosition, particleRadius, base.transform.TransformPoint(center), base.transform.TransformPoint(center2), num);
            }
        }

        private static bool OutsideSphere(ref Vector3 p, float pr, Vector3 sc, float sr)
        {
            float num = sr + pr; float num2 = num * num; Vector3 a = p - sc; float sm = a.sqrMagnitude;
            if (sm > 0f && sm < num2) { float m = Mathf.Sqrt(sm); p = sc + a * (num / m); return true; } return false;
        }

        private static bool InsideSphere(ref Vector3 p, float pr, Vector3 sc, float sr)
        {
            float num = sr - pr; float num2 = num * num; Vector3 a = p - sc; float sm = a.sqrMagnitude;
            if (sm > num2) { float m = Mathf.Sqrt(sm); p = sc + a * (num / m); return true; } return false;
        }

        private static bool OutsideCapsule(ref Vector3 p, float pr, Vector3 c0, Vector3 c1, float cr)
        {
            float num = cr + pr; float num2 = num * num; Vector3 v = c1 - c0; Vector3 v2 = p - c0; float d = Vector3.Dot(v2, v);
            if (d <= 0f) { float sm = v2.sqrMagnitude; if (sm > 0f && sm < num2) { float m = Mathf.Sqrt(sm); p = c0 + v2 * (num / m); return true; } }
            else { float sm2 = v.sqrMagnitude; if (d >= sm2) { v2 = p - c1; float sm3 = v2.sqrMagnitude; if (sm3 > 0f && sm3 < num2) { float m = Mathf.Sqrt(sm3); p = c1 + v2 * (num / m); return true; } }
            else if (sm2 > 0f) { d /= sm2; v2 -= v * d; float sm4 = v2.sqrMagnitude; if (sm4 > 0f && sm4 < num2) { float m = Mathf.Sqrt(sm4); p += v2 * ((num - m) / m); return true; } } } return false;
        }

        private static bool InsideCapsule(ref Vector3 p, float pr, Vector3 c0, Vector3 c1, float cr)
        {
            float num = cr - pr; float num2 = num * num; Vector3 v = c1 - c0; Vector3 v2 = p - c0; float d = Vector3.Dot(v2, v);
            if (d <= 0f) { float sm = v2.sqrMagnitude; if (sm > num2) { float m = Mathf.Sqrt(sm); p = c0 + v2 * (num / m); return true; } }
            else { float sm2 = v.sqrMagnitude; if (d >= sm2) { v2 = p - c1; float sm3 = v2.sqrMagnitude; if (sm3 > num2) { float m = Mathf.Sqrt(sm3); p = c1 + v2 * (num / m); return true; } }
            else if (sm2 > 0f) { d /= sm2; v2 -= v * d; float sm4 = v2.sqrMagnitude; if (sm4 > num2) { float m = Mathf.Sqrt(sm4); p += v2 * ((num - m) / m); return true; } } } return false;
        }
    }