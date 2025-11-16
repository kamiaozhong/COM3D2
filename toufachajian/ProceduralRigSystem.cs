using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using Newtonsoft.Json;
using UnityEngine;

// =================================================================================================
// PROCEDURAL RIG SYSTEM - V2 (DTO FIX)
// This version implements the Data Transfer Object (DTO) pattern to fix the
// "Self referencing loop" serialization error with Newtonsoft.Json and Unity types.
// =================================================================================================

// --- DATA TRANSFER OBJECTS (DTOs) ---
// These simple structs are used for safe serialization of Unity types.
[Serializable]
public struct Vector3DTO
{
    public float x;
    public float y;
    public float z;
}

[Serializable]
public struct QuaternionDTO
{
    public float x;
    public float y;
    public float z;
    public float w;
}

// --- CORE DATA STRUCTURES (Now using DTOs) ---
[Serializable]
public class BoneTopology
{
    public string name;
    public string parentName;
    public Vector3DTO localPosition;    // Changed from Vector3
    public QuaternionDTO localRotation;  // Changed from Quaternion
}

[Serializable]
public class HairRigTemplate
{
    public string templateId;
    public float height;
    public List<BoneTopology> bones = new List<BoneTopology>();
}

// --- DATABASE MANAGER ---
public static class TemplateDatabase
{
    private static Dictionary<string, HairRigTemplate> library = new Dictionary<string, HairRigTemplate>();
    private static string configPath;
    private static bool isLoaded = false;

    public static void Initialize()
    {
        if (isLoaded) return;
        try 
        {
            configPath = Path.Combine(Paths.ConfigPath, "CustomDynamicBone.HairTemplates.json");
        }
        catch(Exception)
        {
            configPath = "CustomDynamicBone.HairTemplates.json";
            Debug.LogWarning("[CustomDynamicBone] BepInEx not found. Using local path for template database.");
        }
        LoadDatabase();
        AppDomain.CurrentDomain.ProcessExit += (s, e) => SaveDatabase();
        isLoaded = true;
    }

    private static void LoadDatabase()
    {
        if (!File.Exists(configPath)) return;
        try
        {
            string json = File.ReadAllText(configPath);
            var templates = JsonConvert.DeserializeObject<List<HairRigTemplate>>(json);
            if (templates == null) return;
            foreach (var template in templates)
            {
                if (!library.ContainsKey(template.templateId))
                    library[template.templateId] = template;
            }
            Debug.Log($"[CustomDynamicBone] Loaded {library.Count} hair templates from cache.");
        }
        catch (Exception e) { Debug.LogError($"[CustomDynamicBone] Failed to load template database: {e.Message}"); }
    }

    private static void SaveDatabase()
    {
        try
        {
            string json = JsonConvert.SerializeObject(library.Values.ToList(), Formatting.Indented);
            File.WriteAllText(configPath, json);
        }
        catch (Exception e) { Debug.LogError($"[CustomDynamicBone] Failed to save template database: {e.Message}"); }
    }

    public static bool HasTemplate(string id) => library.ContainsKey(id);

    public static void AddTemplate(HairRigTemplate template)
    {
        if (template == null || string.IsNullOrEmpty(template.templateId) || library.ContainsKey(template.templateId)) return;
        library[template.templateId] = template;
        Debug.Log($"[CustomDynamicBone] New hair template learned and saved: ID {template.templateId}");
        SaveDatabase();
    }

    public static HairRigTemplate FindLongestHairTemplate()
    {
        if (library.Count == 0) return null;
        return library.Values.OrderByDescending(t => t.height).FirstOrDefault();
    }
}

// --- RIG GENERATOR ---
public static class ProceduralRigGenerator
{
    public static Transform GenerateAndBind(GameObject originalObject, HairRigTemplate template)
    {
        var meshFilter = originalObject.GetComponent<MeshFilter>();
        var meshRenderer = originalObject.GetComponent<MeshRenderer>();
        if (meshFilter == null || meshRenderer == null || meshFilter.sharedMesh == null) return null;

        var newRoot = new GameObject(originalObject.name + "_Rigged");
        newRoot.transform.SetPositionAndRotation(originalObject.transform.position, originalObject.transform.rotation);
        
        var newModelObject = new GameObject(originalObject.name + "_Model");
        newModelObject.transform.SetParent(newRoot.transform, false);

        var boneMap = new Dictionary<string, Transform>();
        var allBones = new List<Transform>();
        foreach (var boneData in template.bones)
        {
            var bone = new GameObject(boneData.name).transform;
            // --- Convert DTO back to Unity type ---
            bone.localPosition = new Vector3(boneData.localPosition.x, boneData.localPosition.y, boneData.localPosition.z);
            bone.localRotation = new Quaternion(boneData.localRotation.x, boneData.localRotation.y, boneData.localRotation.z, boneData.localRotation.w);
            boneMap[boneData.name] = bone;
            allBones.Add(bone);
        }
        foreach (var boneData in template.bones)
        {
            if (!string.IsNullOrEmpty(boneData.parentName) && boneMap.ContainsKey(boneData.parentName))
                boneMap[boneData.name].SetParent(boneMap[boneData.parentName], false);
            else
                boneMap[boneData.name].SetParent(newRoot.transform, false);
        }

        Mesh targetMesh = meshFilter.sharedMesh;
        float targetHeight = targetMesh.bounds.size.y;
        float scaleRatio = (template.height > 0.001f) ? targetHeight / template.height : 1.0f;
        newRoot.transform.localScale = Vector3.one * scaleRatio;
        
        var smr = newModelObject.AddComponent<SkinnedMeshRenderer>();
        var newMesh = UnityEngine.Object.Instantiate(targetMesh);
        newMesh.name += "_Skinned";

        var boneWeights = CalculateBoneWeights(newMesh, allBones, newModelObject.transform);
        newMesh.boneWeights = boneWeights;
        newMesh.bindposes = allBones.Select(b => b.worldToLocalMatrix * newModelObject.transform.localToWorldMatrix).ToArray();

        smr.sharedMesh = newMesh;
        smr.bones = allBones.ToArray();
        smr.rootBone = allBones.FirstOrDefault(b => b.parent == newRoot.transform);
        smr.sharedMaterials = meshRenderer.sharedMaterials;
        
        UnityEngine.Object.Destroy(originalObject);

        return smr.rootBone;
    }

    private static BoneWeight[] CalculateBoneWeights(Mesh mesh, List<Transform> bones, Transform meshTransform)
    {
        var boneWeights = new BoneWeight[mesh.vertexCount];
        var vertices = mesh.vertices;
        var bonePositions = bones.Select(b => b.position).ToList();

        for (int i = 0; i < mesh.vertexCount; i++)
        {
            Vector3 worldVertexPos = meshTransform.TransformPoint(vertices[i]);
            var closestBones = bonePositions
                .Select((pos, index) => new { Index = index, DistanceSqr = (pos - worldVertexPos).sqrMagnitude })
                .OrderBy(x => x.DistanceSqr)
                .Take(4)
                .ToList();

            float totalWeight = 0;
            var weights = new float[4] { 0f, 0f, 0f, 0f };
            var indices = new int[4] { 0, 0, 0, 0 };
            
            for(int j=0; j<closestBones.Count; j++)
            {
                indices[j] = closestBones[j].Index;
                weights[j] = 1.0f / (Mathf.Sqrt(closestBones[j].DistanceSqr) + 0.0001f);
                totalWeight += weights[j];
            }

            if (totalWeight > 0)
            {
                boneWeights[i].boneIndex0 = indices[0];
                boneWeights[i].weight0 = weights[0] / totalWeight;
                boneWeights[i].boneIndex1 = indices[1];
                boneWeights[i].weight1 = weights[1] / totalWeight;
                boneWeights[i].boneIndex2 = indices[2];
                boneWeights[i].weight2 = weights[2] / totalWeight;
                boneWeights[i].boneIndex3 = indices[3];
                boneWeights[i].weight3 = weights[3] / totalWeight;
            }
        }
        return boneWeights;
    }
}

// --- RIGGING MANAGER ---
public static class RiggingManager
{
    private static bool isInit = false;

    public static void EnsureRigIsValid(DynamicBone targetComponent)
    {
        if (!isInit)
        {
            TemplateDatabase.Initialize();
            isInit = true;
        }

        if (targetComponent.m_Root != null && targetComponent.m_Root.childCount > 0)
        {
            LearnFromGoodRig(targetComponent);
            return;
        }

        var mf = targetComponent.GetComponentInChildren<MeshFilter>();
        if (mf == null) return;
        
        Debug.Log($"[CustomDynamicBone] '{targetComponent.name}' detected as boneless. Applying procedural rig.");

        var template = TemplateDatabase.FindLongestHairTemplate();
        if (template == null)
        {
            Debug.LogError("[CustomDynamicBone] No hair templates in database! Cannot generate rig.");
            return;
        }
        
        var newRootBone = ProceduralRigGenerator.GenerateAndBind(mf.gameObject, template);
        if(newRootBone != null)
        {
            targetComponent.m_Root = newRootBone;
            Debug.Log($"[CustomDynamicBone] Procedural rig applied. New root is '{newRootBone.name}'.");
        }
    }
    
    private static void LearnFromGoodRig(DynamicBone goodComponent)
    {
        var smr = goodComponent.GetComponentInChildren<SkinnedMeshRenderer>();
        if(smr == null || smr.bones == null || smr.bones.Length == 0) return;

        string id = $"{smr.sharedMesh.vertexCount}-{smr.sharedMesh.bounds.size.y}";
        if (TemplateDatabase.HasTemplate(id)) return;

        var template = new HairRigTemplate { templateId = id, height = smr.sharedMesh.bounds.size.y };
        var boneMap = smr.bones.ToDictionary(b => b, b => b.name);
        foreach (var bone in smr.bones)
        {
            var boneData = new BoneTopology
            {
                name = bone.name,
                parentName = (bone.parent != null && boneMap.ContainsKey(bone.parent)) ? bone.parent.name : null,
                // --- Convert Unity type to DTO here ---
                localPosition = new Vector3DTO { x = bone.localPosition.x, y = bone.localPosition.y, z = bone.localPosition.z },
                localRotation = new QuaternionDTO { x = bone.localRotation.x, y = bone.localRotation.y, z = bone.localRotation.z, w = bone.localRotation.w }
            };
            template.bones.Add(boneData);
        }
        TemplateDatabase.AddTemplate(template);
    }
}