using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Newtonsoft.Json;
using TeamCherry.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace SilksongSeaOfSorrowVi
{
    internal class FontMetricsData
    {
        public TMProOld.FaceInfo? faceInfo { get; set; }
        public TMProOld.TMP_Glyph[]? glyphs { get; set; }
    }

    [BepInPlugin("com.viethoa.silksong.seaofsorrow", "Silksong Sea of Sorrow Vietnamese", "1.0.3")]
    public class Plugin : BaseUnityPlugin
    {
        internal static Dictionary<string, Dictionary<string, string>> Sheets = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        internal static Dictionary<string, string> FlatFallback = new Dictionary<string, string>(StringComparer.Ordinal);
        internal static string PluginDir = string.Empty;
        internal static ManualLogSource? Log;

        private static TMProOld.TMP_FontAsset? _viOldFont;
        private static TMP_FontAsset? _viNewFont;
        private static Font? _viUnityFont;
        private static Texture2D? _atlasTex;
        private static FontMetricsData? _metrics;
        private static bool _oldFontLogged;
        private static bool _newFontFailed;

        private void Awake()
        {
            Log = Logger;
            PluginDir = Path.GetDirectoryName(Info.Location) ?? AppDomain.CurrentDomain.BaseDirectory;
            LoadTranslations();
            LoadFontAssetsData();

            var harmony = new Harmony("com.viethoa.silksong.seaofsorrow");
            harmony.PatchAll(typeof(LanguagePatches));
            harmony.PatchAll(typeof(FontPatches));
            SceneManager.sceneLoaded += OnSceneLoaded;

            Logger.LogInfo($"Loaded {FlatFallback.Count} Sea of Sorrow Vietnamese entries across {Sheets.Count} sheets.");
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureAllFontFallbacks();
        }

        private void LoadTranslations()
        {
            string jsonPath = Path.Combine(PluginDir, "dlc_vi.json");
            if (!File.Exists(jsonPath))
            {
                Logger.LogError($"Translation file not found: {jsonPath}");
                return;
            }

            string json = File.ReadAllText(jsonPath);
            var parsed = JsonConvert.DeserializeObject<Dictionary<string, Dictionary<string, string>>>(json);
            if (parsed == null)
            {
                Logger.LogError("Failed to parse dlc_vi.json");
                return;
            }

            Sheets = new Dictionary<string, Dictionary<string, string>>(parsed, StringComparer.OrdinalIgnoreCase);
            FlatFallback.Clear();
            foreach (var sheet in Sheets.Values)
            {
                foreach (var kv in sheet)
                {
                    if (!FlatFallback.ContainsKey(kv.Key))
                    {
                        FlatFallback[kv.Key] = kv.Value;
                    }
                }
            }
        }

        private void LoadFontAssetsData()
        {
            try
            {
                string atlasPath = Path.Combine(PluginDir, "vi_font_atlas.png");
                string metricsPath = Path.Combine(PluginDir, "vi_font_metrics.json");
                if (!File.Exists(atlasPath) || !File.Exists(metricsPath))
                {
                    Logger.LogError($"Font atlas or metrics missing in {PluginDir}");
                    return;
                }

                byte[] pngBytes = File.ReadAllBytes(atlasPath);
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!ImageConversion.LoadImage(tex, pngBytes, false))
                {
                    Logger.LogError("Failed to decode vi_font_atlas.png");
                    UnityEngine.Object.Destroy(tex);
                    return;
                }

                tex.name = "ViFallback_Times_Atlas";
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Bilinear;
                UnityEngine.Object.DontDestroyOnLoad(tex);
                _atlasTex = tex;

                string metricsJson = File.ReadAllText(metricsPath);
                _metrics = JsonConvert.DeserializeObject<FontMetricsData>(metricsJson);
                if (_metrics?.faceInfo == null || _metrics.glyphs == null)
                {
                    Logger.LogError("Failed to parse vi_font_metrics.json");
                    return;
                }

                Logger.LogInfo($"Loaded Vietnamese SDF atlas ({tex.width}x{tex.height}) with {_metrics.glyphs.Length} glyphs.");
            }
            catch (Exception ex)
            {
                Logger.LogError($"Error loading font atlas data: {ex}");
            }
        }

        internal static void EnsureAllFontFallbacks()
        {
            EnsureOldTmpFallback();
            EnsureNewTmpFallback();
        }

        internal static void EnsureOldTmpFallback()
        {
            if (_atlasTex == null || _metrics?.faceInfo == null || _metrics.glyphs == null)
            {
                return;
            }

            if (_viOldFont == null)
            {
                TMProOld.TMP_FontAsset? baseFont = null;
                var allFonts = Resources.FindObjectsOfTypeAll<TMProOld.TMP_FontAsset>();
                foreach (var f in allFonts)
                {
                    if (f != null && f.material != null && f.material.shader != null &&
                        f.fontAssetType == TMProOld.TMP_FontAsset.FontAssetTypes.SDF)
                    {
                        if (baseFont == null || f.name.IndexOf("Perpetua", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            baseFont = f;
                        }
                    }
                }

                if (baseFont == null && TMProOld.TMP_Settings.instance != null && TMProOld.TMP_Settings.defaultFontAsset != null)
                {
                    var def = TMProOld.TMP_Settings.defaultFontAsset;
                    if (def.material != null && def.material.shader != null)
                    {
                        baseFont = def;
                    }
                }

                if (baseFont == null)
                {
                    return;
                }

                try
                {
                    var viFont = ScriptableObject.CreateInstance<TMProOld.TMP_FontAsset>();
                    viFont.name = "ViFallback_Times";
                    viFont.fontAssetType = TMProOld.TMP_FontAsset.FontAssetTypes.SDF;
                    viFont.atlas = _atlasTex;

                    var mat = new Material(baseFont.material);
                    mat.name = "ViFallback_Times_Mat";
                    mat.SetTexture(TMProOld.ShaderUtilities.ID_MainTex, _atlasTex);
                    mat.SetFloat(TMProOld.ShaderUtilities.ID_TextureWidth, _metrics.faceInfo.AtlasWidth);
                    mat.SetFloat(TMProOld.ShaderUtilities.ID_TextureHeight, _metrics.faceInfo.AtlasHeight);
                    mat.SetFloat(TMProOld.ShaderUtilities.ID_GradientScale, _metrics.faceInfo.Padding + 1f);
                    UnityEngine.Object.DontDestroyOnLoad(mat);
                    viFont.material = mat;

                    var fi = _metrics.faceInfo;
                    if (baseFont.fontInfo != null && baseFont.fontInfo.PointSize > 0 && baseFont.fontInfo.CapHeight > 0 && fi.CapHeight > 0)
                    {
                        float baseRatio = baseFont.fontInfo.CapHeight / baseFont.fontInfo.PointSize;
                        float viRatio = fi.CapHeight / fi.PointSize;
                        fi.Scale = Mathf.Clamp(baseRatio / viRatio, 0.75f, 1.35f);
                    }

                    viFont.fontWeights = new TMProOld.TMP_FontWeights[16];
                    viFont.AddFaceInfo(fi);
                    viFont.AddGlyphInfo(_metrics.glyphs);
                    viFont.ReadFontDefinition();
                    UnityEngine.Object.DontDestroyOnLoad(viFont);
                    _viOldFont = viFont;

                    if (!_oldFontLogged)
                    {
                        _oldFontLogged = true;
                        Log?.LogInfo($"Initialized TMProOld Vietnamese fallback from base '{baseFont.name}' (Scale={fi.Scale:F3}).");
                    }
                }
                catch (Exception ex)
                {
                    Log?.LogError($"Failed creating TMProOld Vietnamese font: {ex}");
                    return;
                }
            }

            if (_viOldFont == null)
            {
                return;
            }

            try
            {
                if (TMProOld.TMP_Settings.instance != null && TMProOld.TMP_Settings.fallbackFontAssets != null)
                {
                    if (!TMProOld.TMP_Settings.fallbackFontAssets.Contains(_viOldFont))
                    {
                        TMProOld.TMP_Settings.fallbackFontAssets.Add(_viOldFont);
                    }
                }
            }
            catch
            {
            }

            var loaded = Resources.FindObjectsOfTypeAll<TMProOld.TMP_FontAsset>();
            foreach (var f in loaded)
            {
                AttachFallbackToOldFont(f);
            }
        }

        internal static void AttachFallbackToOldFont(TMProOld.TMP_FontAsset? f)
        {
            if (f == null || _viOldFont == null || f == _viOldFont)
            {
                return;
            }
            if (f.fallbackFontAssets == null)
            {
                f.fallbackFontAssets = new List<TMProOld.TMP_FontAsset>();
            }
            if (!f.fallbackFontAssets.Contains(_viOldFont))
            {
                f.fallbackFontAssets.Add(_viOldFont);
            }
        }

        private static void EnsureNewTmpFallback()
        {
            if (_viNewFont == null && !_newFontFailed)
            {
                try
                {
                    if (TMP_Settings.instance == null)
                    {
                        return;
                    }
                    string fontPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "times.ttf");
                    if (File.Exists(fontPath))
                    {
                        var font = TMP_FontAsset.CreateFontAsset(fontPath, 0, 48, 5, GlyphRenderMode.SDFAA, 1024, 1024);
                        if (font != null)
                        {
                            font.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                            font.name = "ViFallback_NewTMP_Times";
                            UnityEngine.Object.DontDestroyOnLoad(font);
                            _viNewFont = font;
                        }
                    }
                }
                catch
                {
                    _newFontFailed = true;
                }
            }

            if (_viNewFont == null)
            {
                return;
            }

            try
            {
                if (TMP_Settings.fallbackFontAssets != null && !TMP_Settings.fallbackFontAssets.Contains(_viNewFont))
                {
                    TMP_Settings.fallbackFontAssets.Add(_viNewFont);
                }
                foreach (var f in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
                {
                    if (f != null && f != _viNewFont)
                    {
                        f.fallbackFontAssetTable ??= new List<TMP_FontAsset>();
                        if (!f.fallbackFontAssetTable.Contains(_viNewFont))
                        {
                            f.fallbackFontAssetTable.Add(_viNewFont);
                        }
                    }
                }
            }
            catch
            {
            }
        }

        internal static Font? GetOrCreateUnityFallbackFont(int size)
        {
            if (_viUnityFont == null)
            {
                try
                {
                    _viUnityFont = Font.CreateDynamicFontFromOSFont("Times New Roman", size > 0 ? size : 32);
                    if (_viUnityFont != null)
                    {
                        UnityEngine.Object.DontDestroyOnLoad(_viUnityFont);
                    }
                }
                catch
                {
                }
            }
            return _viUnityFont;
        }

        internal static string NormalizeText(string raw)
        {
            if (string.IsNullOrEmpty(raw))
            {
                return raw;
            }
            string s = WebUtility.HtmlDecode(raw);
            return s.Replace("<br>", "\n");
        }
    }

    internal static class LanguagePatches
    {
        [HarmonyPatch(typeof(Language), nameof(Language.Get), new[] { typeof(string), typeof(string) })]
        [HarmonyPostfix]
        private static void PostfixGetWithSheet(string key, string sheetTitle, ref string __result)
        {
            if (Language.CurrentLanguage() != LanguageCode.EN || string.IsNullOrEmpty(key))
            {
                return;
            }

            if (!string.IsNullOrEmpty(sheetTitle) &&
                Plugin.Sheets.TryGetValue(sheetTitle, out var sheet) &&
                sheet.TryGetValue(key, out var translated) &&
                !string.IsNullOrEmpty(translated))
            {
                Plugin.EnsureAllFontFallbacks();
                __result = Plugin.NormalizeText(translated);
                return;
            }

            if (Plugin.FlatFallback.TryGetValue(key, out var fallback) && !string.IsNullOrEmpty(fallback))
            {
                Plugin.EnsureAllFontFallbacks();
                __result = Plugin.NormalizeText(fallback);
            }
        }

        [HarmonyPatch(typeof(Language), nameof(Language.Get), new[] { typeof(string) })]
        [HarmonyPostfix]
        private static void PostfixGetKeyOnly(string key, ref string __result)
        {
            if (Language.CurrentLanguage() != LanguageCode.EN || string.IsNullOrEmpty(key))
            {
                return;
            }

            if (Plugin.FlatFallback.TryGetValue(key, out var fallback) && !string.IsNullOrEmpty(fallback))
            {
                Plugin.EnsureAllFontFallbacks();
                __result = Plugin.NormalizeText(fallback);
            }
        }
    }

    internal static class FontPatches
    {
        private static readonly FieldInfo? AutoLocalizeTextField = AccessTools.Field(typeof(AutoLocalizeTextUI), "textField");
        private static readonly FieldInfo? FallbackFontField = AccessTools.Field(typeof(TextMeshProFontFallback), "font");

        [HarmonyPatch(typeof(TMProOld.TextMeshPro), "LoadFontAsset")]
        [HarmonyPostfix]
        private static void PostfixOldTmpLoadFont(TMProOld.TextMeshPro __instance)
        {
            Plugin.EnsureOldTmpFallback();
            if (__instance != null && __instance.font != null)
            {
                Plugin.AttachFallbackToOldFont(__instance.font);
            }
        }

        [HarmonyPatch(typeof(TMProOld.TextMeshProUGUI), "LoadFontAsset")]
        [HarmonyPostfix]
        private static void PostfixOldTmpUguiLoadFont(TMProOld.TextMeshProUGUI __instance)
        {
            Plugin.EnsureOldTmpFallback();
            if (__instance != null && __instance.font != null)
            {
                Plugin.AttachFallbackToOldFont(__instance.font);
            }
        }

        [HarmonyPatch(typeof(TextMeshProFontFallback), nameof(TextMeshProFontFallback.OnChangedLanguage))]
        [HarmonyPostfix]
        private static void PostfixFontFallbackChanged(TextMeshProFontFallback __instance)
        {
            Plugin.EnsureOldTmpFallback();
            if (__instance != null && FallbackFontField?.GetValue(__instance) is TMProOld.TMP_FontAsset font)
            {
                Plugin.AttachFallbackToOldFont(font);
            }
        }

        [HarmonyPatch(typeof(ChangeFontByLanguage), nameof(ChangeFontByLanguage.SetFont), new Type[0])]
        [HarmonyPostfix]
        private static void PostfixChangeFont()
        {
            Plugin.EnsureOldTmpFallback();
        }

        [HarmonyPatch(typeof(AutoLocalizeTextUI), nameof(AutoLocalizeTextUI.RefreshTextFromLocalization))]
        [HarmonyPostfix]
        private static void PostfixAutoLocalizeRefresh(AutoLocalizeTextUI __instance)
        {
            if (Language.CurrentLanguage() != LanguageCode.EN || __instance == null || AutoLocalizeTextField == null)
            {
                return;
            }
            if (AutoLocalizeTextField.GetValue(__instance) is not Text uiText || string.IsNullOrEmpty(uiText.text) || uiText.font == null)
            {
                return;
            }
            bool needsFallback = false;
            foreach (char c in uiText.text)
            {
                if (c > 127 && !char.IsWhiteSpace(c) && !uiText.font.HasCharacter(c))
                {
                    needsFallback = true;
                    break;
                }
            }
            if (needsFallback)
            {
                var fb = Plugin.GetOrCreateUnityFallbackFont(uiText.fontSize);
                if (fb != null)
                {
                    uiText.font = fb;
                }
            }
        }
    }
}
