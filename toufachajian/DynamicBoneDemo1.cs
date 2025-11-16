using System;
using UnityEngine;

// =================================================================================================
// DYNAMIC BONE DEMO 1 - FINAL CLEAN VERSION
// This file ONLY contains the DynamicBoneDemo1 class, wrapped in the correct namespace.
// This is the final version.
// =================================================================================================
    public class DynamicBoneDemo1 : MonoBehaviour
    {
        public GameObject m_Player;

        private void Update()
        {
            if (m_Player == null) return;

            this.m_Player.transform.Rotate(new Vector3(0f, Input.GetAxis("Horizontal") * Time.deltaTime * 200f, 0f));
            this.m_Player.transform.Translate(base.transform.forward * Input.GetAxis("Vertical") * Time.deltaTime * 4f);
        }

        private void OnGUI()
        {
            if (m_Player == null) return;
            
            GUI.Label(new Rect(50f, 50f, 200f, 20f), "Press arrow key to move");

            Animation componentInChildren = this.m_Player.GetComponentInChildren<Animation>();
            if (componentInChildren != null)
            {
                componentInChildren.enabled = GUI.Toggle(new Rect(50f, 70f, 200f, 20f), componentInChildren.enabled, "Play Animation");
            }
            
            // This will correctly find our CustomDynamicBoneNamespace.DynamicBone components.
            DynamicBone[] components = this.m_Player.GetComponents<DynamicBone>();
            
            if (components.Length >= 3)
            {
                GUI.Label(new Rect(50f, 100f, 200f, 20f), "Choose dynamic bone:");
                
                Behaviour behaviour = components[0]; 
                
                bool enabled = GUI.Toggle(new Rect(50f, 120f, 100f, 20f), components[0].enabled, "Breasts");
                
                components[1].enabled = enabled;
                behaviour.enabled = enabled; 
                
                components[2].enabled = GUI.Toggle(new Rect(50f, 140f, 100f, 20f), components[2].enabled, "Tail");
            }
        }
    }