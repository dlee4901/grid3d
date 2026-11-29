using UnityEngine;

[CreateAssetMenu(menuName = "ScriptableObjects/TerrainAssets")]
public class TerrainAssets : ScriptableObject, INameId
{
    [field: SerializeField] public string Id { get; private set; }
    public string DisplayName;
    public GameObject Prop;
}
