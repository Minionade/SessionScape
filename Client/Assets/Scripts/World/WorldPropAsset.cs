using SessionScape.Main.World;
using UnityEngine;

public class WorldPropAsset : MonoBehaviour, IWorldAsset
{
    [SerializeField] private int assetId;
    [SerializeField] private string assetLabel;
    [SerializeField] private int instanceId;

    private Renderer[] _renderers;
    private Color[] _originalColors;
    private MaterialPropertyBlock _propertyBlock;
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    public int AssetId => assetId;
    public string AssetLabel => assetLabel;
    public int InstanceId { get => instanceId; set => instanceId = value; }

    private void Awake()
    {
        CacheRenderers();
    }

    private void CacheRenderers()
    {
        if (_renderers != null)
            return;

        _renderers = GetComponentsInChildren<Renderer>(true);
        _originalColors = new Color[_renderers.Length];
        _propertyBlock = new MaterialPropertyBlock();

        for (int i = 0; i < _renderers.Length; i++)
        {
            Material material = _renderers[i].sharedMaterial;
            if (material != null && material.HasProperty(BaseColorId))
                _originalColors[i] = material.GetColor(BaseColorId);
            else if (material != null && material.HasProperty(ColorId))
                _originalColors[i] = material.GetColor(ColorId);
            else
                _originalColors[i] = Color.white;
        }
    }

    public void SetDepleted(bool depleted)
    {
        CacheRenderers();

        for (int i = 0; i < _renderers.Length; i++)
        {
            Renderer renderer = _renderers[i];
            Material material = renderer.sharedMaterial;
            if (material == null)
                continue;

            int colorProperty = material.HasProperty(BaseColorId) ? BaseColorId :
                material.HasProperty(ColorId) ? ColorId : 0;
            if (colorProperty == 0)
                continue;

            renderer.GetPropertyBlock(_propertyBlock);
            Color color = _originalColors[i];
            if (depleted)
                color = Color.Lerp(color, new Color(0.28f, 0.28f, 0.28f, color.a), 0.72f);

            _propertyBlock.SetColor(colorProperty, color);
            renderer.SetPropertyBlock(_propertyBlock);
        }
    }

    public bool Validate(out string error)
    {
        if (assetId < 0) { error = "AssetId not set"; return false; }
        if (string.IsNullOrEmpty(assetLabel)) { error = "AssetLabel not set"; return false; }

        error = null;
        return true;
    }
}
