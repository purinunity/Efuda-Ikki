using UnityEngine;

[CreateAssetMenu(menuName = "Efuda Ikki/Match Result Visual Assets")]
public sealed class MatchResultVisualAssets : ScriptableObject
{
    public Sprite winBackground;
    public Sprite loseBackground;
    [SerializeField] private Sprite[] cpuDefeatSprites = new Sprite[9];

    public Sprite GetCpuDefeatSprite(int level, Sprite fallback)
    {
        if (cpuDefeatSprites == null || level < 1 || level > cpuDefeatSprites.Length) return fallback;
        Sprite sprite = cpuDefeatSprites[level - 1];
        return sprite != null ? sprite : fallback;
    }
}
