using UnityEngine;

[CreateAssetMenu(
    fileName = "Resource",
    menuName = "Monsters and Magic/Resource")]
public class ResourceConfig : ScriptableObject
{
    public string id;
    public string displayName;
    public ResourceKind kind;
    public Sprite icon;
}
