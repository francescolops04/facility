using System;
using UnityEditor;
using UnityEngine;

namespace HorrorAudio.Editor
{
    public static class LightSurfaces
    {
        const string Materials = "Assets/HorrorAudio/Materials/";
        const string Photos = Materials + "Foto/";

        [MenuItem("Horror Audio/Aggiorna superfici leggere")]
        public static void Apply()
        {
            // Poly Haven CC0. Keep one color and one normal map per source.
            var concrete = LoadSurface("concrete_wall_007");
            var floor = LoadSurface("garage_floor");
            var sheet = LoadSurface("rusty_metal_sheet");
            var tread = LoadSurface("metal_plate");

            SetMaterial("Concrete", concrete, new Vector2(3, 2), new Color(.53f, .56f, .57f), .37f, 0, .23f);
            SetMaterial("Floor", floor, new Vector2(4, 4), new Color(.47f, .50f, .53f), .40f, 0, .29f);
            SetMaterial("Metal", sheet, new Vector2(2, 2), new Color(.56f, .62f, .65f), .36f, .30f, .34f);
            SetMaterial("Acciaio brunito", sheet, Vector2.one, new Color(.59f, .64f, .66f), .26f, .42f, .38f);
            SetMaterial("Smalto macchine", sheet, Vector2.one, new Color(.31f, .69f, .63f), .27f, .18f, .38f);
            SetMaterial("Lamiera officina", tread, new Vector2(17, 12), new Color(.69f, .73f, .73f), .50f, .39f, .36f);
            AssetDatabase.SaveAssets();
            Debug.Log("FACILITY_PHOTO_SURFACES_OK: 4 materiali fotografici, 8 mappe a 512 pixel.");
        }

        static (Texture2D color, Texture2D normal) LoadSurface(string asset)
        {
            return (LoadTexture(asset, "diff", false), LoadTexture(asset, "nor_gl", true));
        }

        static Texture2D LoadTexture(string asset, string suffix, bool normal)
        {
            string path = Photos + asset + "_" + suffix + ".jpg";
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
                throw new InvalidOperationException("Mappa mancante: " + path);

            var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            string source = "CC0 — https://polyhaven.com/a/" + asset;
            if (importer.textureType != type || importer.maxTextureSize != 512 || !importer.mipmapEnabled ||
                importer.isReadable || importer.wrapMode != TextureWrapMode.Repeat || importer.filterMode != FilterMode.Trilinear ||
                importer.textureCompression != TextureImporterCompression.Compressed || importer.anisoLevel != 4 ||
                importer.alphaSource != TextureImporterAlphaSource.None || importer.userData != source)
            {
                importer.textureType = type;
                importer.maxTextureSize = 512;
                importer.mipmapEnabled = true;
                importer.isReadable = false;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Trilinear;
                importer.textureCompression = TextureImporterCompression.Compressed;
                importer.anisoLevel = 4;
                importer.alphaSource = TextureImporterAlphaSource.None;
                importer.userData = source;
                importer.SaveAndReimport();
            }
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!texture || texture.width != 512 || texture.height != 512)
                throw new InvalidOperationException("Dimensione mappa inattesa: " + path);
            return texture;
        }

        static void SetMaterial(string name, (Texture2D color, Texture2D normal) maps, Vector2 tiles, Color tint,
            float relief, float metal, float smoothness)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(Materials + name + ".mat");
            if (!material || !material.HasProperty("_BumpMap"))
                throw new InvalidOperationException("Materiale Lit mancante: " + name);
            material.SetTexture("_BaseMap", maps.color);
            material.SetTextureScale("_BaseMap", tiles);
            material.SetTexture("_BumpMap", maps.normal);
            material.SetFloat("_BumpScale", relief);
            material.SetColor("_BaseColor", tint);
            material.SetFloat("_Metallic", metal);
            material.SetFloat("_Smoothness", smoothness);
            material.EnableKeyword("_NORMALMAP");
            EditorUtility.SetDirty(material);
        }
    }
}
