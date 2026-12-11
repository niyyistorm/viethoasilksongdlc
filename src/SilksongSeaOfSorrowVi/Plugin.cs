using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using BepInEx;
using HarmonyLib;
using Newtonsoft.Json;
using TeamCherry.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SilksongSeaOfSorrowVi
{
    [BepInPlugin("com.viethoa.silksong.seaofsorrow", "Silksong Sea of Sorrow Vietnamese", "1.0.0")]
    public class Plugin : BaseUnityPlugin
    {
        internal static Dictionary<string, Dictionary<string, string>> Sheets = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        internal static Dictionary<string, string> FlatFallback = new Dictionary<string, string>(StringComparer.Ordinal);
        private static TMP_FontAsset? _vietnameseFallbackFont;
        private static bool _fontInitialized;
        private static BepInEx.Logging.ManualLogSource? _log;

        private void Awake()
        {
            _log = Logger;
            LoadTranslations();
            var harmony = new Harmony("com.viethoa.silksong.seaofsorrow");
            harmony.PatchAll(typeof(LanguagePatches));
            SceneManager.sceneLoaded += OnSceneLoaded;
            Logger.LogInfo($"Loaded {FlatFallback.Count} Sea of Sorrow Vietnamese entries across {Sheets.Count} sheets.");
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureVietnameseFontFallback();
        }

        private void LoadTranslations()
        {
            string pluginDir = Path.GetDirectoryName(Info.Location) ?? AppDomain.CurrentDomain.BaseDirectory;
            string jsonPath = Path.Combine(pluginDir, "dlc_vi.json");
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

        internal static void EnsureVietnameseFontFallback()
        {
            if (!_fontInitialized)
            {
                _fontInitialized = true;
                string[] candidates = new[] { "Times New Roman", "Palatino Linotype", "Cambria", "Segoe UI", "Arial", "Tahoma" };
                foreach (string family in candidates)
                {
                    try
                    {
                        var font = TMP_FontAsset.CreateFontAsset(family, "Regular", 48);
                        if (font != null &&
                            font.HasCharacter('ư', false, true) &&
                            font.HasCharacter('ơ', false, true) &&
                            font.HasCharacter('ộ', false, true) &&
                            font.HasCharacter('ấ', false, true) &&
                            font.HasCharacter('đ', false, true))
                        {
                            font.name = $"ViFallback_{family}";
                            UnityEngine.Object.DontDestroyOnLoad(font);
                            _vietnameseFallbackFont = font;
                            _log?.LogInfo($"Initialized Vietnamese fallback font: {family}");
                            break;
                        }
                        if (font != null)
                        {
                            UnityEngine.Object.Destroy(font);
                        }
                    }
                    catch
                    {
                    }
                }
            }

            if (_vietnameseFallbackFont == null)
            {
                return;
            }

            if (TMP_Settings.fallbackFontAssets != null && !TMP_Settings.fallbackFontAssets.Contains(_vietnameseFallbackFont))
            {
                TMP_Settings.fallbackFontAssets.Add(_vietnameseFallbackFont);
            }

            var loadedFonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            foreach (var f in loadedFonts)
            {
                if (f == null || f == _vietnameseFallbackFont)
                {
                    continue;
                }
                if (f.fallbackFontAssetTable == null)
                {
                    f.fallbackFontAssetTable = new List<TMP_FontAsset>();
                }
                if (!f.fallbackFontAssetTable.Contains(_vietnameseFallbackFont))
                {
                    f.fallbackFontAssetTable.Add(_vietnameseFallbackFont);
                }
            }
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
                Plugin.EnsureVietnameseFontFallback();
                __result = Plugin.NormalizeText(translated);
                return;
            }

            if (Plugin.FlatFallback.TryGetValue(key, out var fallback) && !string.IsNullOrEmpty(fallback))
            {
                Plugin.EnsureVietnameseFontFallback();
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
                Plugin.EnsureVietnameseFontFallback();
                __result = Plugin.NormalizeText(fallback);
            }
        }
    }
}
