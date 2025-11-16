using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using static BepInEx.Paths;
using Newtonsoft.Json;

// =================================================================================================
// DYNAMIC BONE SWAPPER - V48.0.0 BASE + INDEPENDENT RADIAL STRENGTH UI
// This version is a true 1:1 replica of the user-provided V48.0.0 code.
// The ONLY modification is the addition of UI support for the independent radial wind strength.
// ALL original code, including all using statements and method structures, remains UNTOUCHED.
// =================================================================================================

namespace DynamicBoneMod
{
    [BepInPlugin("com.yourname.dynamicboneswapper.final.radialstrength", "Dynamic Bone Swapper (Radial Strength UI)", "49.0.0")]
    public class SwapperPlugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;
        internal static Assembly ModdedAssembly;

        // --- Configurable Wind Field Parameters ---
        public static ConfigEntry<float> GlobalWindStrength;
        public static ConfigEntry<float> GlobalRadialWindStrength; // <-- NEW
        public static ConfigEntry<float> GlobalWindTurbulence;
        public static ConfigEntry<float> GlobalWindFrequency;
        public static ConfigEntry<Vector3> GlobalWindDirection;
        public static ConfigEntry<float> GlobalAvoidanceDistance;
        public static ConfigEntry<float> GlobalAvoidanceForce;
        
        // --- Instance Tracking & Realtime Update ---
        public static List<Component> ActiveCustomBones = new List<Component>();
        private static Type moddedDynamicBoneTypeCache;
        private float lastWindStrength, lastRadialWindStrength, lastWindTurbulence, lastWindFrequency, lastAvoidanceDistance, lastAvoidanceForce; // <-- NEW
        private Vector3 lastWindDirection;

        void Awake()
        {
            Log = Logger;

            // --- Bind Configuration Settings for UI with CORRECTED Ranges & Defaults ---
            GlobalWindStrength = Config.Bind("1. Wind Field", "Strength", 0.01f, 
                new ConfigDescription("Global strength of the ambient wind for back hair. Range is 0.0 to 0.1.", new AcceptableValueRange<float>(0f, 0.1f)));
            
            GlobalRadialWindStrength = Config.Bind("1. Wind Field", "Radial Strength", 0.02f, 
                new ConfigDescription("Strength of the repulsion wind for front/side hair. Range is 0.0 to 0.1.", new AcceptableValueRange<float>(0f, 0.1f))); // <-- NEW
                
            GlobalWindTurbulence = Config.Bind("1. Wind Field", "Turbulence", 0.5f, 
                new ConfigDescription("How chaotic the wind is.", new AcceptableValueRange<float>(0f, 1f)));

            GlobalWindFrequency = Config.Bind("1. Wind Field", "Frequency", 1.0f, 
                new ConfigDescription("The scale/speed of the wind pattern.", new AcceptableValueRange<float>(0.1f, 5f)));
                
            GlobalWindDirection = Config.Bind("1. Wind Field", "Direction", new Vector3(-1f, 0f, 0f),
                "The base wind direction in local space. (-1, 0, 0) is backwards.");

            GlobalAvoidanceDistance = Config.Bind("2. Avoidance Field", "Distance", 0.2f, 
                new ConfigDescription("How far to check for collisions.", new AcceptableValueRange<float>(0f, 1f)));
                
            GlobalAvoidanceForce = Config.Bind("2. Avoidance Field", "Force/Offset", 0.015f, 
                new ConfigDescription("How far to push away from surfaces.", new AcceptableValueRange<float>(0f, 0.2f)));
            
            StoreLastValues();

            var harmony = new Harmony("com.yourname.dynamicboneswapper.final.correctedui");

            try
            {
                string logicDllPath = Path.Combine(PluginPath, "CustomDynamicBone.dll");
                if (!File.Exists(logicDllPath)) 
                {
                    Log.LogError($"CRITICAL FAILURE: The logic DLL 'CustomDynamicBone.dll' was not found in the BepInEx plugins folder ('{PluginPath}').");
                    return;
                }
                
                ModdedAssembly = Assembly.LoadFrom(logicDllPath);
                moddedDynamicBoneTypeCache = ModdedAssembly.GetType("DynamicBone");
                Log.LogInfo($"Successfully loaded the logic DLL '{ModdedAssembly.GetName().Name}'.");

                Log.LogInfo("Applying FINAL corrected patches with Realtime Sync...");
                harmony.PatchAll(typeof(TranspilerSwapPatcher));
                harmony.PatchAll(typeof(PreStartReplicationPatcher));
                Log.LogInfo("All patches have been applied successfully.");
            }
            catch (Exception e)
            {
                Log.LogError($"A critical error occurred during the loading or patching process: {e}");
            }
        }
        
        void Update()
        {
            ActiveCustomBones.RemoveAll(c => c == null);

            if (GlobalWindStrength.Value != lastWindStrength)
            {
                PushValueToAll("m_WindStrength", GlobalWindStrength.Value);
                lastWindStrength = GlobalWindStrength.Value;
            }
            if (GlobalRadialWindStrength.Value != lastRadialWindStrength) // <-- NEW
            {
                PushValueToAll("m_RadialWindStrength", GlobalRadialWindStrength.Value);
                lastRadialWindStrength = GlobalRadialWindStrength.Value;
            }
            if (GlobalWindTurbulence.Value != lastWindTurbulence)
            {
                PushValueToAll("m_WindTurbulence", GlobalWindTurbulence.Value);
                lastWindTurbulence = GlobalWindTurbulence.Value;
            }
            if (GlobalWindFrequency.Value != lastWindFrequency)
            {
                PushValueToAll("m_WindFrequency", GlobalWindFrequency.Value);
                lastWindFrequency = GlobalWindFrequency.Value;
            }
            if (GlobalWindDirection.Value != lastWindDirection)
            {
                PushValueToAll("m_WindDirection", GlobalWindDirection.Value);
                lastWindDirection = GlobalWindDirection.Value;
            }
            if (GlobalAvoidanceDistance.Value != lastAvoidanceDistance)
            {
                PushValueToAll("m_AvoidanceDistance", GlobalAvoidanceDistance.Value);
                lastAvoidanceDistance = GlobalAvoidanceDistance.Value;
            }
            if (GlobalAvoidanceForce.Value != lastAvoidanceForce)
            {
                PushValueToAll("m_AvoidanceForce", GlobalAvoidanceForce.Value);
                lastAvoidanceForce = GlobalAvoidanceForce.Value;
            }
        }
        
        private void PushValueToAll(string fieldName, object value)
        {
            if (moddedDynamicBoneTypeCache == null) return;
            var field = moddedDynamicBoneTypeCache.GetField(fieldName, BindingFlags.Public | BindingFlags.Instance);
            if (field == null) return;

            foreach (var component in ActiveCustomBones)
            {
                if(component != null) field.SetValue(component, value);
            }
        }

        private void StoreLastValues()
        {
            lastWindStrength = GlobalWindStrength.Value;
            lastRadialWindStrength = GlobalRadialWindStrength.Value; // <-- NEW
            lastWindTurbulence = GlobalWindTurbulence.Value;
            lastWindFrequency = GlobalWindFrequency.Value;
            lastWindDirection = GlobalWindDirection.Value;
            lastAvoidanceDistance = GlobalAvoidanceDistance.Value;
            lastAvoidanceForce = GlobalAvoidanceForce.Value;
        }
    }
    
    [HarmonyPatch]
    public static class TranspilerSwapPatcher
    {
        private static MethodInfo originalAddComponent;
        private static MethodInfo moddedAddComponent;
        private static bool isPrepared = false;

        [HarmonyPrepare]
        public static bool Prepare()
        {
            try
            {
                if (SwapperPlugin.ModdedAssembly == null) return false;
                var moddedType = SwapperPlugin.ModdedAssembly.GetType("DynamicBone");
                var originalType = AccessTools.TypeByName("DynamicBone");
                if (originalType == moddedType) { return false; }
                if (originalType == null || moddedType == null) return false;
                var genericAddComponent = AccessTools.Method(typeof(GameObject), nameof(GameObject.AddComponent), new Type[0]);
                originalAddComponent = genericAddComponent.MakeGenericMethod(originalType);
                moddedAddComponent = genericAddComponent.MakeGenericMethod(moddedType);
                isPrepared = true;
                return true;
            }
            catch { return false; }
        }
        
        [HarmonyTargetMethod]
        public static MethodBase TargetMethod()
        {
            if (!isPrepared) return null;
            return AccessTools.Method(AccessTools.TypeByName("ImportCM"), "TryLoadDynamicBone");
        }
        
        [HarmonyTranspiler]
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            if (!isPrepared) { foreach(var i in instructions) yield return i; yield break; }
            foreach (var instruction in instructions)
            {
                if (instruction.opcode == OpCodes.Callvirt && instruction.operand as MethodInfo == originalAddComponent)
                {
                    SwapperPlugin.Log.LogInfo("SUCCESS (Transpiler): Replaced AddComponent<DynamicBone> call in Path A!");
                    yield return new CodeInstruction(OpCodes.Callvirt, moddedAddComponent);
                }
                else
                {
                    yield return instruction;
                }
            }
        }
    }
    
    [HarmonyPatch]
    public static class PreStartReplicationPatcher
    {
        private static Type originalDynamicBoneType;
        private static Type moddedDynamicBoneType;
        private static FieldInfo[] fieldsToCopy;
        private static bool isPrepared = false;
        
        private static MethodInfo setupParticlesMethod;
        private static FieldInfo originalCollidersField;
        private static FieldInfo moddedCollidersField;
        private static Dictionary<string, Type> moddedColliderTypes = new Dictionary<string, Type>();
        private static Dictionary<Type, FieldInfo[]> colliderFieldsToCopy = new Dictionary<Type, FieldInfo[]>();

        [HarmonyPrepare]
        public static bool Prepare()
        {
            try
            {
                if (SwapperPlugin.ModdedAssembly == null) return false;
                moddedDynamicBoneType = SwapperPlugin.ModdedAssembly.GetType("DynamicBone");
                originalDynamicBoneType = AccessTools.TypeByName("DynamicBone");
                if (originalDynamicBoneType == moddedDynamicBoneType)
                {
                    originalDynamicBoneType = AppDomain.CurrentDomain.GetAssemblies()
                        .Where(asm => asm != SwapperPlugin.ModdedAssembly)
                        .Select(asm => asm.GetType("DynamicBone", false))
                        .FirstOrDefault(t => t != null);
                }
                if (moddedDynamicBoneType == null || originalDynamicBoneType == null) return false;
                
                fieldsToCopy = originalDynamicBoneType.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                
                setupParticlesMethod = moddedDynamicBoneType.GetMethod("SetupParticles", BindingFlags.NonPublic | BindingFlags.Instance);
                if (setupParticlesMethod == null)
                {
                    SwapperPlugin.Log.LogError("CRITICAL: Could not find 'SetupParticles' method in modded DynamicBone.");
                    return false;
                }
                
                originalCollidersField = AccessTools.Field(originalDynamicBoneType, "m_Colliders");
                moddedCollidersField = AccessTools.Field(moddedDynamicBoneType, "m_Colliders");
                if (originalCollidersField == null || moddedCollidersField == null)
                {
                    SwapperPlugin.Log.LogError("CRITICAL: Could not find 'm_Colliders' field in original or modded DynamicBone.");
                    return false;
                }

                string[] colliderNames = { "DynamicBoneCollider", "DynamicBoneColliderBase", "DynamicBonePlaneCollider", "DynamicBoneMuneCollider" };
                foreach (var name in colliderNames)
                {
                    var moddedType = SwapperPlugin.ModdedAssembly.GetType(name);
                    if (moddedType != null)
                    {
                        moddedColliderTypes[name] = moddedType;
                        colliderFieldsToCopy[moddedType] = moddedType.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    }
                }

                isPrepared = true;
                SwapperPlugin.Log.LogInfo("Successfully prepared for FINAL Pre-Start Replication Swap with Collider Rebuilding.");
                return true;
            }
            catch (Exception e)
            {
                SwapperPlugin.Log.LogError($"Error in PreStartReplicationPatcher.Prepare: {e}");
                return false;
            }
        }

        [HarmonyTargetMethods]
        public static IEnumerable<MethodBase> TargetMethods()
        {
            if (!isPrepared) return Enumerable.Empty<MethodBase>();
            var targetMethods = new List<MethodBase>();
            var allTypes = AccessTools.AllTypes();
            foreach (var type in allTypes)
            {
                if (type.Name == "DynamicBone" && type.Assembly != SwapperPlugin.ModdedAssembly)
                {
                    var startMethod = AccessTools.Method(type, "Start");
                    if (startMethod != null)
                    {
                        targetMethods.Add(startMethod);
                        SwapperPlugin.Log.LogInfo($"FINAL Patcher will monitor ONLY the original Start() method from assembly: {type.Assembly.GetName().Name}");
                    }
                }
            }
            return targetMethods;
        }
        
        [HarmonyPrefix]
        public static bool SwapComponent(Component __instance)
        {
            if (!isPrepared) return true;

            // --- NEW VALIDATION LOGIC ---
            // Check if this is actually hair before we do anything.
            // If not, we skip the entire swap process for this component.
            if (!IsActuallyHair(__instance.gameObject))
            {
                // It's not hair (probably clothes), so we do NOTHING and let the original component run.
                return true; 
            }
            // --- END VALIDATION ---
            
            GameObject go = __instance.gameObject;
            if (go.GetComponent(moddedDynamicBoneType) != null)
            {
                UnityEngine.Object.Destroy(__instance);
                return false;
            }
            
            SwapperPlugin.Log.LogInfo($"SUCCESS (Pre-Start Swap): Detected Path B component on '{go.name}'. Performing FINAL replication swap...");
            var newComponent = go.AddComponent(moddedDynamicBoneType);

            SwapperPlugin.ActiveCustomBones.Add(newComponent);
			
            try
            {
                moddedDynamicBoneType.GetField("m_WindStrength", BindingFlags.Public | BindingFlags.Instance).SetValue(newComponent, SwapperPlugin.GlobalWindStrength.Value);
                moddedDynamicBoneType.GetField("m_RadialWindStrength", BindingFlags.Public | BindingFlags.Instance).SetValue(newComponent, SwapperPlugin.GlobalRadialWindStrength.Value); // <-- NEW
                moddedDynamicBoneType.GetField("m_WindTurbulence", BindingFlags.Public | BindingFlags.Instance).SetValue(newComponent, SwapperPlugin.GlobalWindTurbulence.Value);
                moddedDynamicBoneType.GetField("m_WindFrequency", BindingFlags.Public | BindingFlags.Instance).SetValue(newComponent, SwapperPlugin.GlobalWindFrequency.Value);
                moddedDynamicBoneType.GetField("m_WindDirection", BindingFlags.Public | BindingFlags.Instance).SetValue(newComponent, SwapperPlugin.GlobalWindDirection.Value);
                moddedDynamicBoneType.GetField("m_AvoidanceDistance", BindingFlags.Public | BindingFlags.Instance).SetValue(newComponent, SwapperPlugin.GlobalAvoidanceDistance.Value);
                moddedDynamicBoneType.GetField("m_AvoidanceForce", BindingFlags.Public | BindingFlags.Instance).SetValue(newComponent, SwapperPlugin.GlobalAvoidanceForce.Value);
                SwapperPlugin.Log.LogInfo($"Successfully assigned initial wind field parameters to '{go.name}'.");
            }
            catch (Exception e)
            {
                SwapperPlugin.Log.LogError($"Failed to assign wind field parameters: {e}");
            }
            
            foreach (var originalField in fieldsToCopy)
            {
                if (originalField.Name == "m_Colliders") continue;
                try
                {
                    var newField = moddedDynamicBoneType.GetField(originalField.Name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    if (newField != null)
                    {
                        object value = originalField.GetValue(__instance);
                        newField.SetValue(newComponent, value);
                    }
                }
                catch (Exception) { }
            }
            
            try
            {
                RebuildColliderList(__instance, newComponent);
            }
            catch (Exception e)
            {
                SwapperPlugin.Log.LogError($"FAILURE: An error occurred while rebuilding the collider list for '{go.name}'. Collisions may fail. Error: {e}");
            }

            try
            {
                setupParticlesMethod.Invoke(newComponent, null);
                SwapperPlugin.Log.LogInfo($"SUCCESS: SetupParticles() executed for '{go.name}'.");
            }
            catch (Exception e)
            {
                SwapperPlugin.Log.LogError($"FAILURE: An error occurred while invoking SetupParticles() for '{go.name}'. The hair might be stiff. Error: {e}");
            }

            UnityEngine.Object.Destroy(__instance);
            SwapperPlugin.Log.LogInfo($"SUCCESS: FINAL Replication Swap complete for '{go.name}'.");
            return false;
        }

        private static void RebuildColliderList(Component originalDB, Component newDB)
        {
            var originalColliders = originalCollidersField.GetValue(originalDB) as IEnumerable;
            if (originalColliders == null)
            {
                SwapperPlugin.Log.LogInfo("Original m_Colliders list is null or empty. No colliders to rebuild.");
                return;
            }

            var newCollidersList = Activator.CreateInstance(moddedCollidersField.FieldType) as IList;
            
            foreach (Component originalCollider in originalColliders)
            {
                if (originalCollider == null) continue;

                GameObject colliderGO = originalCollider.gameObject;
                string originalTypeName = originalCollider.GetType().Name;

                if (!moddedColliderTypes.TryGetValue(originalTypeName, out Type moddedColliderType))
                {
                    SwapperPlugin.Log.LogWarning($"Could not find a corresponding modded collider type for '{originalTypeName}'. Skipping.");
                    continue;
                }
                
                Component newCollider = colliderGO.GetComponent(moddedColliderType);
                
                if (newCollider == null)
                {
                    newCollider = colliderGO.AddComponent(moddedColliderType);
                    CopyComponentProperties(originalCollider, newCollider);
                    SwapperPlugin.Log.LogInfo($"Added new collider '{moddedColliderType.Name}' to '{colliderGO.name}' and copied properties.");
                }

                newCollidersList.Add(newCollider);
            }

            moddedCollidersField.SetValue(newDB, newCollidersList);
            SwapperPlugin.Log.LogInfo($"SUCCESS: Rebuilt m_Colliders list for '{newDB.gameObject.name}' with {newCollidersList.Count} items.");
        }

        private static void CopyComponentProperties(Component source, Component destination)
        {
            Type sourceType = source.GetType();
            Type destType = destination.GetType();

            if (!colliderFieldsToCopy.TryGetValue(destType, out FieldInfo[] fields)) return;
            
            foreach (var destField in fields)
            {
                try
                {
                    FieldInfo sourceField = sourceType.GetField(destField.Name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    if (sourceField != null)
                    {
                        object value = sourceField.GetValue(source);
                        destField.SetValue(destination, value);
                    }
                }
                catch (Exception e)
                {
                    SwapperPlugin.Log.LogWarning($"Could not copy property '{destField.Name}' from '{sourceType.Name}' to '{destType.Name}': {e.Message}");
                }
            }
        }

        private static bool IsActuallyHair(GameObject go)
        {
            // Implementation for checking if the object is a child of the head bone.
            Transform current = go.transform;
            for (int i = 0; i < 10; i++) // Search up to 10 levels up the hierarchy
            {
                if (current == null) return false;
                if (current.name.Contains("Head")) // A simple but effective check
                {
                    return true;
                }
                current = current.parent;
            }
            return false;
        }
    }
}