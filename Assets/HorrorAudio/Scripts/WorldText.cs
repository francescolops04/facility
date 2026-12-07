using UnityEngine;

namespace HorrorAudio
{
    // Legacy TextMesh defaults can render through geometry. Use the font atlas
    // with a depth-tested world shader and follow dynamic font atlas rebuilds.
    [ExecuteAlways, RequireComponent(typeof(TextMesh))]
    public sealed class WorldText : MonoBehaviour
    {
        public Shader fontShader;
        TextMesh text;
        Material material;
        void OnEnable()
        {
            text=GetComponent<TextMesh>();
            var shader=fontShader != null ? fontShader : Shader.Find("HorrorAudio/WorldText");
            if (!shader || !text.font) return;
            material=new Material(shader) { hideFlags=HideFlags.HideAndDontSave };
            text.font.RequestCharactersInTexture(text.text,text.fontSize,text.fontStyle);
            GetComponent<Renderer>().sharedMaterial=material;
            Sync(text.font);
            Font.textureRebuilt+=Sync;
        }
        void Sync(Font font)
        {
            if (material && text && font==text.font) material.mainTexture=font.material.mainTexture;
        }
        void OnDisable()
        {
            Font.textureRebuilt-=Sync;
            if (text && text.font) GetComponent<Renderer>().sharedMaterial=text.font.material;
            if (!material) return;
            if (Application.isPlaying) Destroy(material); else DestroyImmediate(material);
        }
    }
}
