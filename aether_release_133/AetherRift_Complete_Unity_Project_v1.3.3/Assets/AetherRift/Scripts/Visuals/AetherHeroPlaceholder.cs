using UnityEngine;

namespace AetherRift
{
    /// <summary>
    /// Temporary 3D silhouette for scene composition. This is intentionally labelled
    /// as a placeholder: final heroes need imported, rigged, animated production models.
    /// </summary>
    public static class AetherHeroPlaceholder
    {
        public static GameObject Create(Transform parent, string heroName, Vector3 position,
            Material teamMaterial, Material glowMaterial, bool azure)
        {
            var root = new GameObject(heroName + " | 3D proxy");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = position;

            Material bodyMat = teamMaterial;
            Material trimMat = glowMaterial;

            Part(root.transform, "Lower robe", PrimitiveType.Capsule,
                new Vector3(0f, 0.92f, 0f), new Vector3(0.82f, 0.95f, 0.62f), bodyMat);
            Part(root.transform, "Chest", PrimitiveType.Sphere,
                new Vector3(0f, 1.75f, 0f), new Vector3(0.96f, 0.85f, 0.62f), trimMat);
            Part(root.transform, "Head", PrimitiveType.Sphere,
                new Vector3(0f, 2.55f, 0.02f), new Vector3(0.50f, 0.58f, 0.48f), bodyMat);
            Part(root.transform, "Shoulder L", PrimitiveType.Sphere,
                new Vector3(-0.62f, 1.95f, 0f), new Vector3(0.55f, 0.34f, 0.48f), bodyMat);
            Part(root.transform, "Shoulder R", PrimitiveType.Sphere,
                new Vector3(0.62f, 1.95f, 0f), new Vector3(0.55f, 0.34f, 0.48f), bodyMat);
            Part(root.transform, "Arcane crest", PrimitiveType.Sphere,
                new Vector3(0f, 3.12f, 0f), new Vector3(0.25f, 0.44f, 0.25f), trimMat);
            Part(root.transform, "Back mantle", PrimitiveType.Cube,
                new Vector3(0f, 1.47f, -0.47f), new Vector3(0.98f, 1.35f, 0.12f), bodyMat)
                .transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
            Part(root.transform, "Floating sigil", PrimitiveType.Sphere,
                new Vector3(0f, 3.6f, 0f), Vector3.one * 0.18f, trimMat);
            var ring = Part(root.transform, "Ground identity ring", PrimitiveType.Cylinder,
                new Vector3(0f, -0.25f, 0f), new Vector3(1.75f, 0.035f, 1.75f), trimMat);
            ring.GetComponent<Collider>().enabled = false;

            // Team tint remains obvious in top-down camera framing.
            root.transform.localScale = Vector3.one * (azure ? 1.0f : 1.02f);
            return root;
        }

        private static GameObject Part(Transform parent, string name, PrimitiveType type,
            Vector3 localPosition, Vector3 localScale, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = localScale;
            Renderer renderer = part.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            Collider collider = part.GetComponent<Collider>();
            if (collider != null) collider.enabled = false;
            return part;
        }
    }
}
