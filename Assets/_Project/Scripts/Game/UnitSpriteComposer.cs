using System.Collections.Generic;
using System.Text;
using UnityEngine;
using WarOfChampions.Core;
using WarOfChampions.Data;

namespace WarOfChampions.Game
{
    /// <summary>
    /// CP-10: Sichtbare Ausrüstung. Setzt das Feld-Sprite einer Figur aus Schichten zusammen
    /// (Körper, Rüstung, Helm, Schild, Waffe) und merkt sich jede Kombination. So braucht jede
    /// Figur im Kampf nur ein einziges Bild, egal wie viele Schichten sie trägt.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class UnitSpriteComposer
    {
        /// <summary>Zeichen-Reihenfolge von hinten nach vorne.</summary>
        private static readonly EquipmentSlot[] DrawOrder =
        {
            EquipmentSlot.Armor, EquipmentSlot.Helmet, EquipmentSlot.Accessory, EquipmentSlot.Shield, EquipmentSlot.Weapon,
        };

        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        private static readonly Dictionary<Sprite, int> SpriteIds = new Dictionary<Sprite, int>();
        private static readonly HashSet<string> Warned = new HashSet<string>();

        /// <summary>Anzahl der gemerkten Kombinationen (für Tests).</summary>
        public static int CachedCount => Cache.Count;

        public static void ClearCache()
        {
            foreach (var sprite in Cache.Values)
            {
                if (sprite == null) continue;
                Release(sprite.texture);
                Release(sprite);
            }
            Cache.Clear();
        }

        private static void Release(Object o)
        {
            if (Application.isPlaying) Object.Destroy(o);
            else Object.DestroyImmediate(o);
        }

        /// <summary>
        /// Fertiges Bild für Körper + Ausrüstung. Ohne Schichten kommt der Körper selbst zurück.
        /// Ist ein Bild nicht lesbar, wird es ausgelassen (mit einer Warnung), nie ein Absturz.
        /// </summary>
        public static Sprite Compose(Sprite body, IEnumerable<ItemDefinition> items)
        {
            if (body == null) return null;
            var layers = LayersFor(items);
            if (layers.Count == 0 || !IsReadable(body)) return body;

            var key = Key(body, layers);
            if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;

            var pixels = Build(body, layers, out var w, out var h);

            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "Figur " + key,
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true); // danach nicht mehr lesbar: spart Speicher
            var pivot = new Vector2(body.pivot.x / w, body.pivot.y / h);
            var sprite = Sprite.Create(texture, new Rect(0, 0, w, h), pivot, body.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprite.name = texture.name;
            Cache[key] = sprite;
            return sprite;
        }

        /// <summary>Nur die Pixel (z. B. für Vorschaubilder). Null, wenn der Körper nicht lesbar ist.</summary>
        public static Color32[] ComposePixels(Sprite body, IEnumerable<ItemDefinition> items, out int width, out int height)
        {
            width = height = 0;
            if (body == null || !IsReadable(body)) return null;
            return Build(body, LayersFor(items), out width, out height);
        }

        private static List<Sprite> LayersFor(IEnumerable<ItemDefinition> items)
        {
            var layers = new List<Sprite>();
            var bySlot = new Dictionary<EquipmentSlot, ItemDefinition>();
            if (items != null)
                foreach (var item in items)
                    if (item != null && item.FieldLayer != null) bySlot[item.Slot] = item;
            foreach (var slot in DrawOrder)
                if (bySlot.TryGetValue(slot, out var item) && IsReadable(item.FieldLayer)) layers.Add(item.FieldLayer);
            return layers;
        }

        private static Color32[] Build(Sprite body, List<Sprite> layers, out int w, out int h)
        {
            w = (int)body.rect.width;
            h = (int)body.rect.height;
            var pixels = Read(body);
            foreach (var layer in layers) Blend(pixels, w, h, layer);
            return pixels;
        }

        /// <summary>Bequem für die Armee: Körper der Variante + alle angelegten Gegenstände.</summary>
        public static Sprite Compose(UnitVariantDefinition variant, Loadout<ItemDefinition> loadout) =>
            variant == null ? null : Compose(variant.FieldSprite, loadout?.All);

        private static string Key(Sprite body, List<Sprite> layers)
        {
            var sb = new StringBuilder();
            sb.Append(IdOf(body));
            foreach (var l in layers) sb.Append('+').Append(IdOf(l));
            return sb.ToString();
        }

        /// <summary>Eigene, laufende Nummer pro Bild, damit der Schlüssel eindeutig ist.</summary>
        private static int IdOf(Sprite sprite)
        {
            if (!SpriteIds.TryGetValue(sprite, out var id))
            {
                id = SpriteIds.Count + 1;
                SpriteIds[sprite] = id;
            }
            return id;
        }

        private static bool IsReadable(Sprite sprite)
        {
            if (sprite.texture != null && sprite.texture.isReadable) return true;
            if (Warned.Add(sprite.name))
                Debug.LogWarning($"[UnitSpriteComposer] Bild „{sprite.name}“ ist nicht lesbar (Read/Write im Import einschalten). Schicht wird ausgelassen.");
            return false;
        }

        private static Color32[] Read(Sprite sprite)
        {
            var r = sprite.rect;
            var colors = sprite.texture.GetPixels((int)r.x, (int)r.y, (int)r.width, (int)r.height);
            var result = new Color32[colors.Length];
            for (var i = 0; i < colors.Length; i++) result[i] = colors[i];
            return result;
        }

        /// <summary>Legt eine Schicht darüber. Gleiche Fußlinie: unten bündig, waagerecht mittig.</summary>
        private static void Blend(Color32[] target, int w, int h, Sprite layer)
        {
            var src = Read(layer);
            var lw = (int)layer.rect.width;
            var lh = (int)layer.rect.height;
            var offsetX = (w - lw) / 2;
            for (var y = 0; y < lh && y < h; y++)
            for (var x = 0; x < lw; x++)
            {
                var tx = x + offsetX;
                if (tx < 0 || tx >= w) continue;
                var c = src[y * lw + x];
                if (c.a == 0) continue;
                var i = y * w + tx;
                target[i] = c.a == 255 ? c : Color32.Lerp(target[i], new Color32(c.r, c.g, c.b, 255), c.a / 255f);
            }
        }
    }
}
