using UnityEngine;

namespace Scripts.View
{
    public static class BoardVisuals
    {
        public static void EnsureCollider(GameObject target)
        {
            if (target.GetComponentInChildren<Collider>() != null)
                return;

            BoxCollider boxCollider = target.AddComponent<BoxCollider>();
            Renderer[] renderers = target.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                boxCollider.size = Vector3.one;
                return;
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);

            Vector3 lossyScale = target.transform.lossyScale;
            boxCollider.center = target.transform.InverseTransformPoint(bounds.center);
            boxCollider.size = new Vector3(
                bounds.size.x / Mathf.Max(0.0001f, Mathf.Abs(lossyScale.x)),
                bounds.size.y / Mathf.Max(0.0001f, Mathf.Abs(lossyScale.y)),
                bounds.size.z / Mathf.Max(0.0001f, Mathf.Abs(lossyScale.z)));
        }

        public static TextMesh CreateWorldLabel(Transform parent, string text, Vector3 position)
        {
            string content = string.IsNullOrEmpty(text) ? "?" : text;
            GameObject labelObject = new GameObject("Label_" + content, typeof(TextMesh));
            labelObject.transform.SetParent(parent, false);
            labelObject.transform.position = position;

            TextMesh textMesh = labelObject.GetComponent<TextMesh>();
            textMesh.text = content;
            textMesh.font = GetDefaultFont();
            textMesh.fontSize = 48;
            textMesh.characterSize = 0.1f;
            textMesh.anchor = TextAnchor.MiddleCenter;
            textMesh.alignment = TextAlignment.Center;
            textMesh.color = new Color(1f, 1f, 1f, 0.92f);

            MeshRenderer renderer = labelObject.GetComponent<MeshRenderer>();
            if (textMesh.font != null)
                renderer.sharedMaterial = textMesh.font.material;

            labelObject.AddComponent<Billboard>();
            return textMesh;
        }

        private static Font cachedFont;

        private static Font GetDefaultFont()
        {
            if (cachedFont != null)
                return cachedFont;

            cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (cachedFont == null)
                cachedFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (cachedFont == null)
                cachedFont = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial", "Liberation Sans" }, 48);
            return cachedFont;
        }
    }
}
