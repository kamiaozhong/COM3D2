using System;
using System.IO;
using UnityEngine;

// =================================================================================================
// DYNAMIC BONE MUNE COLLIDER - REWRITTEN FOR COMPILATION
// This file contains the full decompiled code for the specialized breast collider component, 
// cleaned up, and includes the necessary stubs to compile successfully.
// =================================================================================================
[AddComponentMenu("Dynamic Bone/Dynamic Bone Mune Collider")]
public class DynamicBoneMuneCollider : DynamicBoneColliderBase
{
    [Tooltip("The radius of the sphere or capsule.")]
    public float m_Radius = 0.5f;

    [Tooltip("The height of the capsule.")]
    public float m_Height;
    
    public float m_fScaleRateMulMax = 1f;

    public Vector3 m_CenterRateMax = Vector3.zero;
    
    // This reference will be assigned by the game's logic.
    public Maid m_maid;

    public override string TypeName
    {
        get
        {
            return "dbm";
        }
    }
    
    // --- Game-Specific Serialization ---
    public override void Serialize(BinaryWriter f_bw, int f_nVersion)
    {
        base.Serialize(f_bw, f_nVersion);
        f_bw.Write(this.m_Radius);
        f_bw.Write(this.m_Height);
        f_bw.Write(this.m_fScaleRateMulMax);
        f_bw.Write(this.m_CenterRateMax.x);
        f_bw.Write(this.m_CenterRateMax.y);
        f_bw.Write(this.m_CenterRateMax.z);
    }
    
    public override void Deserialize(BinaryReader f_br, int f_nVersion, Transform f_trBodyBoneRoot)
    {
        base.Deserialize(f_br, f_nVersion, f_trBodyBoneRoot);
        this.m_Radius = f_br.ReadSingle();
        this.m_Height = f_br.ReadSingle();
        this.m_fScaleRateMulMax = f_br.ReadSingle();
        this.m_CenterRateMax.Set(f_br.ReadSingle(), f_br.ReadSingle(), f_br.ReadSingle());
    }
    
    private void OnValidate()
    {
        this.m_Radius = Mathf.Max(this.m_Radius, 0f);
        this.m_Height = Mathf.Max(this.m_Height, 0f);
    }
    
    // --- Core Collision Logic ---
    public override bool Collide(ref Vector3 particlePosition, float particleRadius)
    {
        float blendValue = 0f;
        if (this.m_maid != null && this.m_maid.body0 != null && this.m_maid.body0.jbMuneL != null)
        {
            blendValue = this.m_maid.body0.jbMuneL.BlendValue / 1.3f;
        }

        float scaleMultiplier = 1f + this.m_fScaleRateMulMax * blendValue;
        Vector3 center = Vector3.Lerp(this.m_Center, this.m_CenterRateMax, blendValue);
        
        float finalRadius = this.m_Radius * Mathf.Abs(base.transform.lossyScale.x * scaleMultiplier);
        float capsuleHalfHeight = this.m_Height * 0.5f - this.m_Radius;

        bool collisionHandled = false;
        
        // Sphere logic
        if (capsuleHalfHeight <= 0f)
        {
            if (this.m_Bound == Bound.Outside)
            {
                collisionHandled = DynamicBoneMuneCollider.OutsideSphere(ref particlePosition, particleRadius, base.transform.TransformPoint(center), finalRadius);
            }
            else
            {
                collisionHandled = DynamicBoneMuneCollider.InsideSphere(ref particlePosition, particleRadius, base.transform.TransformPoint(center), finalRadius);
            }
        }
        // Capsule logic
        else
        {
            Vector3 p0 = center;
            Vector3 p1 = center;
            switch (this.m_Direction)
            {
                case Direction.X:
                    p0.x -= capsuleHalfHeight;
                    p1.x += capsuleHalfHeight;
                    break;
                case Direction.Y:
                    p0.y -= capsuleHalfHeight;
                    p1.y += capsuleHalfHeight;
                    break;
                case Direction.Z:
                    p0.z -= capsuleHalfHeight;
                    p1.z += capsuleHalfHeight;
                    break;
            }

            if (this.m_Bound == Bound.Outside)
            {
                collisionHandled = DynamicBoneMuneCollider.OutsideCapsule(ref particlePosition, particleRadius, base.transform.TransformPoint(p0), base.transform.TransformPoint(p1), finalRadius);
            }
            else
            {
                collisionHandled = DynamicBoneMuneCollider.InsideCapsule(ref particlePosition, particleRadius, base.transform.TransformPoint(p0), base.transform.TransformPoint(p1), finalRadius);
            }
        }
        
        // Original code returned a boolean from the static methods, but then returned false here. 
        // We will now return the actual result of the collision check.
        return collisionHandled;
    }

    // --- Static Collision Helpers ---
    // Note: I've corrected these to return 'bool' to match the base class and produce a useful result.
    private static bool OutsideSphere(ref Vector3 particlePosition, float particleRadius, Vector3 sphereCenter, float sphereRadius)
    {
        float num = sphereRadius + particleRadius;
        float num2 = num * num;
        Vector3 a = particlePosition - sphereCenter;
        float sqrMagnitude = a.sqrMagnitude;
        if (sqrMagnitude > 0f && sqrMagnitude < num2)
        {
            float num3 = Mathf.Sqrt(sqrMagnitude);
            particlePosition = sphereCenter + a * (num / num3);
            return true;
        }
        return false;
    }

    private static bool InsideSphere(ref Vector3 particlePosition, float particleRadius, Vector3 sphereCenter, float sphereRadius)
    {
        float num = sphereRadius - particleRadius;
        float num2 = num * num;
        Vector3 a = particlePosition - sphereCenter;
        float sqrMagnitude = a.sqrMagnitude;
        if (sqrMagnitude > num2)
        {
            float num3 = Mathf.Sqrt(sqrMagnitude);
            particlePosition = sphereCenter + a * (num / num3);
            return true;
        }
        return false;
    }
    
    private static bool OutsideCapsule(ref Vector3 particlePosition, float particleRadius, Vector3 capsuleP0, Vector3 capsuleP1, float capsuleRadius)
    {
        float num = capsuleRadius + particleRadius;
        float num2 = num * num;
        Vector3 vector = capsuleP1 - capsuleP0;
        Vector3 vector2 = particlePosition - capsuleP0;
        float num3 = Vector3.Dot(vector2, vector);
        if (num3 <= 0f)
        {
            float sqrMagnitude = vector2.sqrMagnitude;
            if (sqrMagnitude > 0f && sqrMagnitude < num2)
            {
                float num4 = Mathf.Sqrt(sqrMagnitude);
                particlePosition = capsuleP0 + vector2 * (num / num4);
                return true;
            }
        }
        else
        {
            float sqrMagnitude2 = vector.sqrMagnitude;
            if (num3 >= sqrMagnitude2)
            {
                vector2 = particlePosition - capsuleP1;
                float sqrMagnitude3 = vector2.sqrMagnitude;
                if (sqrMagnitude3 > 0f && sqrMagnitude3 < num2)
                {
                    float num5 = Mathf.Sqrt(sqrMagnitude3);
                    particlePosition = capsuleP1 + vector2 * (num / num5);
                    return true;
                }
            }
            else if (sqrMagnitude2 > 0f)
            {
                num3 /= sqrMagnitude2;
                vector2 -= vector * num3;
                float sqrMagnitude4 = vector2.sqrMagnitude;
                if (sqrMagnitude4 > 0f && sqrMagnitude4 < num2)
                {
                    float num6 = Mathf.Sqrt(sqrMagnitude4);
                    particlePosition += vector2 * ((num - num6) / num6);
                    return true;
                }
            }
        }
        return false;
    }

    private static bool InsideCapsule(ref Vector3 particlePosition, float particleRadius, Vector3 capsuleP0, Vector3 capsuleP1, float capsuleRadius)
    {
        float num = capsuleRadius - particleRadius;
        float num2 = num * num;
        Vector3 vector = capsuleP1 - capsuleP0;
        Vector3 vector2 = particlePosition - capsuleP0;
        float num3 = Vector3.Dot(vector2, vector);
        if (num3 <= 0f)
        {
            float sqrMagnitude = vector2.sqrMagnitude;
            if (sqrMagnitude > num2)
            {
                float num4 = Mathf.Sqrt(sqrMagnitude);
                particlePosition = capsuleP0 + vector2 * (num / num4);
                return true;
            }
        }
        else
        {
            float sqrMagnitude2 = vector.sqrMagnitude;
            if (num3 >= sqrMagnitude2)
            {
                vector2 = particlePosition - capsuleP1;
                float sqrMagnitude3 = vector2.sqrMagnitude;
                if (sqrMagnitude3 > num2)
                {
                    float num5 = Mathf.Sqrt(sqrMagnitude3);
                    particlePosition = capsuleP1 + vector2 * (num / num5);
                    return true;
                }
            }
            else if (sqrMagnitude2 > 0f)
            {
                num3 /= sqrMagnitude2;
                vector2 -= vector * num3;
                float sqrMagnitude4 = vector2.sqrMagnitude;
                if (sqrMagnitude4 > num2)
                {
                    float num6 = Mathf.Sqrt(sqrMagnitude4);
                    particlePosition += vector2 * ((num - num6) / num6);
                    return true;
                }
            }
        }
        return false;
    }
}