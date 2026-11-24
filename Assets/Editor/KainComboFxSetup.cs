using System;
using System.IO;
using CoreBrawl;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class KainComboFxSetup
{
    public const string ScenePath="Assets/Scenes/Test_KainComboFX.unity";
    const string ArtPath="Assets/Art/KainComboFX/Sprite_ComboSlash.png";
    static KainComboFxSetup() { EditorApplication.update+=Poll; }
    static void Poll()
    {
        if(EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists("Temp/KainComboFX.request")) return;
        File.Delete("Temp/KainComboFX.request");
        try { if(File.Exists(ScenePath)) UpdateScene(); else Build(); File.WriteAllText("Temp/KainComboFX.result","PASS"); }
        catch(Exception e) { File.WriteAllText("Temp/KainComboFX.result",e.ToString()); Debug.LogException(e); }
    }
    [MenuItem("Core Brawl/FX/Create Kain Combo Test Scene")]
    public static void Build()
    {
        if(File.Exists(ScenePath)) throw new InvalidOperationException("Test scene already exists; open it instead of overwriting it.");
        AssetDatabase.ImportAsset(ArtPath);
        var importer=(TextureImporter)AssetImporter.GetAtPath(ArtPath);
        importer.textureType=TextureImporterType.Sprite; importer.spriteImportMode=SpriteImportMode.Single;
        importer.spritePixelsPerUnit=600; importer.alphaIsTransparency=true;
        importer.mipmapEnabled=false; importer.npotScale=TextureImporterNPOTScale.None;
        importer.maxTextureSize=4096; importer.textureCompression=TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        var slash=AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath);
        if(slash==null) throw new Exception("Missing slash sprite");
        var previous=SceneManager.GetActiveScene();
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        try
        {
            SceneManager.SetActiveScene(scene);
            var camera=new GameObject("Camera_FxPreview").AddComponent<Camera>();
            camera.transform.position=new Vector3(.6f,2,-10); camera.orthographic=true; camera.orthographicSize=4;
            camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=new Color(.075f,.065f,.06f);
            var root=new GameObject("Controller_KainComboPreview");
            var preview=root.AddComponent<KainComboFxPreview>();
            var fighter=new GameObject("Sprite_Kain").AddComponent<SpriteRenderer>();
            fighter.transform.SetParent(root.transform,false); fighter.sortingOrder=1;
            var material=new Material(Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(material,"Assets/Art/KainComboFX/Material_ComboPreview.mat");
            fighter.sharedMaterial=material;
            var serialized=new SerializedObject(preview);
            ConfigureRoll(serialized);
            serialized.FindProperty("fighter").objectReferenceValue=fighter;
            serialized.FindProperty("fighterAtlas").objectReferenceValue=Resources.Load<Texture2D>("TrainingInk/Sprite_InkWarrior");
            serialized.FindProperty("fighterData").objectReferenceValue=Resources.Load<TextAsset>("TrainingInk/Sprite_InkWarrior");
            var array=serialized.FindProperty("slashes"); array.arraySize=4;
            for(int i=0;i<4;i++)
            {
                var renderer=new GameObject($"VFX_ComboSlash{i+1}").AddComponent<SpriteRenderer>();
                renderer.transform.SetParent(root.transform,false); renderer.sprite=slash; renderer.sharedMaterial=material;
                renderer.sortingOrder=2+i; renderer.enabled=false;
                array.GetArrayElementAtIndex(i).objectReferenceValue=renderer;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            if(!new WarriorSprite().IsValid) throw new Exception("Missing warrior animation");
            if(KainComboFxPreview.HitAge(.24f,1,-1)!=0 || KainComboFxPreview.HitAge(0,0,1)!=-1)
                throw new Exception("Combo timing mismatch");
            EditorSceneManager.SaveScene(scene,ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("Kain combo FX scene created and checked: "+ScenePath);
        }
        finally { SceneManager.SetActiveScene(previous); EditorSceneManager.CloseScene(scene,true); }
        UpdateScene();
    }
    static void ConfigureRoll(SerializedObject serialized)
    {
            const string rollPath="Assets/Art/KainComboFX/Sprite_KainDoubleJump.png";
            AssetDatabase.ImportAsset(rollPath);
            var rollImporter=(TextureImporter)AssetImporter.GetAtPath(rollPath);
            rollImporter.textureType=TextureImporterType.Default;
            rollImporter.alphaIsTransparency=true; rollImporter.mipmapEnabled=false;
            rollImporter.npotScale=TextureImporterNPOTScale.None;
            rollImporter.maxTextureSize=4096; rollImporter.textureCompression=TextureImporterCompression.Uncompressed;
            rollImporter.filterMode=FilterMode.Point;
            rollImporter.SaveAndReimport();
            var rollAtlas=AssetDatabase.LoadAssetAtPath<Texture2D>(rollPath);
            if(rollAtlas==null || rollAtlas.width!=960 || rollAtlas.height!=640) throw new Exception("Invalid double-jump atlas");
            serialized.FindProperty("doubleJumpAtlas").objectReferenceValue=rollAtlas;
    }
    [MenuItem("Core Brawl/FX/Update and Check Kain Combo Test Scene")]
    public static void UpdateScene()
    {
        var scene=SceneManager.GetSceneByPath(ScenePath);
        bool alreadyLoaded=scene.isLoaded;
        if(!alreadyLoaded) scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
        try
        {
            KainComboFxPreview preview=null;
            foreach(var root in scene.GetRootGameObjects())
                if(root.TryGetComponent<KainComboFxPreview>(out var found)) preview=found;
            if(preview==null) throw new Exception("Preview controller missing");
            var serialized=new SerializedObject(preview);
            ConfigureRoll(serialized);
            var array=serialized.FindProperty("slashes");
            while(array.arraySize<7)
            {
                int index=array.arraySize;
                var original=(SpriteRenderer)array.GetArrayElementAtIndex(0).objectReferenceValue;
                var extra=UnityEngine.Object.Instantiate(original,original.transform.parent);
                extra.name=index==4?"VFX_Thrust":index==5?"VFX_RisingCut":"VFX_ComboSlash4";
                extra.sortingOrder=2+index; extra.enabled=false;
                array.arraySize=index+1;
                array.GetArrayElementAtIndex(index).objectReferenceValue=extra;
            }
            string[] paths={ArtPath,"Assets/Art/KainComboFX/Sprite_ComboSecond.png","Assets/Art/KainComboFX/Sprite_ComboRise.png","Assets/Art/KainComboFX/Sprite_ComboFinish.png","Assets/Art/KainComboFX/Sprite_SideSmash.png","Assets/Art/KainComboFX/Sprite_UpSmash.png","Assets/Art/KainComboFX/Sprite_DownSmash.png"};
            for(int i=0;i<paths.Length;i++)
            {
                AssetDatabase.ImportAsset(paths[i]);
                var importer=(TextureImporter)AssetImporter.GetAtPath(paths[i]);
                importer.textureType=TextureImporterType.Sprite; importer.spriteImportMode=SpriteImportMode.Single;
                importer.spritePixelsPerUnit=600; importer.alphaIsTransparency=true;
                importer.mipmapEnabled=false; importer.npotScale=TextureImporterNPOTScale.None;
                importer.maxTextureSize=4096; importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
                var renderer=(SpriteRenderer)array.GetArrayElementAtIndex(i).objectReferenceValue;
                if(i>=4) renderer.name=i==6?"VFX_DownSmash":i==4?"VFX_SideSmash":"VFX_UpSmash";
                renderer.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(paths[i]);
                if(renderer.sprite==null) throw new Exception("Missing sprite: "+paths[i]);
                EditorUtility.SetDirty(renderer);
            }
            for(int i=1;i<4;i++)
            {
                float start=KainComboFxPreview.HitStart(i);
                if(KainComboFxPreview.ActiveHit(start-.001f)!=i-1 || KainComboFxPreview.ActiveHit(start)!=i ||
                   Mathf.Abs(KainComboFxPreview.HitStart(i-1)+KainComboFxPreview.HitDuration(i-1)-start)>.0001f ||
                   KainComboFxPreview.AttackFrame(i-1,KainComboFxPreview.HitDuration(i-1)-.001f)!=KainComboFxPreview.AttackFrame(i,0))
                    throw new Exception("Combo pose continuity failed: "+i);
            }
            if(KainComboFxPreview.HitAge(0,0,1)!=-1 || KainComboFxPreview.AttackFrame(1,.06f)!=15 || KainComboFxPreview.AttackFrame(2,.06f)!=15 || KainComboFxPreview.AttackFrame(3,.15f)!=16)
                throw new Exception("Single hit / contact timing failed");
            if(!KainComboFxPreview.CanChain(0,true) || !KainComboFxPreview.CanChain(1,true) ||
               !KainComboFxPreview.CanChain(2,true) || KainComboFxPreview.CanChain(3,true) || KainComboFxPreview.CanChain(0,false) ||
               !KainComboFxPreview.IsDoubleTap(1,1,.2f) || KainComboFxPreview.IsDoubleTap(1,-1,.2f) ||
               KainComboFxPreview.IsDoubleTap(1,1,.3f)) throw new Exception("Manual combo / dash checks failed");
            KainComboFxPreview.CheckManualSimulation();
            ConfigureUltimate(preview);
            KainUltimatePreview.CheckSimulation();
            serialized.FindProperty("autoLoop").boolValue=false;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Kain combo: distinct sprites and continuous pose/timing checks PASS");
        }
        finally { if(!alreadyLoaded) EditorSceneManager.CloseScene(scene,true); }
    }
    static void ConfigureUltimate(KainComboFxPreview preview)
    {
        var lab=preview.GetComponent<KainUltimatePreview>();
        if(lab==null) lab=preview.gameObject.AddComponent<KainUltimatePreview>();
        var data=new SerializedObject(lab);
        const string hurtPath="Assets/Art/KainComboFX/Sprite_KainUltimateHurt.png";
        AssetDatabase.ImportAsset(hurtPath);
        var hurtImporter=(TextureImporter)AssetImporter.GetAtPath(hurtPath);
        hurtImporter.textureType=TextureImporterType.Default;
        hurtImporter.alphaIsTransparency=true; hurtImporter.mipmapEnabled=false;
        hurtImporter.npotScale=TextureImporterNPOTScale.None;
        hurtImporter.maxTextureSize=2048; hurtImporter.textureCompression=TextureImporterCompression.Uncompressed;
        hurtImporter.SaveAndReimport();
        var hurtAtlas=AssetDatabase.LoadAssetAtPath<Texture2D>(hurtPath);
        if(hurtAtlas==null || hurtAtlas.width!=1280 || hurtAtlas.height!=320) throw new Exception("Invalid ultimate hurt poses");
        data.FindProperty("hurtAtlas").objectReferenceValue=hurtAtlas;
        var source=new SerializedObject(preview);
        var fighter=(SpriteRenderer)source.FindProperty("fighter").objectReferenceValue;
        var targets=data.FindProperty("dummies");
        if(targets.arraySize==0)
        {
            targets.arraySize=2;
            for(int i=0;i<2;i++)
            {
                var dummy=new GameObject("Sprite_UltimateDummy"+(i+1)).AddComponent<SpriteRenderer>();
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(dummy.gameObject,preview.gameObject.scene);
                dummy.transform.position=new Vector3(2.2f+i*1.2f,0,0);
                dummy.sprite=fighter.sprite; dummy.sharedMaterial=fighter.sharedMaterial;
                dummy.color=new Color(.55f,.7f,.8f); dummy.flipX=true; dummy.sortingOrder=1;
                targets.GetArrayElementAtIndex(i).objectReferenceValue=dummy;
            }
        }
        var effects=data.FindProperty("effects");
        string[] paths={"Assets/Art/KainComboFX/Sprite_UltimateOpening.png","Assets/Art/KainComboFX/Sprite_UltimateRush.png","Assets/Art/KainComboFX/Sprite_UltimateRush.png","Assets/Art/KainComboFX/Sprite_UltimateFinish.png"};
        effects.arraySize=4;
        for(int i=0;i<4;i++)
        {
            AssetDatabase.ImportAsset(paths[i]);
            var importer=(TextureImporter)AssetImporter.GetAtPath(paths[i]);
            importer.textureType=TextureImporterType.Sprite; importer.spriteImportMode=SpriteImportMode.Single;
            importer.alphaIsTransparency=true; importer.mipmapEnabled=false;
            importer.npotScale=TextureImporterNPOTScale.None; importer.maxTextureSize=4096;
            importer.textureCompression=TextureImporterCompression.Uncompressed; importer.SaveAndReimport();
            var renderer=(SpriteRenderer)effects.GetArrayElementAtIndex(i).objectReferenceValue;
            if(renderer==null)
            {
                renderer=new GameObject("VFX_Ultimate"+i).AddComponent<SpriteRenderer>();
                renderer.transform.SetParent(preview.transform,false);
                effects.GetArrayElementAtIndex(i).objectReferenceValue=renderer;
            }
            renderer.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(paths[i]);
            if(renderer.sprite==null) throw new Exception("Missing ultimate VFX");
            renderer.sharedMaterial=fighter.sharedMaterial; renderer.sortingOrder=12+i; renderer.enabled=false;
            EditorUtility.SetDirty(renderer);
        }
        data.ApplyModifiedPropertiesWithoutUndo();
    }
    [MenuItem("Core Brawl/FX/Open Kain Combo Test Scene")]
    public static void Open()
    {
        if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
    }
}
