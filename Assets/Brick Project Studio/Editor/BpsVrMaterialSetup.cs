using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class BpsVrMaterialSetup
{
    private const string ApartmentRoot = "Assets/Brick Project Studio/Apartment Kit/Common/Materials";
    private const string BasicRoot = "Assets/Brick Project Studio/_BPS Basic Assets/Common/Materials";

    [MenuItem("Tools/Brick Project Studio/VR/Upgrade Apartment + Room Materials")]
    public static void UpgradeApartmentAndRoomMaterials()
    {
        var urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null)
        {
            EditorUtility.DisplayDialog(
                "URP Shader Missing",
                "Universal Render Pipeline/Lit shader was not found. Make sure URP is installed and active in Project Settings > Graphics.",
                "OK");
            return;
        }

        var guids = AssetDatabase.FindAssets("t:Material", new[] { ApartmentRoot, BasicRoot });
        if (guids == null || guids.Length == 0)
        {
            EditorUtility.DisplayDialog(
                "No Materials Found",
                "No materials were found in the Brick Project Studio Apartment/Room folders.",
                "OK");
            return;
        }

        var upgraded = 0;
        var transparent = 0;
        var alphaClip = 0;

        AssetDatabase.StartAssetEditing();
        try
        {
            for (var i = 0; i < guids.Length; i++)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    continue;
                }

                UpgradeSingleMaterial(material, path, urpLit, ref transparent, ref alphaClip);
                EditorUtility.SetDirty(material);
                upgraded++;
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog(
            "Brick Project Studio VR Setup Complete",
            $"Processed {upgraded} materials.\nTransparent: {transparent}\nAlpha Clipped: {alphaClip}\n\nApartment + room assets are now on URP Lit with VR-safe defaults.",
            "Nice");
    }

    [MenuItem("Tools/Brick Project Studio/VR/Upgrade Apartment + Room Materials", true)]
    private static bool ValidateUpgradeApartmentAndRoomMaterials()
    {
        return Directory.Exists("Assets/Brick Project Studio");
    }

    private static void UpgradeSingleMaterial(
        Material mat,
        string assetPath,
        Shader urpLit,
        ref int transparentCount,
        ref int alphaClipCount)
    {
        var nameLower = mat.name.ToLowerInvariant();
        var oldMode = mat.HasProperty("_Mode") ? Mathf.RoundToInt(mat.GetFloat("_Mode")) : 0;

        var color = mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white;
        var mainTex = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
        var mainScale = mat.HasProperty("_MainTex") ? mat.GetTextureScale("_MainTex") : Vector2.one;
        var mainOffset = mat.HasProperty("_MainTex") ? mat.GetTextureOffset("_MainTex") : Vector2.zero;

        var normalMap = mat.HasProperty("_BumpMap") ? mat.GetTexture("_BumpMap") : null;
        var bumpScale = mat.HasProperty("_BumpScale") ? mat.GetFloat("_BumpScale") : 1f;

        var metallicMap = mat.HasProperty("_MetallicGlossMap") ? mat.GetTexture("_MetallicGlossMap") : null;
        var metallic = mat.HasProperty("_Metallic") ? mat.GetFloat("_Metallic") : 0f;
        var smoothness = mat.HasProperty("_Glossiness") ? mat.GetFloat("_Glossiness") : 0.5f;

        var occlusionMap = mat.HasProperty("_OcclusionMap") ? mat.GetTexture("_OcclusionMap") : null;
        var occlusionStrength = mat.HasProperty("_OcclusionStrength") ? mat.GetFloat("_OcclusionStrength") : 1f;

        var emissionMap = mat.HasProperty("_EmissionMap") ? mat.GetTexture("_EmissionMap") : null;
        var emissionColor = mat.HasProperty("_EmissionColor") ? mat.GetColor("_EmissionColor") : Color.black;

        mat.shader = urpLit;

        mat.SetColor("_BaseColor", color);
        mat.SetTexture("_BaseMap", mainTex);
        mat.SetTextureScale("_BaseMap", mainScale);
        mat.SetTextureOffset("_BaseMap", mainOffset);

        mat.SetTexture("_BumpMap", normalMap);
        mat.SetFloat("_BumpScale", bumpScale);

        mat.SetTexture("_MetallicGlossMap", metallicMap);
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smoothness);

        mat.SetTexture("_OcclusionMap", occlusionMap);
        mat.SetFloat("_OcclusionStrength", occlusionStrength);

        mat.SetTexture("_EmissionMap", emissionMap);
        mat.SetColor("_EmissionColor", emissionColor);

        var isLikelyTransparent =
            oldMode == 3 ||
            oldMode == 2 ||
            nameLower.Contains("glass") ||
            nameLower.Contains("frosted") ||
            nameLower.Contains("window") ||
            color.a < 0.99f;

        var isLikelyCutout =
            oldMode == 1 ||
            nameLower.Contains("leaf") ||
            nameLower.Contains("plant") ||
            nameLower.Contains("fence") ||
            nameLower.Contains("alpha");

        if (isLikelyTransparent)
        {
            SetTransparent(mat);
            transparentCount++;
        }
        else if (isLikelyCutout)
        {
            SetAlphaClip(mat);
            alphaClipCount++;
        }
        else
        {
            SetOpaque(mat);
        }

        // Apartments look better in VR with reduced specular noise on broad surfaces.
        if (assetPath.Contains("Interior Exterior", StringComparison.OrdinalIgnoreCase) || nameLower.Contains("int_apt"))
        {
            var clampedSmoothness = Mathf.Clamp(mat.GetFloat("_Smoothness"), 0.18f, 0.45f);
            mat.SetFloat("_Smoothness", clampedSmoothness);
        }

        if (emissionMap != null || emissionColor.maxColorComponent > 0.01f || nameLower.Contains("lamp") || nameLower.Contains("glow"))
        {
            mat.EnableKeyword("_EMISSION");
            if (emissionColor.maxColorComponent <= 0.01f)
            {
                mat.SetColor("_EmissionColor", Color.white * 0.65f);
            }
        }
        else
        {
            mat.DisableKeyword("_EMISSION");
        }

        if (normalMap != null)
        {
            mat.EnableKeyword("_NORMALMAP");
        }
        else
        {
            mat.DisableKeyword("_NORMALMAP");
        }
    }

    private static void SetOpaque(Material mat)
    {
        mat.SetFloat("_Surface", 0f);
        mat.SetFloat("_Blend", 0f);
        mat.SetFloat("_AlphaClip", 0f);
        mat.SetOverrideTag("RenderType", "");
        mat.renderQueue = (int)RenderQueue.Geometry;

        mat.SetFloat("_SrcBlend", (float)BlendMode.One);
        mat.SetFloat("_DstBlend", (float)BlendMode.Zero);
        mat.SetFloat("_ZWrite", 1f);

        mat.DisableKeyword("_ALPHATEST_ON");
        mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
    }

    private static void SetTransparent(Material mat)
    {
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 0f);
        mat.SetFloat("_AlphaClip", 0f);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.renderQueue = (int)RenderQueue.Transparent;

        mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite", 0f);

        mat.DisableKeyword("_ALPHATEST_ON");
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
    }

    private static void SetAlphaClip(Material mat)
    {
        mat.SetFloat("_Surface", 0f);
        mat.SetFloat("_Blend", 0f);
        mat.SetFloat("_AlphaClip", 1f);
        mat.SetFloat("_Cutoff", 0.5f);
        mat.SetOverrideTag("RenderType", "TransparentCutout");
        mat.renderQueue = (int)RenderQueue.AlphaTest;

        mat.SetFloat("_SrcBlend", (float)BlendMode.One);
        mat.SetFloat("_DstBlend", (float)BlendMode.Zero);
        mat.SetFloat("_ZWrite", 1f);

        mat.EnableKeyword("_ALPHATEST_ON");
        mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
    }
}
