using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace KulSunagi.Editor
{
    /// <summary>Kahramanlar, hazine sandığı ve eşya malzemeleri.</summary>
    public static partial class SahneKurucu
    {
        /// <summary>CharacterId sırasıyla: FBX, doku, malzeme adı ve gizlenecek el eşyaları (her kahraman tek silah setiyle görünür).</summary>
        public static readonly (CharacterId id, string fbx, string texture, string material, string[] hide)[] Kahramanlar =
        {
            (CharacterId.Buyucu, Art + "/Mage.fbx", Art + "/mage_texture.png", "Buyucu", new[] { "Spellbook", "Spellbook_open", "1H_Wand" }),
            (CharacterId.Sovalye, Art + "/Knight.fbx", Art + "/knight_texture.png", "Sovalye", new[] { "1H_Sword_Offhand", "Badge_Shield", "Rectangle_Shield", "Spike_Shield", "2H_Sword" }),
            (CharacterId.Barbar, Art + "/Barbarian.fbx", Art + "/barbarian_texture.png", "Barbar", new[] { "1H_Axe_Offhand", "Barbarian_Round_Shield", "1H_Axe", "Mug" }),
            (CharacterId.Haydut, Art + "/Rogue.fbx", Art + "/rogue_texture.png", "Haydut", new[] { "1H_Crossbow", "2H_Crossbow", "Throwable" }),
        };

        public static Material KahramanMalzemesi(CharacterId id)
        {
            var k = Kahramanlar[(int)id];
            return Malzeme(k.material, Color.white, AssetDatabase.LoadAssetAtPath<Texture2D>(k.texture));
        }

        public static void GizliParcalariKapat(GameObject model, string[] hide)
        {
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
                if (hide.Contains(t.name)) t.gameObject.SetActive(false);
        }

        /// <summary>Eşya FBX'leri için dokulu malzeme (KayKit eşyaları kahraman dokularını paylaşır).</summary>
        public static Material EsyaMalzemesi(string texture)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Art/Items/{texture}_texture.png");
            return Malzeme("Esya_" + texture, Color.white, tex, smooth: 0.35f);
        }

        public static Mesh EsyaMesh(string name) =>
            AssetDatabase.LoadAllAssetsAtPath($"{Root}/Art/Items/{name}.fbx").OfType<Mesh>().First();

        static void EsyaModelleriniAyarla()
        {
            foreach (var path in System.IO.Directory.GetFiles(Root + "/Art/Items", "*.fbx").Select(p => p.Replace('\\', '/')))
            {
                var imp = (ModelImporter)AssetImporter.GetAtPath(path);
                imp.animationType = ModelImporterAnimationType.None;
                imp.importAnimation = false;
                imp.materialImportMode = ModelImporterMaterialImportMode.None;
                imp.SaveAndReimport();
            }
        }

        /// <summary>Oyuncu kökünün altına dört kahraman modelini kurar; seçilmeyenler kapalı durur.</summary>
        static GameObject[] KahramanModelleri(Transform root, RuntimeAnimatorController ac)
        {
            var models = new GameObject[Kahramanlar.Length];
            for (int i = 0; i < Kahramanlar.Length; i++)
            {
                var k = Kahramanlar[i];
                var m = Model(k.fbx, root, 1.0f, KahramanMalzemesi(k.id), ac, AnimatorCullingMode.AlwaysAnimate);
                m.name = "Model_" + k.material;
                GizliParcalariKapat(m, k.hide);
                m.SetActive(i == 0);
                models[i] = m;
            }
            return models;
        }

        /// <summary>Hazine sandığı: gövde + menteşeden dönen kapak + altın ışık.</summary>
        static GameObject SandikPrefabi()
        {
            var root = new GameObject("Sandik");
            var body = (GameObject)PrefabUtility.InstantiatePrefab(DunyaKurucu.Model("Sandik_Govde"));
            PrefabUtility.UnpackPrefabInstance(body, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            body.transform.SetParent(root.transform, false);
            var lidPivot = new GameObject("Kapak").transform;
            lidPivot.SetParent(root.transform, false);
            lidPivot.localPosition = new Vector3(0f, 0.68f, -0.43f);
            var lid = (GameObject)PrefabUtility.InstantiatePrefab(DunyaKurucu.Model("Sandik_Kapak"));
            PrefabUtility.UnpackPrefabInstance(lid, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            lid.transform.SetParent(lidPivot, false);
            var light = new GameObject("Isik").AddComponent<Light>();
            light.transform.SetParent(root.transform, false);
            light.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            light.type = LightType.Point;
            light.color = new Color(1f, 0.75f, 0.35f);
            light.range = 7f;
            light.intensity = 3f;
            light.shadows = LightShadows.None;
            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.On;
            return KaydetPrefab(root, "Sandik");
        }
    }
}
