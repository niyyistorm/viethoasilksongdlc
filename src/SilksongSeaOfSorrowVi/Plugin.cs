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

    [BepInPlugin("com.viethoa.silksong.seaofsorrow", "Silksong Sea of Sorrow Vietnamese", "1.0.4")]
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
        private static bool _selfTestRan;
        private static bool _perpetuaTestRan;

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
                    TMProOld.ShaderUtilities.GetShaderPropertyIDs();
                    var viFont = ScriptableObject.CreateInstance<TMProOld.TMP_FontAsset>();
                    viFont.name = "ViFallback_Times";
                    viFont.fontAssetType = TMProOld.TMP_FontAsset.FontAssetTypes.SDF;
                    viFont.atlas = _atlasTex;

                    var mat = new Material(baseFont.material);
                    mat.name = "ViFallback_Times_Mat";
                    mat.mainTexture = _atlasTex;
                    mat.SetTexture("_MainTex", _atlasTex);
                    mat.SetFloat("_TextureWidth", _metrics.faceInfo.AtlasWidth);
                    mat.SetFloat("_TextureHeight", _metrics.faceInfo.AtlasHeight);
                    mat.SetFloat("_GradientScale", _metrics.faceInfo.Padding + 1f);
                    UnityEngine.Object.DontDestroyOnLoad(mat);
                    viFont.material = mat;

                    var fi = _metrics.faceInfo;
                    if (baseFont.fontInfo != null && baseFont.fontInfo.PointSize > 0 && baseFont.fontInfo.CapHeight > 0 && fi.CapHeight > 0)
                    {
                        float baseRatio = baseFont.fontInfo.CapHeight / baseFont.fontInfo.PointSize;
                        float viRatio = fi.CapHeight / fi.PointSize;
                        fi.Scale = Mathf.Clamp(baseRatio / viRatio, 0.75f, 1.35f);
                    }

                    viFont.tabSize = 10;
                    viFont.fontWeights = new TMProOld.TMP_FontWeights[16];
                    viFont.AddFaceInfo(fi);
                    viFont.AddGlyphInfo(_metrics.glyphs);
                    var kt = new TMProOld.KerningTable
                    {
                        kerningPairs = new List<TMProOld.KerningPair>()
                    };
                    viFont.AddKerningInfo(kt);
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
            TMProOld.TMP_FontAsset? sampleBase = null;
            TMProOld.TMP_FontAsset? perpetuaFont = null;
            foreach (var f in loaded)
            {
                AttachFallbackToOldFont(f);
                if (f != null && f != _viOldFont && f.material != null && f.fontAssetType == TMProOld.TMP_FontAsset.FontAssetTypes.SDF)
                {
                    if (sampleBase == null)
                    {
                        sampleBase = f;
                    }
                    if (perpetuaFont == null && f.name.IndexOf("Perpetua", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        perpetuaFont = f;
                    }
                }
            }

            if (perpetuaFont != null && !_perpetuaTestRan)
            {
                _perpetuaTestRan = true;
                _selfTestRan = true;
                if (perpetuaFont.fontInfo != null && perpetuaFont.fontInfo.PointSize > 0 && perpetuaFont.fontInfo.CapHeight > 0 && _viOldFont.fontInfo.CapHeight > 0)
                {
                    float baseRatio = perpetuaFont.fontInfo.CapHeight / perpetuaFont.fontInfo.PointSize;
                    float viRatio = _viOldFont.fontInfo.CapHeight / _viOldFont.fontInfo.PointSize;
                    _viOldFont.fontInfo.Scale = Mathf.Clamp(baseRatio / viRatio, 0.75f, 1.35f);
                }
                RunFontSelfTest(perpetuaFont, true);
            }
            else if (!_selfTestRan && sampleBase != null)
            {
                _selfTestRan = true;
                RunFontSelfTest(sampleBase, false);
            }
        }

        private static void RunFontSelfTest(TMProOld.TMP_FontAsset baseFont, bool writeVerifyPng)
        {
            const string sampleText = "Thưa cô, cô có ổn không? Ta thấy có cuộc hỗn chiến ngoài kia giữa những con sóng.\nĐầy đủ dấu: ă â đ ê ô ơ ư ắ ằ ẳ ẵ ặ ấ ầ ẩ ẫ ậ ế ề ể ễ ệ ố ồ ổ ỗ ộ ớ ờ ở ỡ ợ ứ ừ ử ữ ự";
            GameObject? go = null;
            GameObject? camGo = null;
            RenderTexture? rt = null;
            Texture2D? shot = null;
            try
            {
                go = new GameObject("ViFontSelfTest");
                go.layer = 31;
                var tmp = go.AddComponent<TMProOld.TextMeshPro>();
                tmp.font = baseFont;
                tmp.fontSize = 6f;
                tmp.color = Color.white;
                tmp.alignment = TMProOld.TextAlignmentOptions.Center;
                tmp.enableWordWrapping = true;
                var rtComp = go.GetComponent<RectTransform>();
                if (rtComp != null)
                {
                    rtComp.sizeDelta = new Vector2(18f, 5f);
                }
                tmp.text = sampleText;
                tmp.ForceMeshUpdate();

                int totalNonSpace = 0;
                int resolvedFallback = 0;
                int missing = 0;
                var missingChars = new HashSet<char>();
                var info = tmp.textInfo;
                for (int i = 0; i < info.characterCount; i++)
                {
                    var ci = info.characterInfo[i];
                    if (char.IsWhiteSpace(ci.character))
                    {
                        continue;
                    }
                    totalNonSpace++;
                    if (ci.textElement == null || ci.textElement.id != ci.character || ci.fontAsset == null)
                    {
                        missing++;
                        missingChars.Add(ci.character);
                    }
                    else if (ci.fontAsset == _viOldFont)
                    {
                        resolvedFallback++;
                    }
                }

                if (missing == 0)
                {
                    Log?.LogInfo($"SELF-TEST PASS: {totalNonSpace}/{totalNonSpace} chars resolved ({resolvedFallback} via ViFallback_Times, {totalNonSpace - resolvedFallback} via {baseFont.name}), 0 missing.");
                }
                else
                {
                    Log?.LogError($"SELF-TEST FAIL: {missing} missing glyphs: {string.Join(",", missingChars)}");
                }

                string? verifyPath = writeVerifyPng ? Environment.GetEnvironmentVariable("VI_FONT_VERIFY_PNG") : null;
                if (writeVerifyPng && string.IsNullOrEmpty(verifyPath))
                {
                    string flagPath = Path.Combine(PluginDir, "verify_png.flag");
                    if (File.Exists(flagPath))
                    {
                        verifyPath = File.ReadAllText(flagPath).Trim();
                        File.Delete(flagPath);
                    }
                }
                if (!string.IsNullOrEmpty(verifyPath))
                {
                    foreach (Transform child in go.transform)
                    {
                        child.gameObject.layer = 31;
                    }
                    go.transform.position = new Vector3(0f, 0f, 10f);

                    camGo = new GameObject("ViFontSelfTestCam");
                    camGo.transform.position = Vector3.zero;
                    var cam = camGo.AddComponent<Camera>();
                    cam.orthographic = true;
                    cam.orthographicSize = 2.8f;
                    cam.cullingMask = 1 << 31;
                    cam.clearFlags = CameraClearFlags.SolidColor;
                    cam.backgroundColor = new Color(0.03f, 0.05f, 0.08f, 1f);

                    rt = new RenderTexture(1280, 360, 24);
                    cam.targetTexture = rt;
                    cam.Render();

                    var prev = RenderTexture.active;
                    RenderTexture.active = rt;
                    shot = new Texture2D(1280, 360, TextureFormat.RGBA32, false);
                    shot.ReadPixels(new Rect(0, 0, 1280, 360), 0, 0);
                    shot.Apply();
                    RenderTexture.active = prev;
                    cam.targetTexture = null;

                    byte[] png = ImageConversion.EncodeToPNG(shot);
                    string? dir = Path.GetDirectoryName(verifyPath);
                    if (!string.IsNullOrEmpty(dir))
                    {
                        Directory.CreateDirectory(dir);
                    }
                    File.WriteAllBytes(verifyPath, png);
                    Log?.LogInfo($"Saved visual verification screenshot: {verifyPath}");
                }
            }
            catch (Exception ex)
            {
                Log?.LogError($"SELF-TEST EXCEPTION: {ex}");
            }
            finally
            {
                if (shot != null) UnityEngine.Object.Destroy(shot);
                if (rt != null) UnityEngine.Object.Destroy(rt);
                if (camGo != null) UnityEngine.Object.Destroy(camGo);
                if (go != null) UnityEngine.Object.Destroy(go);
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
