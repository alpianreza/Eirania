using Eirania.Core;
using Eirania.UI;
using UnityEngine;

namespace Eirania.App
{
    /// <summary>
    /// Builds 1.00m Unity-primitive greybox stand-ins for the 4 canonical V2 Indonesian characters.
    /// NOT final 3D art (final character models are frozen pending visual approval).
    /// </summary>
    public static class GreyboxAvatarFactory
    {
        public static GameObject Create(string characterId, Transform parent, Vector3 localPosition)
        {
            string cid = CharacterRoster.IsValidCharacterId(characterId) ? characterId : CharacterRoster.Girl02;
            GameObject root = new GameObject("Greybox_" + cid);
            if (parent != null) root.transform.SetParent(parent, false);
            root.transform.localPosition = localPosition;

            Color primary = EiraniaTheme.GetCharacterPrimaryColor(cid);
            Color accent = EiraniaTheme.GetCharacterAccentColor(cid);

            // Legs / base (0.00 - 0.30m)
            CreatePart(PrimitiveType.Cylinder, "Legs", root.transform, new Vector3(0f, 0.15f, 0f), new Vector3(0.28f, 0.15f, 0.24f), accent);
            // Torso / outfit (0.30 - 0.64m)
            CreatePart(PrimitiveType.Capsule, "Torso", root.transform, new Vector3(0f, 0.47f, 0f), new Vector3(0.36f, 0.22f, 0.28f), primary);
            // Head (0.64 - 1.00m) - 1:2.8 stylized child ratio
            CreatePart(PrimitiveType.Sphere, "Head", root.transform, new Vector3(0f, 0.80f, 0f), new Vector3(0.36f, 0.36f, 0.36f), EiraniaTheme.SkinSawoMatang);

            // Distinct V2 silhouette markers (greybox primitives only)
            if (cid == CharacterRoster.Boy01)
            {
                // IB1: Aviator goggles on forehead
                CreatePart(PrimitiveType.Cube, "Goggles", root.transform, new Vector3(0f, 0.90f, 0.15f), new Vector3(0.28f, 0.08f, 0.08f), EiraniaTheme.SunGold);
            }
            else if (cid == CharacterRoster.Boy02)
            {
                // IB3: Rounded navy peci cap
                CreatePart(PrimitiveType.Cylinder, "Peci", root.transform, new Vector3(0f, 0.96f, 0f), new Vector3(0.30f, 0.07f, 0.30f), EiraniaTheme.Boy02Peci);
            }
            else if (cid == CharacterRoster.Girl01)
            {
                // IG1: Single ponytail (kuncir kuda satu) + yellow bow
                CreatePart(PrimitiveType.Sphere, "HairCap", root.transform, new Vector3(0f, 0.84f, -0.02f), new Vector3(0.37f, 0.32f, 0.36f), EiraniaTheme.DeepNavy);
                CreatePart(PrimitiveType.Sphere, "SinglePonytail", root.transform, new Vector3(0f, 0.90f, -0.24f), new Vector3(0.18f, 0.22f, 0.18f), EiraniaTheme.DeepNavy);
                CreatePart(PrimitiveType.Cube, "PonytailBow", root.transform, new Vector3(0f, 0.95f, -0.17f), new Vector3(0.18f, 0.07f, 0.06f), EiraniaTheme.Girl01Bow);
            }
            else
            {
                // IG3: Instant sporty bergo hijab (mustard yellow) covering hair & neck
                CreatePart(PrimitiveType.Sphere, "BergoHood", root.transform, new Vector3(0f, 0.82f, -0.02f), new Vector3(0.41f, 0.40f, 0.40f), EiraniaTheme.Girl02Bergo);
                CreatePart(PrimitiveType.Cylinder, "BergoDrape", root.transform, new Vector3(0f, 0.62f, 0f), new Vector3(0.38f, 0.12f, 0.34f), EiraniaTheme.Girl02Bergo);
            }

            LipSyncDriver lip = root.AddComponent<LipSyncDriver>();
            CharacterAnimatorDriver driver = root.AddComponent<CharacterAnimatorDriver>();
            driver.Initialize(cid, null, null, lip);
            return root;
        }

        public static ICharacterAvatarView CreateView(string characterId, Transform parent, Vector3 localPosition)
        {
            string cid = CharacterRoster.IsValidCharacterId(characterId) ? characterId : CharacterRoster.Girl02;
            GameObject prefab = Resources.Load<GameObject>("Characters/" + cid);
            if (prefab != null)
            {
                GameObject inst = Object.Instantiate(prefab, parent);
                inst.name = "Avatar_" + cid;
                inst.transform.localPosition = localPosition;
                LipSyncDriver lip = inst.GetComponent<LipSyncDriver>();
                if (lip == null) lip = inst.AddComponent<LipSyncDriver>();
                CharacterAnimatorDriver drv = inst.GetComponent<CharacterAnimatorDriver>();
                if (drv == null) drv = inst.AddComponent<CharacterAnimatorDriver>();
                drv.Initialize(cid, inst.GetComponentInChildren<Animator>(), inst.GetComponentInChildren<SkinnedMeshRenderer>(), lip);
                return drv;
            }
            GameObject grey = Create(cid, parent, localPosition);
            return grey.GetComponent<CharacterAnimatorDriver>();
        }

        private static GameObject CreatePart(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Object.Destroy(col);
                else Object.DestroyImmediate(col);
            }
            ApplyColor(go, color);
            return go;
        }

        public static void ApplyColor(GameObject go, Color color)
        {
            Renderer r = go.GetComponent<Renderer>();
            if (r == null) return;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) return;

            Material mat = new Material(shader);
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            r.sharedMaterial = mat;
        }
    }
}
