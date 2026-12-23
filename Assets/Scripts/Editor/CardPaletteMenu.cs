using UnityEditor;
using UnityEngine;

public static class CardPaletteMenu
{
    private const string CardPalettePath = "Assets/ScriptableObjects/Palettes/CardPalette.asset";
    private const string UIPalettePath = "Assets/ScriptableObjects/Palettes/UIPalette.asset";

    [MenuItem("Tools/Create Card Palette Asset")]
    public static void CreateAndLinkCardPalette()
    {
        var palette = AssetDatabase.LoadAssetAtPath<CardPalette>(CardPalettePath);
        if (palette == null)
        {
            palette = ScriptableObject.CreateInstance<CardPalette>();
            AssetDatabase.CreateAsset(palette, CardPalettePath);
            AssetDatabase.SaveAssets();
        }

        var uiPalette = AssetDatabase.LoadAssetAtPath<UIPalette>(UIPalettePath);
        if (uiPalette != null)
        {
            var so = new SerializedObject(uiPalette);
            var prop = so.FindProperty("_cardPalette");
            if (prop != null && prop.objectReferenceValue != palette)
            {
                prop.objectReferenceValue = palette;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(uiPalette);
                AssetDatabase.SaveAssets();
            }
        }

        Selection.activeObject = palette;
        EditorGUIUtility.PingObject(palette);
    }
}
