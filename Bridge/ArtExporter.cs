using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Logging;
using Laniakea.Bridge;
using UnityEngine;

namespace CloverMod.Bridge
{
    /// <summary>
    /// Exports the game's own pictures for the menu at runtime: the textures and sprites are drawn into a
    /// RenderTexture, read back and saved as PNG in <c>BepInEx/cache/CloverMod/art/</c>, together with the game's
    /// CP437 font. Nothing is shipped with the mod and nothing is written to the game folder. The menu reads
    /// <see cref="BridgeContract.Art.Folder"/> and <see cref="BridgeContract.Art.Index"/> (key → file name).
    /// <para>The work is spread over frames (a few pictures each). A picture the game hasn't loaded yet is tried
    /// again after the next scene load or connection.</para>
    /// </summary>
    internal sealed class ArtExporter
    {
        private const int PerFrame = 6;
        private const string StampFile = "stamp.txt";

        /// <summary>Art key → the game's texture or sprite name.</summary>
        internal static readonly IReadOnlyDictionary<string, string> NamedArt = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [BridgeContract.Art.Logo] = "Cloverpit Logo Orange - For Slot",
            [BridgeContract.Art.CrtBorder] = "TextureCrtBorder",
            [BridgeContract.Art.Scanlines] = "TextureScanlines32",
            [BridgeContract.Art.Check] = "UICheckMark",
            [BridgeContract.Art.Lock] = "TerminalNodeStateTexture1",
            [BridgeContract.Art.Button] = "TextureSurgeryButton",
            [BridgeContract.Art.Arrow] = "TextureTerminalArrow",
            [BridgeContract.Art.Coin] = "SpriteEffectSmallCoinSymbol",
            [BridgeContract.Art.Ticket] = "Texture_Ticket",

            [BridgeContract.Art.TabPrefix + "Currency"] = "SpriteAbility_HolyGeneric_DoubleCoins",
            [BridgeContract.Art.TabPrefix + "Multipliers"] = "SpriteAbility_HolyGeneric_SymbolsMultiplierPlus1",
            [BridgeContract.Art.TabPrefix + "Rates"] = "SpriteAbility_EvilGeneric_More666",
            [BridgeContract.Art.TabPrefix + "Charms"] = "SpriteAbility_HolyGeneric_SpawnSacredCharm",
            [BridgeContract.Art.TabPrefix + "Cards"] = "Texture_Modifiers_BaseCard",
            [BridgeContract.Art.TabPrefix + "Symbols"] = "SpriteAbility_ChancesClover",
            [BridgeContract.Art.TabPrefix + "Patterns"] = "SpriteAbility_HolyPatternsValue_Double4More",
            [BridgeContract.Art.TabPrefix + "Run"] = "SpriteAbility_Generic_ExtraSpace",
            [BridgeContract.Art.TabPrefix + "Extras"] = "SpriteAbility_Generic_RechargeRedButtonItems",

            [BridgeContract.Art.ModifierPrefix + "symbolMultiplier"] = "SpriteAbility_Generic_ModRndCharm_SymbMult",
            [BridgeContract.Art.ModifierPrefix + "patternMultiplier"] = "SpriteAbility_Generic_ModRndCharm_PatMult",
            [BridgeContract.Art.ModifierPrefix + "cloverTicket"] = "TextureModEffect_Clover",
            [BridgeContract.Art.ModifierPrefix + "obsessive"] = "TextureModEffect_Obsessive",
            [BridgeContract.Art.ModifierPrefix + "gambler"] = "TextureModEffect_Gambler",
            [BridgeContract.Art.ModifierPrefix + "speculative"] = "TextureModEffect_Speculative",
            [BridgeContract.Art.ModifierPrefix + "devious"] = "TextureModEffect_Devious",

            [BridgeContract.Art.SymbolPrefix + "Lemon"] = "SpriteAbility_ChancesLemon",
            [BridgeContract.Art.SymbolPrefix + "Cherry"] = "SpriteAbility_ChancesCherry",
            [BridgeContract.Art.SymbolPrefix + "Clover"] = "SpriteAbility_ChancesClover",
            [BridgeContract.Art.SymbolPrefix + "Bell"] = "SpriteAbility_ChancesBell",
            [BridgeContract.Art.SymbolPrefix + "Diamond"] = "SpriteAbility_ChancesDiamond",
            [BridgeContract.Art.SymbolPrefix + "Coins"] = "SpriteAbility_ChancesCoins",
            [BridgeContract.Art.SymbolPrefix + "Seven"] = "SpriteAbility_ChancesSeven",
        };

        private readonly LaniakeaLink link;
        private readonly ManualLogSource log;
        private readonly string folder;
        private readonly SortedDictionary<string, string> index = new SortedDictionary<string, string>(StringComparer.Ordinal);
        private readonly Queue<string> pending = new Queue<string>();
        private readonly HashSet<string> missing = new HashSet<string>(StringComparer.Ordinal);
        private readonly string stamp;

        private Dictionary<string, Sprite> sprites;
        private Dictionary<string, Texture2D> textures;
        private bool fontDone;
        private bool queued;
        private string publishedIndex;
        private bool stampMatches;

        public ArtExporter(LaniakeaLink link, ManualLogSource log)
        {
            this.link = link;
            this.log = log;
            folder = Path.Combine(Path.Combine(Paths.CachePath, "CloverMod"), "art");
            stamp = Application.version + "|" + Plugin.PluginVersion;
        }

        public string Folder => folder;

        /// <summary>Starts (or restarts) the export of every picture not done yet.</summary>
        public void Queue()
        {
            try
            {
                Directory.CreateDirectory(folder);
                string stampPath = Path.Combine(folder, StampFile);
                stampMatches = File.Exists(stampPath) && File.ReadAllText(stampPath) == stamp;
            }
            catch (Exception exception)
            {
                log.LogWarning($"Art export folder unavailable: {exception.Message}");
                return;
            }

            pending.Clear();
            foreach (string key in NamedArt.Keys)
            {
                if (!index.ContainsKey(key))
                {
                    pending.Enqueue(key);
                }
            }

            foreach (RunModifierScript.Identifier card in Enum.GetValues(typeof(RunModifierScript.Identifier)))
            {
                string key = BridgeContract.Art.CardPrefix + card;
                if (Core.MultipleMemoryCards.IsValidCard(card) && !index.ContainsKey(key))
                {
                    pending.Enqueue(key);
                }
            }

            foreach (string key in new[] { BridgeContract.Art.KeyM, BridgeContract.Art.KeyInsert, BridgeContract.Art.KeyEnd })
            {
                if (!index.ContainsKey(key))
                {
                    pending.Enqueue(key);
                }
            }

            missing.Clear();
            sprites = null;
            textures = null;
            queued = pending.Count > 0 || !fontDone;
        }

        /// <summary>A new menu has nothing yet: send the folder and index again.</summary>
        public void Reset()
        {
            publishedIndex = null;
            Publish();
        }

        /// <summary>Exports a few pictures; call every frame.</summary>
        public void Tick()
        {
            if (!queued)
            {
                return;
            }

            if (!fontDone)
            {
                ExportFont();
                fontDone = true;
            }

            for (int count = 0; count < PerFrame && pending.Count > 0; count++)
            {
                string key = pending.Dequeue();
                try
                {
                    if (!Export(key))
                    {
                        missing.Add(key);
                    }
                }
                catch (Exception exception)
                {
                    missing.Add(key);
                    log.LogDebug($"Art '{key}' not exported: {exception.Message}");
                }
            }

            if (pending.Count == 0)
            {
                queued = false;
                sprites = null;
                textures = null;
                try
                {
                    File.WriteAllText(Path.Combine(folder, StampFile), stamp);
                }
                catch
                {
                    // Only a cache hint.
                }

                if (missing.Count > 0)
                {
                    log.LogInfo($"Exported {index.Count} pictures for the CloverMod menu; {missing.Count} not loaded yet, retried later.");
                }
                else
                {
                    log.LogInfo($"Exported {index.Count} pictures for the CloverMod menu.");
                }
            }

            Publish();
        }

        private void Publish()
        {
            if (!link.Connected)
            {
                return;
            }

            string json = Json.Object(index);
            if (json == publishedIndex)
            {
                return;
            }

            publishedIndex = json;
            link.Publish(BridgeContract.Art.Folder, folder);
            link.Publish(BridgeContract.Art.Index, json);
        }

        private bool Export(string key)
        {
            string file = FileName(key);
            string path = Path.Combine(folder, file);
            if (stampMatches && File.Exists(path))
            {
                index[key] = file;
                return true;
            }

            if (NamedArt.TryGetValue(key, out string assetName))
            {
                if (FindSprite(assetName, out Sprite sprite))
                {
                    return Save(key, sprite.texture, sprite.textureRect);
                }

                if (FindTexture(assetName, out Texture2D texture))
                {
                    return Save(key, texture, new Rect(0f, 0f, texture.width, texture.height));
                }

                return false;
            }

            if (key.StartsWith(BridgeContract.Art.CardPrefix, StringComparison.Ordinal))
            {
                Texture texture = CardTexture(key.Substring(BridgeContract.Art.CardPrefix.Length));
                return texture != null && Save(key, texture, new Rect(0f, 0f, texture.width, texture.height));
            }

            Panik.Controls.KeyboardElement element = key == BridgeContract.Art.KeyM
                ? Panik.Controls.KeyboardElement.M
                : key == BridgeContract.Art.KeyInsert
                    ? Panik.Controls.KeyboardElement.Insert
                    : Panik.Controls.KeyboardElement.End;
            Sprite keySprite = PromptsMaster.GetSprite_Keyboard(element);
            return keySprite != null && Save(key, keySprite.texture, keySprite.textureRect);
        }

        private static Texture CardTexture(string identifierName)
        {
            RunModifierScript.Identifier identifier = (RunModifierScript.Identifier)Enum.Parse(typeof(RunModifierScript.Identifier), identifierName);
            GameObject prefab = Panik.AssetMaster.GetPrefab(RunModifierScript.GetCardPrefabName(identifier));
            CardScript card = prefab != null ? prefab.GetComponent<CardScript>() : null;
            Material material = card != null && card.cardMeshRenderer != null ? card.cardMeshRenderer.sharedMaterial : null;
            return material != null ? material.mainTexture : null;
        }

        private bool FindSprite(string name, out Sprite sprite)
        {
            if (sprites == null)
            {
                sprites = new Dictionary<string, Sprite>(StringComparer.Ordinal);
                foreach (Sprite item in Resources.FindObjectsOfTypeAll<Sprite>())
                {
                    if (item != null && item.texture != null && !sprites.ContainsKey(item.name))
                    {
                        sprites[item.name] = item;
                    }
                }
            }

            return sprites.TryGetValue(name, out sprite);
        }

        private bool FindTexture(string name, out Texture2D texture)
        {
            if (textures == null)
            {
                textures = new Dictionary<string, Texture2D>(StringComparer.Ordinal);
                foreach (Texture2D item in Resources.FindObjectsOfTypeAll<Texture2D>())
                {
                    if (item != null && !textures.ContainsKey(item.name))
                    {
                        textures[item.name] = item;
                    }
                }
            }

            return textures.TryGetValue(name, out texture);
        }

        private bool Save(string key, Texture source, Rect region)
        {
            int x = Mathf.RoundToInt(region.x);
            int y = Mathf.RoundToInt(region.y);
            int width = Mathf.RoundToInt(region.width);
            int height = Mathf.RoundToInt(region.height);
            if (source == null || width <= 0 || height <= 0)
            {
                return false;
            }

            RenderTexture previous = RenderTexture.active;
            RenderTexture target = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default);
            Texture2D copy = new Texture2D(width, height, TextureFormat.RGBA32, false);
            try
            {
                Graphics.Blit(source, target);
                RenderTexture.active = target;
                copy.ReadPixels(new Rect(x, y, width, height), 0, 0, false);
                copy.Apply(false, false);

                byte[] png = ImageConversion.EncodeToPNG(copy);
                string file = FileName(key);
                string path = Path.Combine(folder, file);
                if (!File.Exists(path) || !File.ReadAllBytes(path).SequenceEqual(png))
                {
                    File.WriteAllBytes(path, png);
                }

                index[key] = file;
                return true;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.Destroy(copy);
            }
        }

        private void ExportFont()
        {
            string file = "PerfectDOSVGA437.ttf";
            string path = Path.Combine(folder, file);
            try
            {
                if (!(stampMatches && File.Exists(path)))
                {
                    byte[] font = FontExporter.Extract(Path.Combine(Application.dataPath, "resources.assets"), "PerfectDOSVGA437");
                    if (font == null)
                    {
                        log.LogInfo("The game font was not found; the menu uses its own font.");
                        return;
                    }

                    if (!File.Exists(path) || !File.ReadAllBytes(path).SequenceEqual(font))
                    {
                        File.WriteAllBytes(path, font);
                    }
                }

                index[BridgeContract.Art.Font] = file;
            }
            catch (Exception exception)
            {
                log.LogWarning($"Could not export the game font: {exception.Message}");
            }
        }

        private static string FileName(string key)
        {
            char[] chars = key.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
            {
                if (!char.IsLetterOrDigit(chars[i]) && chars[i] != '.' && chars[i] != '_' && chars[i] != '-')
                {
                    chars[i] = '_';
                }
            }

            return new string(chars) + ".png";
        }
    }
}
