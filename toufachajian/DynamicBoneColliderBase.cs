using System;
using System.IO;
using UnityEngine;

// =================================================================================================
// DYNAMIC BONE COLLIDER BASE - FINAL, CLEAN, NO DUPLICATES VERSION
// =================================================================================================
    public abstract class DynamicBoneColliderBase : MonoBehaviour
    {
        [Tooltip("The axis of the capsule's height.")]
        public Direction m_Direction = Direction.Y;

        [Tooltip("The center of the sphere or capsule, in the object's local space.")]
        public Vector3 m_Center = Vector3.zero;

        [Tooltip("Constrain bones to outside bound or inside bound.")]
        public Bound m_Bound;

        public enum Direction
        {
            X,
            Y,
            Z
        }

        public enum Bound
        {
            Outside,
            Inside
        }
        
        public virtual string TypeName { get { return string.Empty; } }
        
        public virtual bool Collide(ref Vector3 particlePosition, float particleRadius) { return false; }
        
        public virtual void Serialize(BinaryWriter f_bw, int f_nVersion)
        {
            if (base.transform.parent != null && base.transform.name.IndexOf("_HIT_", StringComparison.Ordinal) != 0)
            {
                NDebug.MessageBox("確認", base.transform.name + " 名の先頭に _HIT_ を付加して保存します。");
                base.transform.name = "_HIT_" + base.transform.name;
            }
            f_bw.Write(base.transform.parent != null ? base.transform.parent.name : string.Empty);
            f_bw.Write(base.transform.name);
            f_bw.Write(base.transform.localPosition.x);
            f_bw.Write(base.transform.localPosition.y);
            f_bw.Write(base.transform.localPosition.z);
            f_bw.Write(base.transform.localRotation.x);
            f_bw.Write(base.transform.localRotation.y);
            f_bw.Write(base.transform.localRotation.z);
            f_bw.Write(base.transform.localRotation.w);
            f_bw.Write(base.transform.localScale.x);
            f_bw.Write(base.transform.localScale.y);
            f_bw.Write(base.transform.localScale.z);
            f_bw.Write((int)this.m_Direction);
            f_bw.Write(this.m_Center.x);
            f_bw.Write(this.m_Center.y);
            f_bw.Write(this.m_Center.z);
            f_bw.Write((int)this.m_Bound);
        }
        
        public virtual void Deserialize(BinaryReader f_br, int f_nVersion, Transform f_trBodyBoneRoot)
        {
            string parentName = f_br.ReadString();
            Transform parentTransform = CMT.SearchObjName(f_trBodyBoneRoot, parentName, true);
            if (parentTransform == null)
            {
                NDebug.Assert("物理体親ボーンがありません。", false);
                parentTransform = f_trBodyBoneRoot; 
            }
            base.transform.SetParent(parentTransform, false);
            base.transform.name = f_br.ReadString();
            base.transform.localPosition = new Vector3(f_br.ReadSingle(), f_br.ReadSingle(), f_br.ReadSingle());
            base.transform.localRotation = new Quaternion(f_br.ReadSingle(), f_br.ReadSingle(), f_br.ReadSingle(), f_br.ReadSingle());
            base.transform.localScale = new Vector3(f_br.ReadSingle(), f_br.ReadSingle(), f_br.ReadSingle());
            this.m_Direction = (Direction)f_br.ReadInt32();
            this.m_Center.Set(f_br.ReadSingle(), f_br.ReadSingle(), f_br.ReadSingle());
            this.m_Bound = (Bound)f_br.ReadInt32();
        }
    }