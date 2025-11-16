using System;
using System.IO;
using UnityEngine;

// =================================================================================================
// DYNAMIC BONE PLANE COLLIDER - FINAL CLEAN VERSION
// =================================================================================================
    [AddComponentMenu("Dynamic Bone/Dynamic Bone Plane Collider")]
    public class DynamicBonePlaneCollider : DynamicBoneColliderBase
    {
        public override string TypeName
        {
            get
            {
                return "dpc";
            }
        }
        
        // --- Game-Specific Serialization ---
        public override void Serialize(BinaryWriter f_bw, int f_nVersion)
        {
            base.Serialize(f_bw, f_nVersion);
        }
        
        public override void Deserialize(BinaryReader f_br, int f_nVersion, Transform f_trBodyBoneRoot)
        {
            base.Deserialize(f_br, f_nVersion, f_trBodyBoneRoot);
        }
        
        private void OnValidate()
        {
        }
        
        // --- Core Collision Logic ---
        public override bool Collide(ref Vector3 particlePosition, float particleRadius)
        {
            Vector3 planeNormal = Vector3.up;
            switch (this.m_Direction)
            {
                case Direction.X:
                    planeNormal = base.transform.right;
                    break;
                case Direction.Y:
                    planeNormal = base.transform.up;
                    break;
                case Direction.Z:
                    planeNormal = base.transform.forward;
                    break;
            }

            Vector3 pointOnPlane = base.transform.TransformPoint(this.m_Center);
            Plane plane = new Plane(planeNormal, pointOnPlane);
            
            float distanceToPoint = plane.GetDistanceToPoint(particlePosition);
            
            if (this.m_Bound == Bound.Outside)
            {
                if (distanceToPoint < 0f)
                {
                    particlePosition -= planeNormal * distanceToPoint;
                    return true;
                }
            }
            else
            {
                if (distanceToPoint > 0f)
                {
                    particlePosition -= planeNormal * distanceToPoint;
                    return true;
                }
            }
            
            return false;
        }
    }